
# Архитектурное решение: Расчет сложных бизнес-метрик через периодическую агрегацию в PostgreSQL

**Статус:** Предложено (Proposed)  
**Планируемый спринт:** Спринт 4  
**Контекст:** Расчет бизнес-метрик, зависящих как от событий в реальном времени, так и от текущего состояния данных в БД (временные окна, связи между сущностями).

> ⚠️ **Важно:** Метрика, используемая в данном документе в качестве примера ("Количество студентов, которые решили хотя бы 3 задачи в контесте за последние 24 часа И имеют активную подписку"), является **исключительно иллюстративной**. В Спринте 4 будет реализована аналогичная механика для актуальных метрик, согласованных с аналитикой.

## 1. Проблема

Некоторые бизнес-метрики невозможно эффективно или корректно считать в оперативной памяти приложения из-за:
1. **Зависимости от состояния БД:** Метрика требует проверки актуальных связей между сущностями (например, статус подписки студента), который может измениться в любой момент.
2. **Скользящих временных окон:** Условия вида "за последние 24 часа" требуют постоянного пересчета. Хранение и очистка таких данных в памяти приложения ведет к потере состояния при перезапуске и неоправданному расходу RAM.
3. **Требований к точности:** Инфраструктурные счетчики не могут корректно "откатить" значение, если состояние сущности в БД изменилось задним числом.

## 2. Принятое решение

Использовать подход **периодической пакетной агрегации (Batch Aggregation)** на стороне СУБД PostgreSQL с событийной моделью на уровне приложения:
1. Бизнес-действия (например, решение задачи) оформляются как Domain Events через MediatR, что гарантирует явность и расширяемость (логирование, уведомления).
2. Сложная логика расчета метрики выносится в оптимизированный SQL-запрос, выполняемый непосредственно в PostgreSQL по факту сохраненных данных.
3. Расчет запускается фоновым сервисом (`BackgroundService`) по расписанию (например, раз в 1 час).
4. Результат сохраняется в специальную таблицу `business_metrics` для исторического анализа.

### Схема потока данных

```mermaid
graph TD
    User((Студент)) -->|Решает задачу| A[MediatR Command Handler]
    A -->|1. Сохраняет факт решения| B[(PostgreSQL: table submissions)]
    A -->|2. Публикует TaskSolvedEvent| C[MediatR Notification Handler]
    C -->|3. Доп. действия: логи, уведомления| D[Side Effects]
    B -->|Чтение раз в час| E(Hourly BackgroundService)
    E -->|Выполнение агрегирующего SQL-запроса| F{Результат}
    F -->|Запись| G[(PostgreSQL: table business_metrics)]
    G -->|Чтение| H[BI-система / Внутренний дашборд]
```

## 3. Реализация

### Шаг 1: Генерация событий в бизнес-логике (MediatR)
#### 1.1. Основной хендлер
Явное моделирование доменных событий гарантирует, что факт выполнения действия зафиксирован и может быть использован не только для метрик, но и для других нужд (уведомления, аудит) без загрязнения основного хендлера.

```csharp
// 1. Определение события
public record TaskSolvedEvent(int StudentId, int ContestId, int TaskId, DateTime SolvedAt) : INotification;

// 2. Использование в Command Handler
public class SolveTaskCommandHandler : IRequestHandler<SolveTaskCommand, Result>
{
    private readonly AppDbContext _dbContext;
    private readonly IMediator _mediator;

    public SolveTaskCommandHandler(AppDbContext dbContext, IMediator mediator)
    {
        _dbContext = dbContext;
        _mediator = mediator;
    }

    public async Task<Result> Handle(SolveTaskCommand request, CancellationToken cancellationToken)
    {
        // Бизнес-логика: сохраняем факт решения в БД
        var submission = new Submission 
        { 
            StudentId = request.StudentId, 
            ContestId = request.ContestId,
            TaskId = request.TaskId, 
            SolvedAt = DateTime.UtcNow,
            IsSuccess = true,
            IsAutoCollected = true
        };
        _dbContext.Submissions.Add(submission);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Публикуем событие для сторонних обработчиков (метрики, уведомления, аудит)
        await _mediator.Publish(new TaskSolvedEvent(
            request.StudentId, 
            request.ContestId, 
            request.TaskId, 
            DateTime.UtcNow
        ), cancellationToken);

        return Result.Success();
    }
}
```

#### 1.2. Обработчик события (Notification Handler)
Этот класс автоматически перехватывает `TaskSolvedEvent` после того, как основной хендлер завершит свою работу, и сохраняет факт события в отдельную таблицу.

```csharp
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MyApi.EventHandlers
{
    /// <summary>
    /// Обработчик события решения задачи. Сохраняет факт события в БД для последующего расчета метрик.
    /// </summary>
    public class TaskSolvedEventHandler : INotificationHandler<TaskSolvedEvent>
    {
        private readonly AppDbContext _dbContext;
        private readonly ILogger<TaskSolvedEventHandler> _logger;

        public TaskSolvedEventHandler(AppDbContext dbContext, ILogger<TaskSolvedEventHandler> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task Handle(TaskSolvedEvent notification, CancellationToken cancellationToken)
        {
            try
            {
                // Создаем запись о доменном событии
                var domainEvent = new DomainEvent
                {
                    EventType = nameof(TaskSolvedEvent),
                    // Сериализуем полезные данные события в JSONB для гибкости
                    Payload = JsonSerializer.Serialize(notification),
                    OccurredAt = notification.SolvedAt,
                    Processed = false // Флаг для возможных будущих фоновых ретраев или аудита
                };

                _dbContext.DomainEvents.Add(domainEvent);
                
                // Сохраняем изменения. 
                // Примечание: Если основной хендлер и этот обработчик работают в одном Scope, 
                // EF Core может объединить это в одну транзакцию, либо сохранение произойдет 
                // при следующем вызове SaveChanges в основном потоке.
                await _dbContext.SaveChangesAsync(cancellationToken);

                _logger.LogDebug("Событие {EventType} успешно сохранено в БД для студента {StudentId}", 
                    nameof(TaskSolvedEvent), notification.StudentId);
            }
            catch (Exception ex)
            {
                // Критично залогировать ошибку, но не ронять основной запрос пользователя, 
                // если метрики являются вторичной логикой (зависит от строгости требований).
                _logger.LogError(ex, "Ошибка при сохранении события {EventType} в БД", nameof(TaskSolvedEvent));
            }
        }
    }
}
```

#### 1.3. Схема таблицы событий (PostgreSQL)
Эта таблица служит надежным источником истины для фоновых агрегаторов.

```sql
CREATE TABLE domain_events (
    id SERIAL PRIMARY KEY,
    event_type VARCHAR(100) NOT NULL,
    payload JSONB NOT NULL,          -- Гибкое хранение данных события (StudentId, ContestId и т.д.)
    occurred_at TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    processed BOOLEAN NOT NULL DEFAULT false
);

-- Индекс для быстрого поиска событий по типу и времени (критично для агрегатора)
CREATE INDEX ix_domain_events_type_occurred_at ON domain_events(event_type, occurred_at);

-- GIN индекс для быстрого поиска внутри JSONB (например, найти все события конкретного StudentId)
CREATE INDEX ix_domain_events_payload_gin ON domain_events USING GIN (payload);
```
### Шаг 2: Схема базы данных (PostgreSQL)

Создается таблица для хранения исторических значений метрик. Использование типа `JSONB` позволяет гибко хранить контекст (например, разбивку по факультетам) без изменения схемы.

```sql
CREATE TABLE business_metrics (
    id SERIAL PRIMARY KEY,
    metric_name VARCHAR(100) NOT NULL,
    metric_value NUMERIC(18, 4) NOT NULL,
    calculated_at TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    metadata JSONB NULL -- Для хранения дополнительных параметров среза
);

-- Индекс для ускорения запросов по времени и имени метрики при построении графиков
CREATE INDEX ix_business_metrics_name_calculated_at ON business_metrics(metric_name, calculated_at);
```

### Шаг 3: SQL-запрос для агрегации (Пример)

Пример запроса для метрики: *"Количество студентов, которые решили хотя бы 3 задачи в контесте за последние 24 часа И имеют активную подписку в БД"*.

```sql
-- PostgreSQL SQL
SELECT COUNT(DISTINCT qualified.student_id) AS target_students_count
FROM (
    SELECT s.student_id
    FROM submissions s
    JOIN students st ON s.student_id = st.id
    WHERE s.solved_at >= NOW() - INTERVAL '24 hours'
      AND s.is_success = true
      AND st.has_active_subscription = true
    GROUP BY s.student_id, s.contest_id
    HAVING COUNT(DISTINCT s.task_id) >= 3
) AS qualified;
```
> **Важно:** Перед внедрением в Спринте 4 необходимо проверить план выполнения (`EXPLAIN ANALYZE`) финального запроса на стейджинг-базе с продакшен-подобным объемом данных и добавить недостающие индексы (например, составной индекс на `submissions(student_id, contest_id, is_success, solved_at)`).

### Шаг 4: Фоновый сервис агрегации (C# / EF Core)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace MyApi.BackgroundServices
{
    /// <summary>
    /// Фоновый сервис для периодического расчета сложных бизнес-метрик в PostgreSQL.
    /// </summary>
    public class BusinessMetricsAggregator : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BusinessMetricsAggregator> _logger;
        private readonly TimeSpan _interval = TimeSpan.FromHours(1); // Интервал расчета

        public BusinessMetricsAggregator(
            IServiceScopeFactory scopeFactory,
            ILogger<BusinessMetricsAggregator> logger)
        {
            _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Сервис агрегации бизнес-метрик запущен. Интервал: {Interval}", _interval);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // 1. Создаем новую область видимости (Scope) для каждого цикла.
                    // BackgroundService является Singleton, а DbContext должен быть Scoped.
                    using var scope = _scopeFactory.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    _logger.LogInformation("Начало расчета метрики 'ActiveStudentsWith3Tasks'...");

                    // 2. Выполняем сырой SQL-запрос к PostgreSQL.
                    var targetStudentsCount = await dbContext.Database
                        .SqlQueryRaw<int>(@"
                            SELECT COUNT(DISTINCT qualified.student_id)
                            FROM (
                                SELECT s.student_id
                                FROM submissions s
                                JOIN students st ON s.student_id = st.id
                                WHERE s.solved_at >= NOW() - INTERVAL '24 hours'
                                  AND s.is_success = true
                                  AND st.has_active_subscription = true
                                GROUP BY s.student_id, s.contest_id
                                HAVING COUNT(DISTINCT s.task_id) >= 3
                            ) AS qualified
                        ")
                        .FirstOrDefaultAsync(stoppingToken);

                    // 3. Сохраняем результат в таблицу business_metrics
                    var metricRecord = new BusinessMetric
                    {
                        MetricName = "ActiveStudentsWith3Tasks",
                        MetricValue = targetStudentsCount,
                        CalculatedAt = DateTime.UtcNow,
                        Metadata = null // При необходимости можно добавить JSONB с деталями среза
                    };

                    dbContext.BusinessMetrics.Add(metricRecord);
                    await dbContext.SaveChangesAsync(stoppingToken);

                    _logger.LogInformation("Метрика успешно рассчитана и сохранена. Значение: {Count}", targetStudentsCount);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Штатное завершение работы приложения
                    _logger.LogInformation("Сервис агрегации метрик останавливается...");
                    break;
                }
                catch (Exception ex)
                {
                    // Ловим все остальные исключения, чтобы падение одного расчета не остановило весь фоновый сервис
                    _logger.LogError(ex, "Критическая ошибка при расчете бизнес-метрик. Следующая попытка через {Interval}", _interval);
                }

                // 4. Ожидаем следующий интервал. 
                // stoppingToken позволяет прервать ожидание при остановке приложения (graceful shutdown).
                await Task.Delay(_interval, stoppingToken);
            }
        }
    }
}
```

### Шаг 5: Регистрация в DI (`Program.cs`)

```csharp
// Регистрация фонового сервиса для запуска вместе с приложением
builder.Services.AddHostedService<BusinessMetricsAggregator>();
```

---

## 4. Построчный разбор ключевых решений

1. **MediatR `Publish` в хендлере:** Отделяет основную бизнес-логику (сохранение в БД) от побочных эффектов (метрики, уведомления). Это делает код чище и легче тестируемым.
2. **`IServiceScopeFactory` вместо прямой инъекции `AppDbContext`**:  
   `BackgroundService` регистрируется как Singleton. Если внедрить `AppDbContext` напрямую, он тоже станет Singleton, что приведет к ошибкам конкурентного доступа (concurrency exceptions) и утечкам памяти. `IServiceScopeFactory` создает изолированную область видимости на каждой итерации.
3. **`SqlQueryRaw`**:  
   Используется вместо LINQ-to-Entities для сложных агрегаций. Это гарантирует, что сгенерированный SQL будет именно таким, как мы его оптимизировали через `EXPLAIN ANALYZE`, без непредсказуемых преобразований со стороны EF Core.
4. **`try-catch` внутри цикла `while`**:  
   Если SQL-запрос упадет (например, временный deadlock в PostgreSQL), исключение будет залогировано, но цикл не прервется. Через `_interval` сервис попытается выполнить расчет снова.
5. **`Task.Delay(_interval, stoppingToken)`**:  
   Использование токена отмены внутри `Delay` гарантирует, что при получении сигнала на остановку приложения (например, при деплое), сервис не будет ждать целый час, а завершится немедленно и корректно.

---

## 5. Компромиссы (Trade-offs)

| Преимущество | Недостаток |
| :--- | :--- |
| **Надежность:** Данные всегда строго согласованы с состоянием PostgreSQL. Перезапуск приложения не сбрасывает и не ломает метрику. | **Задержка (Latency):** Метрика обновляется с задержкой до `_interval` (например, 1 час). Не подходит для алертинга в реальном времени. |
| **Производительность:** Сложные `JOIN`, `GROUP BY` и оконные функции выполняются PostgreSQL, который для этого и создан, а не оперативной памятью приложения. | **Нагрузка на БД:** Тяжелый запрос выполняется периодически. Требует обязательного наличия правильных индексов. |
| **Историчность:** Таблица `business_metrics` сохраняет историю изменений, позволяя строить графики трендов за месяцы и годы. | **Дублирование данных:** Требуется поддержка дополнительной таблицы и фоновой задачи. |

---

## 6. Чек-лист для внедрения (Спринт 4)

При начале работы над задачей в Спринте 4 выполнить следующие шаги:

- [ ] **Согласование:** Утвердить финальный список бизнес-метрик и их точные формулировки с аналитиком/заказчиком.
- [ ] **Событийная модель:** Определить все доменные события, влияющие на метрики (например, `TaskSolvedEvent`, `SubscriptionChangedEvent`).
- [ ] **Реализация обработчиков событий:** Создать классы `INotificationHandler<TEvent>` для каждого события, сохраняющие их в таблицу `domain_events`.
- [ ] **Публикация событий:** Убедиться, что все основные бизнес-хендлеры публикуют соответствующие события через `IMediator.Publish()`.
- [ ] **Миграция БД (domain_events):** Создать миграцию EF Core для добавления таблицы `domain_events` с полями `event_type`, `payload` (JSONB), `occurred_at`, `processed`.
- [ ] **Миграция БД (business_metrics):** Создать миграцию EF Core для добавления таблицы `business_metrics`.
- [ ] **Индексация:** Добавить необходимые индексы в PostgreSQL:
  - На `domain_events(event_type, occurred_at)` для быстрого поиска событий агрегатором.
  - GIN-индекс на `domain_events.payload` для поиска внутри JSONB.
  - Индексы на таблицы, используемые в агрегирующих SQL-запросах (например, `submissions(student_id, contest_id, is_success, solved_at)`).
- [ ] **Анализ запроса:** Написать финальные варианты SQL-запросов для агрегации и выполнить `EXPLAIN ANALYZE` на стейджинг-базе с продакшен-подобным объемом данных.
- [ ] **Код (агрегатор):** Добавить класс(ы) `BusinessMetricsAggregator` и зарегистрировать их в `Program.cs` через `AddHostedService<T>()`.
- [ ] **Тестирование событий:** Проверить, что при выполнении бизнес-операций (например, решение задачи) события корректно сохраняются в таблицу `domain_events`.
- [ ] **Тестирование агрегации:** Запустить `BackgroundService` вручную (или дождаться интервала) и убедиться, что метрики корректно рассчитываются и сохраняются в `business_metrics`.
- [ ] **Мониторинг:** Убедиться, что ошибки в `BackgroundService` и `NotificationHandler` корректно попадают в систему логирования (Serilog).
- [ ] **Визуализация:** Настроить отображение данных из таблицы `business_metrics` в целевой BI-системе или внутреннем дашборде.
## Приложение: Почему используется `IServiceScopeFactory` вместо прямой инъекции `DbContext`

В реализации фонового сервиса `BusinessMetricsAggregator` используется фабрика областей видимости (`IServiceScopeFactory`) вместо прямой инъекции `AppDbContext` в конструктор. Это не избыточность, а критически важное архитектурное решение.

### Проблема: Captive Dependency (Плененная зависимость)

`BackgroundService` регистрируется в DI-контейнере как **Singleton** (живет вечно). Если внедрить `AppDbContext` напрямую в конструктор, произойдет следующее:

```csharp
// ❌ ОШИБКА: Плененная зависимость
public class BusinessMetricsAggregator : BackgroundService 
{
    private readonly AppDbContext _dbContext;

    public BusinessMetricsAggregator(AppDbContext dbContext) 
    {
        _dbContext = dbContext; // DbContext становится де-факто Singleton
    }
}
```

**Последствия:**
1. **Утечка памяти:** `DbContext` хранит все загруженные сущности в Change Tracker. За часы работы он накопит миллионы объектов → `OutOfMemoryException`.
2. **Потеря потокобезопасности:** `DbContext` не является потокобезопасным. Параллельные операции приведут к гонке данных и повреждению состояния.
3. **Устаревание соединения:** Физическое подключение к БД может "протухнуть" или заблокироваться, и Singleton не сможет его пересоздать.

### Решение: Ручное управление Scope

`IServiceScopeFactory` позволяет создавать изолированные, временные области видимости (Scope) по требованию:

```csharp
// ✅ ПРАВИЛЬНО: Изолированный Scope на каждую итерацию
using var scope = _scopeFactory.CreateScope();
var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

try 
{
    // Работаем с чистым, легким DbContext
    await dbContext.SaveChangesAsync();
}
finally 
{
    // using уничтожает Scope, DbContext вызывает Dispose(),
    // очищает Change Tracker и возвращает соединение в пул
}
```

### Сравнение жизненных циклов

| Контекст | Жизненный цикл `DbContext` | Кто управляет Scope |
|----------|---------------------------|---------------------|
| **HTTP-запрос (Controller/Handler)** | Scoped (один на запрос) | ASP.NET Core Middleware (автоматически) |
| **Фоновый сервис (BackgroundService)** | Scoped (один на итерацию цикла) | Разработчик через `IServiceScopeFactory` (вручную) |

Этот паттерн гарантирует, что каждый запуск фоновой задачи работает с **чистым, потокобезопасным экземпляром `DbContext`**, который не приводит к утечкам памяти и корректно освобождает ресурсы.

---
*Документ подготовлен для архитектурного ревью и последующей реализации в рамках Спринта 4.*
