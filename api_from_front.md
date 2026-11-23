**Api между front и back частью в стиле rest api.**

*В этом файле json указывает, что приходит Back части*
*При методе PATCH отправляются только изменнеые строки*

# Аутентификация и пользователь

**GET /api/v1/auth/me** — текущий пользователь (основная страница)

**POST /api/v1/auth/register** — регистрация

```json
{ 
    "email": "example@gmail.com", 
    "password": "qwerty123"
}
```

**POST /api/v1/auth/register/confirmation** — Отправить код подтверждения на почту

**POST /api/v1/auth/register/confirmation-code** — Ввести код подтверждения с почты

```json
{
    "code": 6554378
}
```

**POST /api/v1/auth/login** — вход (возвращает JWT токен)

```json
{ 
    "email": "example@gmail.com", 
    "password": "qwerty123" 
}
```

**POST /api/v1/auth/logout** — выход (Тело не нужно, отправляем JWT Token в заголовке) 

**PATCH /api/v1/auth/me** — обновить основную страницу профиля
*Отправятся только те строки, которые изменились*

```json
{
    "name": "Иванов Иван Иванович",
    "organization": "УрФУ",
    "status": "teacher"
}
```

**GET /api/v1/auth/me/testing-accounts** — получить страницу со ссылками

**PUT /api/v1/auth/me/testing-accounts** — добавить ссылку на аккаунт

```json
{
    "platform": "timus",
    "link": "www.timus.ru/gaz_sixseven_men"
}
```

**GET api/v1/users/{id}** — Получить информацию о пользовтеле

<!-- **POST /api/v1/auth/me/invites** — Создать ссылку на свой акк

```json
{
    "ends_at": "2026-11-09T14:30:00Z"
}
``` -->

<!-- **GET /api/v1/notifications** — Cтраница уведомлений пользователя

**GET /api/v1/notifications/{notification_id}** — Открыть уведомление

**DELETE /api/v1/notifications/{notification_id}** — Удалить уведомление -->


# Группы и участники

**GET    /api/v1/groups** — список моих групп 

**POST   /api/v1/groups** — создать группу

```json
{
    "name": "Шоп 26-27",
    "description": ""
}
```

**GET    /api/v1/groups/{groupId}** — информация о группе (JWT Token)

**PATCH  /api/v1/groups/{groupId}** — изменить группу (название и т.п.)
*Отправятся только те строки, которые изменились*

```json
{
    "name": "Шоп 26-27",
    "description": ""
}
```

**DELETE /api/v1/groups/{groupId}** — удалить группу

**POST /api/v1/groups/accept-group-invite** — Принять приглашение в группу

```json
{
    "invitation": "some_link"
}
```

**GET    /api/v1/groups/{groupId}/members** — участники группы 

**DELETE /api/v1/groups/{groupId}/members/{userId}** — удалить участника

**POST   /api/v1/groups/{groupId}/members/invites** — Отправить приглашение опльзователю по по инвайт коду пользователя

```json
{
    "invitation": "some_link",
    "role": "student"
}
```

**PATCH  /api/v1/groups/{groupId}/members/{userId}** — изменить роль участника

```json
{
    "role": "viewer"
}
```

**POST   /api/v1/users/invites/resolve** — Получить информацию о пользовтеле по инвайт ссылке

```json
{
    "invitation": "some_link"
}
```

**POST   /api/v1/groups/{groupId}/invites** — создать инвайт-ссылку (с таймером и лимитом человек) 
*Таймер можно сделать в часах*

```json
{
    "timer": 240,
    "max_uses": 20,
    "role": "student"
}
```

**POST    /api/v1/groups/invites/resolve** — получить информацию о группе по инвайт-токену (сценарий: пользователь ввел инвайт-токен группы)

```json
{
    "invitation": "some_link"
}
```

**POST   /api/v1/groups/invites/join** — вступить в группу по инвайт-токену 

```json
{
    "invitation": "some_link"
}
```


# Задачи (системные, оцененные, полученные)

**GET    /api/v1/problems** — поиск задач (фильтры указываются как query параметры)

**GET    /api/v1/problems/{problemId}** — детали задачи 

**POST   /api/v1/problems** — создать задачу и форкнуть себе

```json
{
    "link": "www.timus.ru/abc_problem",
    "tags": ["обратный корень", "дейкстра", "bfs"],
    "rate": 344
}
```

**GET    /api/v1/my-problems** — мой личный архив оцененных задач (фильтры указываются как query параметры)

**GET    /api/v1/my-problems/{id}** — моя оцененная задача

**PATCH  /api/v1/my-problems/{id}** — изменить оценку/тэги/пояснение (фильтры указываются как query параметры)

```json
{
    "tags": ["обратный корень", "bfs"],
    "rate": 666
}
```

**DELETE /api/v1/my-problems/{id}** — убрать из личного архива


# Пуллы задач

> В целом мало данных по этой части. Нуждается в доработке. Что происходит при создании пула? Какие поля ему нужны? и т.п.

**GET    /api/v1/pools** — список моих пуллов

**POST   /api/v1/pools** — создать пулл 

**GET    /api/v1/pools/{poolId}** — информация о пулле (задачи, описание)

**PATCH  /api/v1/pools/{poolId}** — редактировать пулл (название, описание)

**DELETE /api/v1/pools/{poolId}** — удалить пулл (фактически → в архив)

**POST   /api/v1/pools/{poolId}/tasks** — добавить задачу в пулл

**DELETE /api/v1/pools/{poolId}/tasks/{problemId}** — убрать задачу из пулла

**PATCH  /api/v1/pools/{poolId}/unarchive** — вернуть из архива

**GET    /api/v1/received-pools** — полученные пуллы (geted)

**POST   /api/v1/received-pools** — добавить полученный пулл по share-токену

```json
{
    "token": "asdb123"
}
```

**DELETE /api/v1/received-pools/{id}** — удалить полученный пулл

**POST   /api/v1/pools/{poolId}/fork** — форкнуть пулл себе (откроется окно настройки)

**POST   /api/v1/pools/{poolId}/share** — создать share-token на пулл (с лимитами)


# Контесты

> Здесь упрощенная реализация: нельзя убирать и добавлять задачи (можно тоьлко добавить пулл), нельзя указывать учеников к задаче.

**GET    /api/v1/groups/{groupId}/contests** — список контестов группы

**POST   /api/v1/groups/{groupId}/contests** — создать контест

```json
{
    "name": "Пара 1",
    "description": "Для пары 1",
    "starts_at": "2026-11-07T14:30:00Z",
    "ends_at": "2026-11-09T14:30:00Z",
    "pool": 7
}
```

**GET    /api/v1/groups/{groupId}/contests/{contestId}** — детали контеста

**PATCH  /api/v1/groups/{groupId}/contests/{contestId}** — редактировать контест (имя, даты, описание)

```json
{
    "name": "Пара 2",
    "description": "Для пары 2",
    "starts_at": "2026-11-07T14:30:00Z",
    "ends_at": "2026-11-09T14:30:00Z"
}
```

**DELETE /api/v1/groups/{groupId}/contests/{contestId}** — удалить контест


# Таблица

> мб сделать json
**GET /api/v1/groups/{groupId}/results** — Полученеи таблицы. Фильтры в Query параметрах.
Пример ввода: /api/v1/groups/5/results?contests=1,2,3&students=10,11,12&format=icpc|ioi&only_full_scores=true&show_upsolving=true&testing_system=codeforces|timus|acmp

**GET /api/v1/groups/{groupId}/results/export?format={type}** — Экспорт таблицы в нужный формат type (xlsx, csv). Можно с фильтрами также в query параметрах.


# Посещаемость

> Нет информации по поводу таблицы посещаемости

**GET   /api/v1/groups/{groupId}/attendance** — таблица посещаемости

**POST  /api/v1/groups/{groupId}/attendance** — отметить посещение (дата, студенты)

**PATCH /api/v1/groups/{groupId}/attendance**/{recordId} — изменить запись


# Тэги и фильтры/пресеты

**GET    /api/v1/tags** — список системных тэгов

<!-- **GET    /api/v1/my-tags** — мои кастомные тэги

**POST   /api/v1/my-tags** — создать кастомный тэг

```json
{
    "name": "myTag"
}
```

**DELETE /api/v1/my-tags/{tagId}** — удалить кастомный тэг -->

**GET    /api/v1/gropus/{group_id}/presets** — мои пресеты фильтров

**POST   /api/v1/groups/{group_id}/presets** — сохранить пресет. 

```json
{
    "name": "myPreset",
    "filters": {
        "contests": [1, 2, 3],
        "students": [10, 11, 12],
        "format": ["icpc"],
        "only_full_scores": true,
        "show_upsolving": true,
        "testing_system": ["codeforces", "timus", "acmp"]
    }
}
```

**PUT    /api/v1/presets/{presetId}** — перезаписать существующий пресет. 

```json
{
    "name": "myUpdatedPreset",
    "filters": {
        "contests": [4, 5],
        "students": [13, 14],
        "format": ["ioi"],
        "only_full_scores": false,
        "show_upsolving": true,
        "testing_system": ["timus"]
    }
}
```

**DELETE /api/v1/presets/{presetId}** — удалить пресет


# Поддержка

> Нет информации по блоку

**GET    /api/v1/support/faq**                 — FAQ (с учётом типа аккаунта)

**GET    /api/v1/support/dialogs**             — мои диалоги с поддержкой

**POST   /api/v1/support/dialogs**             — создать диалог (тема: confirmed_teacher, suggestion, classic, complaint)

```json
{
    "topic": "confirmed_teacher"
}
```

**GET    /api/v1/support/dialogs/{dialogId}**  — сообщения диалога

**POST   /api/v1/support/dialogs/{dialogId}/messages** — отправить сообщение

```json
{
    "message": "А н... может мне тут не сидеть, рэп не исполнять?!"
}
```