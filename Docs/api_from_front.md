**Api между front и back частью**

*В этом файле json указывает, что приходит Front части*

# Аутентификация и пользователь

## GET  /api/v1/auth/me — текущий пользователь (основная страница)

## POST /api/v1/auth/register — регистрация

```json
{ 
    "email": "example@gmail.com", 
    "password": "qwerty123"
}
```

## POST /api/v1/auth/register/confirmation — Отправить код подтверждения на почту

## POST /api/v1/auth/register/confirmation-code — Ввести код подтверждения с почты

```json
{
    "code": 6554378
}
```

## POST /api/v1/auth/login — вход (возвращает JWT токен)

```json
{ 
    "email": "example@gmail.com", 
    "password": "qwerty123" 
}
```

## POST /api/v1/auth/logout — выход (Тело не нужно, отправляем JWT Token в заголовке) 

## PUT  /api/v1/auth/me — обновить основную страницу профиля

```json
{
    "name": "Иванов Иван Иванович",
    "organization": "УрФУ",
    "status": "teacher"
}
```

## GET  /api/v1/auth/me/testing-accounts — получить страницу со ссылками

## PUT  /api/v1/auth/me/testing-accounts — добавить ссылку на аккаунт

```json
{
    "platform": "timus",
    "link": "www.timus.ru/gaz_sixseven_men"
}
```

## GET  /api/v1/users/{id} — Получить информацию о пользовтеле

# Группы и участники

## GET    /api/v1/groups — список моих групп 

## POST   /api/v1/groups — создать группу

```json
{
    "name": "Шоп 26-27",
    "description": ""
}
```

## GET    /api/v1/groups/{groupId} — информация о группе (JWT Token)

## PUT    /api/v1/groups/{groupId} — изменить группу (название и описание)

```json
{
    "name": "Шоп 26-27",
    "description": ""
}
```

## DELETE /api/v1/groups/{groupId} — удалить группу

## GET    /api/v1/groups/{groupId}/members — участники группы 

## DELETE /api/v1/groups/{groupId}/members/{userId} — удалить участника

## PUT    /api/v1/groups/{groupId}/members/{userId} — изменить роль участника

```json
{
    "role": "manager"
}
```

## GET    /api/v1/groups/{groupId}/invites - Получить активные инвайт ссылки группы

## POST   /api/v1/groups/{groupId}/invites — создать инвайт-ссылку (с лимитом человек) 

```json
{
    "maxUses": 20,
    "role": "student"
}
```

## DELETE  /api/v1/groups/{groupId}/invites/{inviteId} - Удалить активную инвайт ссылку

## POST   /api/v1/groups/invites/resolve — получить информацию о группе по инвайт-ссылке (сценарий: пользователь ввел инвайт-ссылку группы)

```json
{
    "link": "some_link"
}
```

## POST   /api/v1/groups/invites/join — вступить в группу по инвайт-ссылке 

```json
{
    "link": "some_link"
}
```

## GET /api/v1/groups/{groupId}/results

# Задачи (системные, оцененные)

> Парсера условия пока не будет, просто сслка на ориг сайт

## GET    /api/v1/problems — поиск задач

## GET    /api/v1/problems/{problemId} — детали задачи 

## POST   /api/v1/problems — создать задачу и форкнуть себе

```json
{
    "link": "www.timus.ru/abc_problem",
    "tags": ["обратный корень", "дейкстра", "bfs"],
    "rate": 344
}
```

## GET    /api/v1/my-problems — мой личный архив оцененных задач

## GET    /api/v1/my-problems/{id} — моя оцененная задача

## PUT    /api/v1/my-problems/{id} — изменить оценку/тэги

```json
{
    "tags": ["обратный корень", "bfs"],
    "rate": 666
}
```

## DELETE /api/v1/my-problems/{id} — убрать из личного архива

# Пуллы задач

## GET    /api/v1/pools/active — список моих активных пуллов

## GET    /api/v1/pools/archive — список моих архивных пуллов

## POST   /api/v1/pools/active — создать пулл 

```json
{
    "pool": {
        "name": "Подготовка к олимпиаде",
        "description": "Мои лучшие задачи",
        "tags": ["dp", "graphs"],
        "myProblems": [
            {
              "id": 2,
              "problem": {
                  "id": 2,
                  "name": "A+B",
                  "site": "timus"
              },
              "rate": 101,
              "tags": ["математика"]
            },
            {
              "id": 3,
              "problem": {
                  "id": 3,
                  "name": "A+B",
                  "site": "acmp"
              },
              "rate": 1000,
              "tags": ["математика"]
            }
        ]
    }
}
```

## GET    /api/v1/pools/active/{poolId} — информация о активном пулле (задачи, описание)

## GET    /api/v1/pools/archive/{poolId} — информация о архивном пулле (задачи, описание)

## PUT    /api/v1/pools/active/{poolId} — редактировать активный пулл 

```json
{
    "pool": {
        "name": "Подготовка к олимпиаде",
        "description": "Мои лучшие задачи",
        "tags": ["dp", "graphs"],
        "myProblems": [
            {
              "id": 2,
              "problem": {
                  "id": 2,
                  "name": "A+B",
                  "site": "timus"
              },
              "rate": 101,
              "tags": ["математика"]
            },
            {
              "id": 3,
              "problem": {
                  "id": 3,
                  "name": "A+B",
                  "site": "acmp"
              },
              "rate": 1000,
              "tags": ["математика"]
            }
        ]
    }
}
```

## DELETE /api/v1/pools/active/{poolId} — удалить пулл (фактически → в архив)

## POST   /api/v1/pools/archive/{poolId} — вернуть из архива

# Контесты

> Здесь упрощенная реализация: нельзя убирать и добавлять задачи (можно тоьлко добавить пулл), нельзя указывать учеников к задаче.

## GET    /api/v1/groups/{groupId}/contests — список контестов группы

## POST   /api/v1/groups/{groupId}/contests — создать контест
Здесь мы вибараем пулл и оцениваем задачи из пулла. В массиве poolProblems у нас есть список задач с проставленными баллами (id - id задачи, которая лежит в пулле, points - стоимость)


```json
{
    "name": "Пара 1",
    "description": "Для пары 1",
    "startsAt": "2026-11-07T14:30:00Z",
    "endsAt": "2026-11-09T14:30:00Z",
    "poolId": 7,
    "poolProblems":[
            {
              "id":52,
              "points": 2
            },
            {
              "id": 42,
              "points": 10
            }
    ]
}
```

## GET    /api/v1/groups/{groupId}/contests/{contestId} — детали контеста

## PUT    /api/v1/groups/{groupId}/contests/{contestId} — редактировать контест (имя, даты, описание. Редактировать пулл, задачи и оценку нельзя)

```json
{
    "name": "Пара 2",
    "description": "Для пары 2",
    "startsAt": "2026-11-07T14:30:00Z",
    "endsAt": "2026-11-09T14:30:00Z"
}
```

## DELETE /api/v1/groups/{groupId}/contests/{contestId} — удалить контест

# Тэги

## GET    /api/v1/tags — список системных тэгов