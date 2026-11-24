**Api между front и back частью в стиле rest api.**

*В этом файле json указывает, что приходит c Back части*
*При методе PATCH отправляются только изменнеые строки*

# Аутентификация и пользователь

## GET    /api/v1/auth/me — текущий пользователь (основная страница)

401 - Unauthorized 
```json
{
  "title": "Требуется авторизация",
  "status": 401,
  "errors": {
    "$": [
      "Требуется авторизация"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "user":
    {
        "id": 42,
        "email": "example@gmail.com",
        "is_verified": true,
        "name": "Ivan",
        "organization": "УрФУ",
        "status": "teacher"
    }
}
```

## POST   /api/v1/auth/register — регистрация.

400 Bad Request — невалидные поля или поле, отсутствующее в DTO.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "email": [
      "Invalid email"
    ],
    "password": [
      "Password must be at least 8 characters"
    ],
    "isAdmin": [
      "field not supported"
    ]
  }
}
```

409 Conflict — email уже зарегистрирован и подтверждён.
```json
{
  "title": "This email is already registered",
  "status": 409,
  "errors": {
    "$": [
      "This email is already registered"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

201 Created - добавить заголовок Location: /api/v1/users/{id}
```json
{
    "message": "User registered successfully."
}
```

## POST   /api/v1/auth/register/confirmation — Отправить код подтверждения на почту

400 Bad Request — поле, отсутствующее в DTO.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "isAdmin": [
      "field not supported"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — user не существует.
```json
{
  "title": "User not found",
  "status": 404,
  "errors": {
    "$": [
      "User not found"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

409 Conflict — пользователь уже подтверждён, код не нужен.
```json
{
  "title": "Email is already verified",
  "status": 409,
  "errors": {
    "$": [
      "Email is already verified"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Verification code sent to example@gmail.com"
}
```

## POST   /api/v1/auth/register/confirmation-code — Ввести код подтверждения с почты

400 Bad Request — поле, отсутствующее в DTO.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "isAdmin": [
      "field not supported"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — код неверный.
```json
{
  "title": "Invalid verification code",
  "status": 400,
  "errors": {
    "$": [
      "Invalid verification code"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — user не существует.
```json
{
  "title": "User not found",
  "status": 404,
  "errors": {
    "$": [
      "User not found"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

409 Conflict — пользователь уже подтверждён (повторный вызов).
```json
{
  "title": "Email is already verified",
  "status": 409,
  "errors": {
    "$": [
      "Email is already verified"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

410 Gone — код истёк.
```json
{
  "title": "The code has expired. Request a new one",
  "status": 410,
  "errors": {
    "$": [
      "The code has expired. Request a new one"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Email verified"
}
```

## POST   /api/v1/auth/login — вход. Назначается JWT токен, если is_verified = true

400 Bad Request — не переданы email/password или передано поле, отсутствующее в DTO.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "email": [
      "Required field"
    ],
    "password": [
      "Required field"
    ],
    "isAdmin": [
      "field not supported"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

401 Unauthorized — неверный email или пароль.
```json
{
  "title": "Invalid email or password",
  "status": 401,
  "errors": {
    "$": [
      "Invalid email or password"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

403 Forbidden — почта не подтверждена. Cценарий «закрыл вкладку, вернулся
```json
{
  "title": "Verify your email to log in",
  "status": 403,
  "errors": {
    "$": [
      "Verify your email to log in"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{ 
    "message": "User logged in successfully"
}
```

## POST   /api/v1/auth/logout — выход 

401 Unauthorized
```json
{
  "title": "Authorization required",
  "status": 401,
  "errors": {
    "$": [
      "Authorization required"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{ 
    "message": "You have logged out"
}
```

## PATCH  /api/v1/auth/me — обновить основную страницу профиля

401 Unauthorized
```json
{
  "title": "Authorization required",
  "status": 401,
  "errors": {
    "$": [
      "Authorization required"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные поля или поле, отсутствующее в DTO.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
      "Name cannot be empty"
    ],
    "organization": [
      "Value is too long"
    ],
    "status": [
      "Allowed values: student, teacher"
    ],
    "isAdmin": [
      "field not supported"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Data updated successfully"
}
```

## GET    /api/v1/auth/me/testing-accounts — получить страницу со ссылками

401 Unauthorized
```json
{
  "title": "Authorization required",
  "status": 401,
  "errors": {
    "$": [
      "Authorization required"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "links":
    [
        {
            "icon_url": "...",
            "platform": "timus",
            "link": "link1"
        },
        {
            "icon_url": "...",
            "platform": "acmp",
            "link": "link2"
        }
    ] 
}
```

## PUT    /api/v1/auth/me/testing-accounts — добавить ссылку на аккаунт

401 Unauthorized
```json
{
  "title": "Authorization required",
  "status": 401,
  "errors": {
    "$": [
      "Authorization required"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидная платформа, ссылка или поле, отсутствующее в DTO.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "platform": [
      "Allowed values: timus, acmp, ..."
    ],
    "link": [
      "Invalid link"
    ],
    "isAdmin": [
      "field not supported"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Link saved"
}
```

## GET    /api/v1/users/{id} — Получить информацию о пользовтеле

404 Not Found — пользователя нет.
```json
{
  "title": "User not found",
  "status": 404,
  "errors": {
    "$": [
      "User not found"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "user": 
    {
        "id": 42,
        "name": "Ivan",
        "organization": "УрФУ",
        "status": "teacher"
    }
}
```

## POST   /api/v1/auth/me/invites — Создать ссылку на свой акк (Возиожно будет реализоано на итерации 4, но не точно. Пока не торогаем)

<!-- 401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

400 Bad Request - невалидный ends_at (в прошлом или неверный формат).
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": { "ends_at": "Дата должна быть в будущем" }
}
```

201 Created
```json
{
    "invitation": "some_link",
    "ends_at": "2026-11-09T14:30:00Z"
}
``` -->

## GET    /api/v1/notifications — Cтраница уведомлений пользователя (Скорее всего вообще не будет. Не трогаем)

<!-- 401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

200 OK
```json
{
    "notifications":
    [
        {
            "id": 17,
            "title": "Приглашение в группу",
            "is_read": false,
            "received_at": "2026-11-09T14:30:00Z" 
        },
        {
            "id": 18,
            "title": "Технические работы",
            "is_read": true,
            "received_at": "2026-11-09T14:30:00Z" 
        }
    ]
}
``` -->

## GET    /api/v1/notifications/{notification_id} — Открыть уведомление. (Скорее всего вообще не будет. Не трогаем)

<!-- 401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — уведомления нет или принадлежит другому пользователю.
```json
{ 
    "error": "notification_not_found", 
    "message": "Уведомление не найдено" 
}
```

200 OK
```json
{
    "id": 17,
    "type": "group_invite",
    "title": "Приглашение в группу",
    "message": "text",
    "sender": "Ivan Maximov",
    "received_at": "2026-11-09T14:30:00Z",
    "is_read": true,
    "group": { "id": 5, "name": "ПМИ-101" },
    "invitation": "some_link"
}
``` -->

## DELETE /api/v1/notifications/{notification_id} — Удалить уведомление. (Скорее всего вообще не будет. Не трогаем)

<!-- 401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — уведомление чужое или удалено.
```json
{ 
    "error": "notification_not_found", 
    "message": "Уведомление не найдено" 
}
```

200 OK
```json
{ 
    "message": "Уведомление удалено" 
}
``` -->


# Группы и участники

## GET    /api/v1/groups — список моих групп 

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

200 OK
```json
{
    "groups": [
        {
            "id": 1,
            "name": "Шоп 26-27",
            "description": "",
            "role": "owner"
        },
        {
            "id": 2,
            "name": "ПМИ-101",
            "description": "Группа для первокурсников",
            "role": "student"
        }
    ]
}
```

## POST   /api/v1/groups — создать группу

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

400 Bad Request — невалидные поля.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "name": "Имя обязательно и не должно быть пустым",
        "description": "Описание слишком длинное"
    }
}
```

201 Created
```json
{
    "group": {
        "id": 42,
        "name": "Шоп 26-27",
        "description": "",
        "role": "owner",
        "owner": {
            "id": 42,
            "name": "Ivan",
            "avatar_url": "..."
        }
    }
}
```

## GET    /api/v1/groups/{groupId} — информация о группе (JWT Token)

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — текущий пользователь не состоит в группе.
```json
{ 
    "error": "forbidden", 
    "message": "Нет доступа к этой группе" 
}
```

404 Not Found — группы нет (в т.ч. если groupId не число).
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

200 OK
```json
{
    "group": {
        "id": 1,
        "name": "Шоп 26-27",
        "description": "Описание группы",
        "role": "owner",
        "owner": {
            "id": 42,
            "name": "Ivan",
            "avatar_url": "..."
        }
    }
}
```

## PATCH  /api/v1/groups/{groupId} — изменить группу (название и т.п.)

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — нет прав на редактирование (не owner).
```json
{ 
    "error": "forbidden", 
    "message": "Недостаточно прав для редактирования группы" 
}
```

404 Not Found — группы нет.
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

400 Bad Request — невалидные поля.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "name": "Имя не может быть пустым",
        "description": "Описание слишком длинное"
    }
}
```

200 OK
```json
{
    "group": {
        "id": 1,
        "name": "Шоп 26-27 (обновлено)",
        "description": "Новое описание",
        "role": "owner",
        "owner": {
            "id": 42,
            "name": "Ivan",
            "avatar_url": "..."
        }
    }
}
```

## DELETE /api/v1/groups/{groupId} — удалить группу

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — удалять может только owner.
```json
{ 
    "error": "forbidden", 
    "message": "Только владелец может удалить группу" 
}
```

404 Not Found — группы нет.
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

200 OK
```json
{ 
    "message": "Группа удалена" 
}
```

## GET    /api/v1/groups/{groupId}/members — участники группы 

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — не состоит в группе.
```json
{ 
    "error": "forbidden", 
    "message": "Нет доступа к этой группе" 
}
```

404 Not Found — группы нет.
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

200 OK
```json
{
    "members": [
        {
            "id": 42,
            "name": "Ivan",
            "avatar_url": "...",
            "role": "owner"
        },
        {
            "id": 43,
            "name": "Petr",
            "avatar_url": "...",
            "role": "student"
        },
        {
            "id": 44,
            "name": "Anna",
            "avatar_url": "...",
            "role": "viewer"
        }
    ]
}
```

## DELETE /api/v1/groups/{groupId}/members/{userId} — удалить участника

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — удалять может только owner.
```json
{ 
    "error": "forbidden", 
    "message": "Только владелец может удалить участника" 
}
```

404 Not Found — группы или участника нет.
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

```json
{ 
    "error": "member_not_found", 
    "message": "Участник не найден в группе" }
```

200 OK
```json
{ 
    "message": "Участник удалён из группы" 
}
```

## POST   /api/v1/groups/{groupId}/members/invites — Отправить приглашение пользователю по по инвайт коду пользователя

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — отправлять приглашение может только owner и teacher.
```json
{ 
    "error": "forbidden", 
    "message": "Недостаточно прав для приглашения участников" 
}
```

404 Not Found — группы нет или не найден инвайт ученика.
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

```json
{ 
    "error": "invitation_not_found", 
    "message": "Инвайт-ссылка пользователя недействительна" 
}
```

400 Bad Request — невалидный role (например, owner запрещён при приглашении).
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "invitation": "Инвайт-ссылка обязательна",
        "role": "Допустимые роли: teacher, student, viewer"
    }
}
```

409 Conflict — пользователь уже состоит в группе.
```json
{ 
    "error": "already_member", 
    "message": "Пользователь уже состоит в группе" 
}
```

410 Gone — инвайт ученика истёк
```json
{ 
    "error": "invitation_expired", 
    "message": "Срок действия инвайт-ссылки истёк" 
}
```

200 OK
```json
{
    "message": "Приглашение отправлено пользователю Petr",
    "role": "student",
    "user": {
        "id": 43,
        "name": "Petr",
        "avatar_url": "..."
    }
}
```

## PATCH  /api/v1/groups/{groupId}/members/{userId} — изменить роль участника

> уточнить про смену на owner

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — нет прав или попытка сменить роль owner.
```json
{ 
    "error": "forbidden", 
    "message": "Недостаточно прав для изменения роли" 
}
```

404 Not Found — группы или участника нет.
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

```json
{ 
    "error": "member_not_found", 
    "message": "Участник не найден в группе" 
}
```

400 Bad Request — невалидная роль.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": { 
        "role": "Допустимые роли: teacher, student, viewer, owner" 
    }
}
```

200 OK
```json
{
    "member": {
        "id": 43,
        "name": "Petr",
        "avatar_url": "...",
        "role": "viewer"
    }
}
```

## POST   /api/v1/users/invites/resolve — Получить информацию о пользовтеле по инвайт ссылке

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

400 Bad Request — ссылка не передана или битая.
```json
{ 
    "error": "validation_error", 
    "message": "Некорректная инвайт-ссылка" 
}
```

404 Not Found — ссылка не существует.
```json
{ 
    "error": "invitation_not_found", 
    "message": "Инвайт-ссылка не найдена" 
}
```

410 Gone — ссылка истекла.
```json
{ 
    "error": "invitation_expired", 
    "message": "Срок действия инвайт-ссылки истёк" 
}
```

200 OK
```json
{
    "user": {
        "id": 43,
        "name": "Petr",
        "avatar_url": "..."
    }
}
```

## POST   /api/v1/groups/{groupId}/invites — создать инвайт-ссылку (с таймером и лимитом человек) 

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — нет прав (только owner/teacher).
```json
{ 
    "error": "forbidden", 
    "message": "Недостаточно прав для создания инвайт-ссылки" 
}
```

404 Not Found — группы нет.
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

400 Bad Request — невалидные timer, max_uses или role.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "timer": "Должно быть положительное число (в часах)",
        "max_uses": "Должно быть положительное число",
        "role": "Допустимые роли: teacher, student, viewer"
    }
}
```

201 Created
```json
{
    "invitation": "some_link",
    "timer": 240,
    "max_uses": 20,
    "role": "student",
    "expires_at": "2026-11-19T14:30:00Z"
}
```

## POST    /api/v1/groups/invites/resolve — получить информацию о группе по инвайт-токену (сценарий: пользователь ввел инвайт-токен группы)

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

400 Bad Request — токен не передан или битый.
```json
{ 
    "error": "validation_error", 
    "message": "Некорректная инвайт-ссылка" 
}
```

404 Not Found — приглашение не существует.
```json
{ 
    "error": "invitation_not_found", 
    "message": "Инвайт-ссылка не найдена" 
}
```

410 Gone — приглашение истекло или исчерпан лимит использований.
```json
{ 
    "error": "invitation_expired", 
    "message": "Срок действия приглашения истёк" 
}
```

```json
{ 
    "error": "invitation_exhausted", 
    "message": "Лимит использований приглашения исчерпан" 
}
```

200 OK
```json
{
    "group": {
        "id": 5,
        "name": "ПМИ-101",
        "description": "Группа для первокурсников",
        "owner": {
            "id": 42,
            "name": "Ivan",
            "avatar_url": "..."
        }
    }
}
```

## POST   /api/v1/groups/invites/join — вступить в группу по инвайт-токену

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

400 Bad Request — токен не передан или битый.
```json
{ 
    "error": "validation_error", 
    "message": "Некорректная инвайт-ссылка" 
}
```

404 Not Found — приглашение не существует.
```json
{ 
    "error": "invitation_not_found", 
    "message": "Инвайт-ссылка не найдена" 
}
```

409 Conflict — пользователь уже состоит в группе (в т.ч. повторный вызов join).
```json
{ 
    "error": "already_member", 
    "message": "Вы уже состоите в этой группе" 
}
```

410 Gone — приглашение истекло или исчерпан лимит использований..
```json
{ 
    "error": "invitation_expired", 
    "message": "Срок действия приглашения истёк" 
}
```

```json
{ 
    "error": "invitation_exhausted", 
    "message": "Лимит использований приглашения исчерпан" 
}
```
200 OK
```json
{
    "message": "Вы присоединились к группе ПМИ-101",
    "group": {
        "id": 5,
        "name": "ПМИ-101",
        "description": "Группа для первокурсников",
    }
}
```


# Задачи (системные, оцененные, полученные)

> В деталях задачи (системных и оцененных) что указывать (можно просто редиректить на сайт)?

## GET    /api/v1/problems — поиск задач (фильтры указываются как query параметры)

401 Unauthorized — эндпоинт требует JWT (нужен для is_forked).
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

200 OK
```json
{
    "problems": [
        {
            "id": 1,
            "name": "Задача о рюкзаке",
            "link": "https://timus.ru/abc_problem",
            "site": "timus",
            "rate": 4.2,
            "tags": ["dp", "greedy", "рюкзак"],
            "is_forked": true
        },
        {
            "id": 2,
            "name": "Кратчайший путь",
            "link": "https://acmp.ru/xyz",
            "site": "acmp",
            "rate": 3.8,
            "tags": ["графы", "дейкстра"],
            "is_forked": false
        }
    ]
}
```

## GET    /api/v1/problems/{problemId} — детали задачи 

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — задачи нет (в т.ч. если problemId не число).
```json
{ 
    "error": "problem_not_found", 
    "message": "Задача не найдена" 
}
```

200 OK
```json
{
    "problem": {
        "id": 1,
        "name": "Задача о рюкзаке",
        "link": "https://timus.ru/abc_problem",
        "site": "timus",
        "rate": 4.2,
        "tags": ["dp", "greedy", "рюкзак"],
        "is_forked": true
    }
}
```

## POST   /api/v1/problems — создать задачу и форкнуть себе

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

400 Bad Request — невалидный link, tags или rate.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "link": "Некорректная ссылка",
        "tags": "Слишком много тегов (максимум N)",
        "rate": "Оценка должна быть в диапазоне ..."
    }
}
```

400 Bad Request — ссылка не с поддерживаемого сайта
```json
{
    "error": "unsupported_site",
    "message": "Ссылки с этого сайта не поддерживаются",
    "fields": { "link": "Допустимые сайты: timus, acmp, codeforces" }
}
```

409 Conflict — пользователь уже форкнул эту задачу.
```json
{ 
    "error": "already_forked", 
    "message": "Вы уже добавили эту задачу в свой архив" 
}
```

201 Created, name и site извлекаются бэкендом из link
```json
{
    "problem": {
        "id": 1,
        "name": "Задача о рюкзаке",
        "link": "https://timus.ru/abc_problem",
        "site": "timus",
        "rate": 344,
        "tags": ["обратный корень", "дейкстра", "bfs"],
        "is_forked": true
    },
    "my_problem": {
        "id": 1,
        "rate": 344,
        "tags": ["обратный корень", "дейкстра", "bfs"],
        "rated_at": "2026-11-15T14:30:00Z",
        "updated_at": "2026-11-15T15:00:00Z"
    }
}
```

## GET    /api/v1/my-problems — мой личный архив оцененных задач

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

200 OK
```json
{
    "my_problems": [
        {
            "id": 1,
            "problem": {
                "id": 1,
                "name": "Задача о рюкзаке",
                "link": "https://timus.ru/abc_problem",
                "site": "timus"
            },
            "rate": 344,
            "tags": ["обратный корень", "дейкстра"],
            "rated_at": "2026-11-15T14:30:00Z",
            "updated_at": "2026-11-15T15:00:00Z"
        }
    ]
}
```

## GET    /api/v1/my-problems/{id} — моя оцененная задача

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — записи нет или она принадлежит другому пользователю (не раскрываем существование чужих).
```json
{ 
    "error": "my_problem_not_found", 
    "message": "Задача не найдена в вашем архиве" 
}
```

200 OK
```json
{
    "my_problem": {
        "id": 1,
        "problem": {
            "id": 1,
            "name": "Задача о рюкзаке",
            "link": "https://timus.ru/abc_problem",
            "site": "timus"
        },
        "rate": 344,
        "tags": ["обратный корень", "дейкстра"],
        "rated_at": "2026-11-15T14:30:00Z",
        "updated_at": "2026-11-15T15:00:00Z"
    }
}
```

## PATCH  /api/v1/my-problems/{id} — изменить оценку/тэги

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — записи нет или она чужая
```json
{ 
    "error": "my_problem_not_found", 
    "message": "Задача не найдена в вашем архиве" 
}
```

400 Bad Request — невалидные поля.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "tags": "Слишком много тегов (максимум N)",
        "rate": "Оценка должна быть в диапазоне ..."
    }
}
```

200 OK
```json
{
    "my_problem": {
        "id": 1,
        "problem": {
            "id": 1,
            "name": "Задача о рюкзаке",
            "link": "https://timus.ru/abc_problem",
            "site": "timus"
        },
        "rate": 666,
        "tags": ["обратный корень", "bfs"],
        "rated_at": "2026-11-15T14:30:00Z",
        "updated_at": "2026-11-15T16:00:00Z"
    }
}
```

## DELETE /api/v1/my-problems/{id} — убрать из личного архива

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — записи нет или она чужая.
```json
{ 
    "error": "my_problem_not_found", 
    "message": "Задача не найдена в вашем архиве" 
}
```

200 OK
```json
{ "message": "Задача удалена из личного архива" }
```


# Пуллы задач

> В целом мало данных по этой части. Нуждается в доработке. Что происходит при создании пула? Какие поля ему нужны? и т.п.

## GET    /api/v1/pools — список моих пуллов

200 OK
```json
{
    "pools": [
        {
            "id": 1,
            "name": "Подготовка к олимпиаде",
            "description": "Мои лучшие задачи",
            "tags": ["dp", "graphs"],
            "tasks_count": 12,
            "is_archived": false,
            "created_at": "2026-11-15T15:00:00Z",
            "updated_at": "2026-11-15T15:00:00Z"
        },
        {
            "id": 2,
            "name": "Старые задачи",
            "description": "",
            "tags": [],
            "tasks_count": 5,
            "is_archived": true,
            "created_at": "2026-10-01T10:00:00Z",
            "updated_at": "2026-11-01T12:00:00Z"
        }
    ]
}
```

## POST   /api/v1/pools — создать пулл 

201 Created
```json
{
    {
    "pool": {
        "id": 3,
        "name": "Подготовка к олимпиаде",
        "description": "Мои лучшие задачи",
        "tags": ["dp", "graphs"],
        "is_archived": false,
        "created_at": "2026-11-15T16:00:00Z",
        "updated_at": "2026-11-15T16:00:00Z",
        "tasks": [
            {
                "id": 101,
                "problem": {
                    "id": 42,
                    "name": "Задача о рюкзаке",
                    "link": "https://timus.ru/abc_problem",
                    "site": "timus"
                },
                "rate": 344,
                "tags": ["dp"]
            },
            {
                "id": 102,
                "problem": {
                    "id": 43,
                    "name": "A. Theatre Square",
                    "link": "https://codeforces.com/problemset/problem/1/A",
                    "site": "codeforces"
                },
                "rate": 800,
                "tags": ["math", "implementation"]
            }
        ]
    }
}
}
```

## GET    /api/v1/pools/{poolId} — информация о пулле (задачи, описание)

200 OK
```json
{
    "pool": {
        "id": 3,
        "name": "Подготовка к олимпиаде",
        "description": "Мои лучшие задачи",
        "tags": ["dp", "graphs"],
        "is_archived": false,
        "created_at": "2026-11-15T16:00:00Z",
        "updated_at": "2026-11-15T16:00:00Z",
        "tasks": [
            {
                "id": 101,
                "problem": {
                    "id": 42,
                    "name": "Задача о рюкзаке",
                    "link": "https://timus.ru/abc_problem",
                    "site": "timus"
                },
                "rate": 344,
                "tags": ["dp"]
            },
            {
                "id": 102,
                "problem": {
                    "id": 43,
                    "name": "A. Theatre Square",
                    "link": "https://codeforces.com/problemset/problem/1/A",
                    "site": "codeforces"
                },
                "rate": 800,
                "tags": ["math", "implementation"]
            }
        ]
    }
}
```

## PATCH  /api/v1/pools/{poolId} — редактировать пулл (название, описание)

200 OK
```json
{
    "pool": {
        "id": 1,
        "name": "Обновленное название",
        "description": "Новое описание",
        "tags": ["dp", "graphs", "math"],
        "tasks_count": 12,
        "is_archived": false,
        "created_at": "2026-11-15T15:00:00Z",
        "updated_at": "2026-11-15T16:30:00Z"
    }
}
```

## DELETE /api/v1/pools/{poolId} — удалить пулл (фактически → в архив)

200 OK
```json
{ "message": "Пулл перемещён в архив" }
```

## POST   /api/v1/pools/{poolId}/tasks — добавить задачу в пулл

200 OK
```json
{
    "task": {
        "id": 44,
        "problem": {
            "id": 3,
            "name": "Новая задача",
            "link": "https://codeforces.com/...",
            "site": "codeforces"
        },
        "rate": 100,
        "tags": ["math"]
    }
}
```

## DELETE /api/v1/pools/{poolId}/tasks/{problemId} — убрать задачу из пулла

200 OK
```json
{ "message": "Задача удалена из пулла" }
```

## PATCH  /api/v1/pools/{poolId}/unarchive — вернуть из архива

200 OK
```json
{ "message": "Пулл восстановлен из архива" }
```

## GET    /api/v1/received-pools — полученные пуллы (geted)

## POST   /api/v1/received-pools — добавить полученный пулл по share-токену

## DELETE /api/v1/received-pools/{id} — удалить полученный пулл

## POST   /api/v1/pools/{poolId}/fork — форкнуть пулл себе (откроется окно настройки)

## POST   /api/v1/pools/{poolId}/share — создать share-token на пулл (с лимитами)


# Контесты

> Здесь упрощенная реализация: нельзя добавлять задачи (можно тоьлко добавить пулл), нельзя указывать учеников к задаче.

## GET    /api/v1/groups/{groupId}/contests — список контестов группы

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — текущий пользователь не состоит в группе.
```json
{ 
    "error": "forbidden", 
    "message": "Нет доступа к этой группе" 
}
```

404 Not Found — группы нет (в т.ч. если groupId не число).
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

200 OK
```json
{
    "contests":[
        {
            "id": 42,
            "name": "Пара 1",
            "description": "Для пары 1",
            "created_at": "2026-11-15T15:00:00Z",
            "updated_at": "2026-11-15T15:00:00Z",
            "starts_at": "2026-11-07T14:30:00Z",
            "ends_at": "2026-11-09T14:30:00Z",
            "pool": {
                "id": 7,
                "name": "Пулл 1"
            },
            "problems_count": 12
        },
        {
            "id": 43,
            "name": "Пара 2",
            "description": "Для пары 2",
            "created_at": "2026-11-15T15:00:00Z",
            "updated_at": "2026-11-15T15:00:00Z",
            "starts_at": "2026-11-07T14:30:00Z",
            "ends_at": "2026-11-09T14:30:00Z",
            "pool": {
                "id": 8,
                "name": "Пулл 2"
            },
            "problems_count": 12
        }
    ]
}
```

## POST   /api/v1/groups/{groupId}/contests — создать контест

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — текущий пользователь не состоит в группе.
```json
{ 
    "error": "forbidden", 
    "message": "Нет доступа к этой группе" 
}
```

403 Forbidden — состоит в группе, но нет прав на создание (только owner/teacher).
```json
{ 
    "error": "forbidden", 
    "message": "Только владелец или преподаватель может создать контест" 
}
```

404 Not Found — группы нет (в т.ч. если groupId не число).
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

404 Not Found — пулла нет (в т.ч. если poolId не число).
```json
{ 
    "error": "pool_not_found", 
    "message": "Пулл задач не найден" 
}
```

400 Bad Request — невалидные поля.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "name": "Имя обязательно и не должно быть пустым (максимум 100 символов)",
        "description": "Описание слишком длинное (максимум 1000 символов)",
        "starts_at": "Обязательное поле в формате ISO 8601",
        "ends_at": "Обязательное поле в формате ISO 8601",
        "pool": "Обязательное поле, положительное число"
    }
}
```

400 Bad Request — ends_at раньше starts_at.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": { "ends_at": "Дата окончания должна быть позже даты начала" }
}
```

201 Created
```json
{
    "contest":
    {
        "id": 42,
        "name": "Пара 1",
        "description": "Для пары 1",
        "created_at": "2026-11-15T15:00:00Z",
        "updated_at": "2026-11-15T15:00:00Z",
        "starts_at": "2026-11-07T14:30:00Z",
        "ends_at": "2026-11-09T14:30:00Z",
        "pool": { "id": 7, "name": "Пулл 1" },
        "problems_count": 12,
        "problems": 
        [
            {
                "id": 1,
                "problem": {
                    "id": 1,
                    "name": "Задача о рюкзаке",
                    "link": "https://timus.ru/abc_problem",
                    "site": "timus"
                },
                "rate": 344,
                "tags": ["обратный корень", "дейкстра"]
            }
        ]
    }
}
```

## GET    /api/v1/groups/{groupId}/contests/{contestId} — детали контеста

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — текущий пользователь не состоит в группе.
```json
{ 
    "error": "forbidden", 
    "message": "Нет доступа к этой группе" 
}
```

404 Not Found — группы нет (в т.ч. если groupId не число).
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

404 Not Found — контеста нет (в т.ч. если contestId не число).
```json
{ 
    "error": "contest_not_found", 
    "message": "Контест не найден" 
}
```

200 OK
```json
{
    "contest":
    {
        "id": 42,
        "name": "Пара 1",
        "description": "Для пары 1",
        "created_at": "2026-11-15T15:00:00Z",
        "updated_at": "2026-11-15T15:00:00Z",
        "starts_at": "2026-11-07T14:30:00Z",
        "ends_at": "2026-11-09T14:30:00Z",
        "pool": { "id": 7, "name": "Пулл 1" },
        "problems_count": 12,
        "problems": 
        [
            {
                "id": 1,
                "problem": {
                    "id": 1,
                    "name": "Задача о рюкзаке",
                    "link": "https://timus.ru/abc_problem",
                    "site": "timus"
                },
                "rate": 344,
                "tags": ["обратный корень", "дейкстра"]
            }
        ]
    }
}
```

## PATCH  /api/v1/groups/{groupId}/contests/{contestId} — редактировать контест (имя, даты, описание)

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — текущий пользователь не состоит в группе.
```json
{ 
    "error": "forbidden", 
    "message": "Нет доступа к этой группе" 
}
```

403 Forbidden — нет прав на редактирование (только owner/teacher).
```json
{ 
    "error": "forbidden", 
    "message": "Только владелец или преподаватель может редактировать контест" 
}
```

404 Not Found — группы нет (в т.ч. если groupId не число).
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

404 Not Found — контеста нет.
```json
{ 
    "error": "contest_not_found", 
    "message": "Контест не найден" 
}
```

400 Bad Request — невалидные поля.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "name": "Имя не может быть пустым (максимум 100 символов)",
        "description": "Описание слишком длинное (максимум 1000 символов)",
        "starts_at": "Обязательное поле в формате ISO 8601",
        "ends_at": "Обязательное поле в формате ISO 8601"
    }
}
```

400 Bad Request — ends_at раньше starts_at (с учётом уже сохранённых значений, если в PATCH пришло только одно из полей).
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": { "ends_at": "Дата окончания должна быть позже даты начала" }
}
```

400 Bad Request — попытка изменить pool (нельзя в упрощённой реализации).
```json
{
    "error": "field_not_editable",
    "message": "Пулл нельзя изменить после создания контеста",
    "fields": { "pool": "Поле только для чтения после создания" }
}
```

200 OK
```json
{
    "contest":
    {
        "id": 42,
        "name": "Пара 1",
        "description": "Для пары 1",
        "created_at": "2026-11-15T15:00:00Z",
        "updated_at": "2026-11-15T15:00:00Z",
        "starts_at": "2026-11-07T14:30:00Z",
        "ends_at": "2026-11-09T14:30:00Z",
        "pool": { "id": 7, "name": "Пулл 1" },
        "problems_count": 12,
        "problems": 
        [
            {
                "id": 1,
                "problem": {
                    "id": 1,
                    "name": "Задача о рюкзаке",
                    "link": "https://timus.ru/abc_problem",
                    "site": "timus"
                },
                "rate": 344,
                "tags": ["обратный корень", "дейкстра"]
            }
        ]
    }
}
```

## DELETE /api/v1/groups/{groupId}/contests/{contestId} — удалить контест

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

403 Forbidden — текущий пользователь не состоит в группе.
```json
{ 
    "error": "forbidden", 
    "message": "Нет доступа к этой группе" 
}
```

403 Forbidden — нет прав на удаление (только owner/teacher)
```json
{ 
    "error": "forbidden", 
    "message": "Только владелец или преподаватель может удалить контест" 
}
```

404 Not Found — группы нет (в т.ч. если groupId не число).
```json
{ 
    "error": "group_not_found", 
    "message": "Группа не найдена" 
}
```

404 Not Found — контеста нет.
```json
{ 
    "error": "contest_not_found", 
    "message": "Контест не найден" 
}
```

200 OK
```json
{ "message": "Контест удален" }
```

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

## GET    /api/v1/tags — список системных тэгов

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

200 OK
```json
{
    "tags": [
        { "id": 1, "name": "bfs" },
        { "id": 2, "name": "dfs" },
        { "id": 3, "name": "Дейкстра" },
        { "id": 4, "name": "dp" }
    ]
}
```

## GET    /api/v1/my-tags — мои кастомные тэги

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

200 OK
```json
{
    "tags": [
        { "id": 10, "name": "myTag" },
        { "id": 11, "name": "очень сложная задача" }
    ]
}
```

## POST   /api/v1/my-tags — создать кастомный тэг

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

400 Bad Request — невалидное имя тэга.
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "name": "Имя тэга обязательно и не должно превышать 50 символов"
    }
}
```

409 Conflict — тэг с таким именем уже существует (либо в системных, либо в кастомных текущего пользователя).
```json
{ 
    "error": "tag_already_exists", 
    "message": "Тэг с таким именем уже существует" 
}
```

201 Created
```json
{
    "tag": {
        "id": 12,
        "name": "новый тэг"
    }
}
```

## DELETE /api/v1/my-tags/{tagId} — удалить кастомный тэг

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — тэга нет или он принадлежит другому пользователю (или это системный тэг, который нельзя удалить).
```json
{ 
    "error": "tag_not_found", 
    "message": "Тэг не найден" 
}
```

200 OK
```json
{ "message": "Тэг удалён" }
```

## GET    /api/v1/presets — мои пресеты фильтров

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

200 OK
```json
{
    "presets": [
        {
            "id": 1,
            "name": "Мои сильные студенты",
            "filters": {
                "contests": [1, 2, 3],
                "students": [10, 11, 12],
                "format": ["icpc"],
                "only_full_scores": true,
                "show_upsolving": false,
                "testing_system": ["codeforces", "timus"]
            }
        },
        {
            "id": 2,
            "name": "IOI + апсолвинг",
            "filters": {
                "contests": [],
                "students": [],
                "format": ["ioi"],
                "only_full_scores": true,
                "show_upsolving": true,
                "testing_system": ["acmp"]
            }
        }
    ]
}
```

## POST   /api/v1/presets — сохранить пресет. 

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

400 Bad Request — невалидное имя или некорректные фильтры
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "name": "Имя пресета обязательно (максимум 100 символов)",
        "filters.contests": "Ожидается массив чисел",
        "filters.format": "Допустимые значения: icpc, ioi",
        "filters.only_full_scores": "Допустимые значения: true, false"
    }
}
```

409 Conflict — пресет с таким именем уже существует (если имена уникальны).
```json
{ 
    "error": "preset_already_exists", 
    "message": "Пресет с таким именем уже существует" 
}
```

201 Created
```json
{
    "preset": {
        "id": 3,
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
}
```

## PUT    /api/v1/presets/{presetId} — перезаписать существующий пресет. 

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — пресета нет или он принадлежит другому пользователю.
```json
{ 
    "error": "preset_not_found", 
    "message": "Пресет не найден" 
}
```

400 Bad Request — некорректные фильтры
```json
{
    "error": "validation_error",
    "message": "Некорректные данные",
    "fields": {
        "name": "Имя пресета обязательно (максимум 100 символов)",
        "filters.testing_system": "Допустимые значения: codeforces, timus, acmp",
        "filters.students": "Ожидается массив чисел"
    }
}
```

200 OK
```json
{
    "preset": {
        "id": 3,
        "name": "myPreset",
        "filters": {
            "contests": [4, 5],
            "students": [13, 14],
            "format": ["ioi"],
            "only_full_scores": false,
            "show_upsolving": true,
            "testing_system": ["timus"]
        }
    }
}
```

## DELETE /api/v1/presets/{presetId} — удалить пресет

401 Unauthorized
```json
{ 
    "error": "unauthorized", 
    "message": "Требуется авторизация" 
}
```

404 Not Found — пресета нет или он чужой.
```json
{ 
    "error": "preset_not_found", 
    "message": "Пресет не найден" 
}
```

200 OK
```json
{ "message": "Пресет удалён" }
```

# Поддержка

> Нет информации по блоку

**GET    /api/v1/support/faq**                 — FAQ (с учётом типа аккаунта)

**GET    /api/v1/support/dialogs**             — мои диалоги с поддержкой

**POST   /api/v1/support/dialogs**             — создать диалог (тема: confirmed_teacher, suggestion, classic, complaint)

**GET    /api/v1/support/dialogs/{dialogId}**  — сообщения диалога

**POST   /api/v1/support/dialogs/{dialogId}/messages** — отправить сообщение