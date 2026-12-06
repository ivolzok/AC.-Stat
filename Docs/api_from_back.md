**Api между front и back частью**

*В этом файле json указывает, что приходит c Back части*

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
        "name": "Ivan",
        "organization": "УрФУ",
        "status": "teacher"
    }
}
```

## POST   /api/v1/auth/register — регистрация.

400 Bad Request — невалидные поля.
```json
{
  "title": "Ошибка валидации",
  "status": 400,
  "errors": {
    "email": [
      "Неверный формат"
    ],
    "password": [
      "Пароль должен иметь не мении 8 символов"
    ]
  }
}
```

409 Conflict — email уже зарегистрирован и подтверждён.
```json
{
  "title": "Аккаунт с этой почтой уже существует",
  "status": 409,
  "errors": {
    "$": [
      "Аккаунт с этой почтой уже существует"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

201 Created
```json
{
    "message": "Для завершения регистрации подтвердите почту"
}
```

## POST   /api/v1/auth/register/confirmation — Отправить код подтверждения на почту

400 Bad Request — невалидные поля.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "email": [
      "Поле обязательно",
      "неверный формат"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — нет записи для подтверждения.
```json
{
  "title": "Незавершённая регистрация не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Незавершённая регистрация не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

429 Too Many Requests — не истёк минимальный интервал между отправками кодов.
```json
{
  "title": "Слишком частая отправка кода подтверждения",
  "status": 429,
  "errors": {
    "$": [
      "Повторная отправка кода доступна через 35 секунд"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Код подтверждения отправлен на example@gmail.com"
}
```

## POST   /api/v1/auth/register/confirmation-code — Ввести код подтверждения с почты

400 Bad Request — код неверный.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "email": [
      "Обязательное поле",
      "Неверный формат"
    ],
    "password": [
      "Обязательное поле"
    ],
    "code": [
      "Обязательное поле",
      "Некорректный формат кода"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — неверный пароль или код подтверждения.
```json
{
  "title": "Неверный пароль или код подтверждения",
  "status": 400,
  "errors": {
    "$": [
      "Неверный пароль или код подтверждения"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — код подтверждения ещё не был отправлен.
```json
{
  "title": "Код подтверждения не был отправлен",
  "status": 400,
  "errors": {
    "$": [
      "Код подтверждения не был отправлен"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — Незавершённая регистрация не найдена
```json
{
  "title": "Незавершённая регистрация не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Незавершённая регистрация не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

409 Conflict — пользователь уже подтверждён
```json
{
  "title": "Аккаунт с этой почтой уже существует",
  "status": 409,
  "errors": {
    "$": [
      "Аккаунт с этой почтой уже существует"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

410 Gone — код истёк.
```json
{
  "title": "Срок годности кода истек",
  "status": 410,
  "errors": {
    "$": [
      "Срок годности кода истек"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

429 Too Many Requests — превышена допустимая частота проверки кода.
```json
{
  "title": "Слишком частая проверка кода подтверждения",
  "status": 429,
  "errors": {
    "$": [
      "Повторная проверка кода доступна через 42 секунды"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Почта подтверждена"
}
```

## POST   /api/v1/auth/login — вход. Назначается JWT токен, если is_verified = true. Frontend сохраняет токен в SessionStorage

400 Bad Request — не переданы email/password.
```json
{
  "title": "ОOne or more validation errors occurred.",
  "status": 400,
  "errors": {
    "email": [
      "Обязательное поле",
      "Неверный формат"
    ],
    "password": [
      "Обязательное поле"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

401 Unauthorized — неверный email или пароль.
```json
{
  "title": "Неверный логин или пароль",
  "status": 401,
  "errors": {
    "$": [
      "Неверный логин или пароль"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{ 
    "message": "Успешный вход",
    "token": "eyJhbGciOiJIUzI1NiIs..."
}
```

## POST   /api/v1/auth/logout — выход. Front удаляет токен из SessionStorage

401 Unauthorized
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
    "message": "Успешный выход"
}
```

## PUT    /api/v1/auth/me — обновить основную страницу профиля

401 Unauthorized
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

400 Bad Request — невалидные поля
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
      "Имя не может быть пустым",
      "Длина поля не более 150 символов"
    ],
    "organization": [
      "Длина поля не более 150 символов"
    ],
    "status": [
      "Доступные статусы: teacher, student"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Данные обновлены"
}
```

## GET    /api/v1/auth/me/testing-accounts — получить страницу со ссылками

401 Unauthorized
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

400 Bad Request — невалидные данные
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "platform": [
      "Доступные платформы: timus, acmp"
    ],
    "link": [
      "Неверная ссылка"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Ссылка сохранена"
}
```

## GET    /api/v1/users/{id} — Получить информацию о пользовтеле

404 Not Found — пользователя нет.
```json
{
  "title": "Пользователь не найден",
  "status": 404,
  "errors": {
    "$": [
      "Пользователь не найден"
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


# Группы и участники

## GET    /api/v1/groups — список моих групп 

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
    "groups": [
        {
            "id": 1,
            "name": "Шоп 26-27",
            "description": "",
            "role": "manager",
            "userCount": 10
        },
        {
            "id": 2,
            "name": "ПМИ-101",
            "description": "Группа для первокурсников",
            "role": "student",
            "userCount": 12
        }
    ]
}
```

## POST   /api/v1/groups — создать группу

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

403 Forbidden — нет прав на создание (статус Student).
```json
{
  "title": "Создать группу можно только со статусом Teacher",
  "status": 403,
  "errors": {
    "$": [
      "Создать группу можно только со статусом Teacher"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные поля.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
      "Имя обязательно",
      "Максимальная длина 100 символов"
    ],
    "description": [
      "Максимальная длина 1000 символов"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

201 Created
```json
{
  "message": "Группа создана"
}
```

## GET    /api/v1/groups/{groupId} — информация о группе (JWT Token)

401 Unauthorized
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

403 Forbidden — текущий пользователь не состоит в группе.
```json
{
  "title": "Нет доступа к этой группе",
  "status": 403,
  "errors": {
    "$": [
      "Нет доступа к этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет (в т.ч. если groupId не число).
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
  "id": 1,
  "name": "Шоп 26-27",
  "description": "Описание группы",
  "role": "manager",
  "userCount": 13
}
```

## PUT    /api/v1/groups/{groupId} — изменить группу (название и описание)

401 Unauthorized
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

403 Forbidden — нет прав на редактирование (не manager).
```json
{
  "title": "Недостаточно прав для редактирования группы",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для редактирования группы"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет.
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные поля.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
      "Имя не может быть пустым",
      "Максимальная длина 100 символов"
    ],
    "description": [
      "Максимальная длина 1000 символов"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Данные изменены"
}
```

## DELETE /api/v1/groups/{groupId} — удалить группу

401 Unauthorized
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

403 Forbidden — удалять может только manager.
```json
{
  "title": "Недостаточно прав для удаления группы",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для удаления группы"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет.
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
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

403 Forbidden — не состоит в группе.
```json
{
  "title": "Нет доступа к этой группе",
  "status": 403,
  "errors": {
    "$": [
      "Нет доступа к этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет.
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "members": [
        {
            "id": 42,
            "name": "Ivan",
            "role": "manager"
        },
        {
            "id": 43,
            "name": "Petr",
            "role": "student"
        },
        {
            "id": 44,
            "name": "Anna",
            "role": "student"
        }
    ]
}
```

## DELETE /api/v1/groups/{groupId}/members/{userId} — удалить участника

401 Unauthorized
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

403 Forbidden — удалять может только manager.
```json
{
  "title": "Недостаточно прав для удаления участника",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для удаления участника"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

403 Forbidden — Manager не можеть удалить другого Manager.
```json
{
    "title": "Нельзя удалить менеджера группы",
    "status": 403,
    "errors": {
        "$": [
            "Нельзя удалить менеджера группы"
        ]
    }
}
```

404 Not Found — группы нет (вообще или у пользователя).
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — участника нет.
```json
{
  "title": "Участник не найден",
  "status": 404,
  "errors": {
    "$": [
      "Участник не найден"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{ 
    "message": "Участник удалён из группы" 
}
```


## PUT    /api/v1/groups/{groupId}/members/{userId} — изменить роль участника

401 Unauthorized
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

403 Forbidden — Менять роль может только manager; Поменять роль у manager уже нельзя
```json
{
  "title": "Недостаточно прав для изменения роли",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для изменения роли"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет.
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — участника нет.
```json
{
  "title": "Участник не найден в группе",
  "status": 404,
  "errors": {
    "$": [
      "Участник не найден в группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидная роль.
```json
{
  "title": "Некорректная роль",
  "status": 400,
  "errors": {
    "role": [
      "Допустимые роли: manager, student"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Роль измененена"
}
```

## GET    /api/v1/groups/{groupId}/invites - Получить активные инвайт ссылки группы

401 Unauthorized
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

403 Forbidden — нет прав (только manager).
```json
{
  "title": "Недостаточно прав для просмотра инвайт-ссылки",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для просмотра инвайт-ссылки"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет.
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
  "invites":[
    {
      "id": 1,
      "link": "some_link",
      "maxUses": 20,
      "role": "student"
    },
    {
      "id": 2,
      "link": "some_link",
      "maxUses": 20,
      "role": "manager"
    }
  ]
}
```

## POST   /api/v1/groups/{groupId}/invites — создать инвайт-ссылку (с лимитом человек) 

401 Unauthorized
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

403 Forbidden — нет прав (только manager).
```json
{
  "title": "Недостаточно прав для создания инвайт-ссылки",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для создания инвайт-ссылки"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет.
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные maxUses или role.
```json
{
  "title": "Некорректная роль",
  "status": 400,
  "errors": {
    "maxUses": [
      "Поле должно быть положительным числом"
    ],
    "role": [
      "Допустимые роли: student, manager"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

201 Created
```json
{
  "message": "Ссылка создана"
}
```

## DELETE  /api/v1/groups/{groupId}/invites/{inviteId} - Удалить активную инвайт ссылку

401 Unauthorized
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

403 Forbidden — нет прав (только manager).
```json
{
  "title": "Недостаточно прав для удаления инвайт-ссылки",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для удаления инвайт-ссылки"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет.
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — ссылки нет нет.
```json
{
  "title": "Инвайт ссылка не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Инвайт ссылка не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
  "message": "Ссылка удалена"
}
```

## POST    /api/v1/groups/invites/resolve — получить информацию о группе по инвайт-ссылке (сценарий: пользователь ввел инвайт-ссылку группы)

401 Unauthorized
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

400 Bad Request — токен не передан или битый.
```json
{
  "title": "Некорректная инвайт-ссылка",
  "status": 400,
  "errors": {
    "$": [
      "Некорректная инвайт-ссылка"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — приглашение не существует.
```json
{
  "title": "Инвайт-ссылка не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Инвайт-ссылка не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

410 Gone — исчерпан лимит использований
```json
{
  "title": "Лимит использований приглашения исчерпан",
  "status": 410,
  "errors": {
    "$": [
      "Лимит использований приглашения исчерпан"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "role": "student",
    "group": {
        "id": 5,
        "name": "ПМИ-101",
        "description": "Группа для первокурсников",
        "userCount": 12
    }
}
```

## POST   /api/v1/groups/invites/join — вступить в группу по инвайт-ссылке

401 Unauthorized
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

400 Bad Request — токен не передан или битый.
```json
{
  "title": "Некорректная инвайт-ссылка",
  "status": 400,
  "errors": {
    "$": [
      "Некорректная инвайт-ссылка"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — приглашение не существует.
```json
{
  "title": "Инвайт-ссылка не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Инвайт-ссылка не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

409 Conflict — пользователь уже состоит в группе.
```json
{
  "title": "Вы уже состоите в этой группе",
  "status": 409,
  "errors": {
    "$": [
      "Вы уже состоите в этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

410 Gone — исчерпан лимит использований
```json
{
  "title": "Лимит использований приглашения исчерпан",
  "status": 410,
  "errors": {
    "$": [
      "Лимит использований приглашения исчерпан"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```
200 OK
```json
{
  "message": "Вы присоединились к группе"
}
```

## GET /api/v1/groups/{groupId}/results

401 Unauthorized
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

403 Forbidden — текущий пользователь не состоит в группе.
```json
{
  "title": "Нет доступа к этой группе",
  "status": 403,
  "errors": {
    "$": [
      "Нет доступа к этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет.
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
  "summary": {
    "studentsCount": 3,
    "contestsCount": 2,
    "problemsCount": 4
  },
  "contests": [
    {
      "id": 1,
      "name": "вап",
      "problems": [
        {
          "id": 1,
          "letter": "A",
          "problem": {
            "id": 10,
            "name": "Учебный пример № 6",
            "site": "timus"
          },
          "points": 2
        },
        {
          "id": 2,
          "letter": "B",
          "problem": {
            "id": 11,
            "name": "A+B Problem",
            "site": "acmp"
          },
          "points": 10
        }
      ]
    },
    {
      "id": 2,
      "name": "итмитм",
      "problems": [
        {
          "id": 3,
          "letter": "A",
          "problem": {
            "id": 12,
            "name": "Учебный пример № 3",
            "site": "timus"
          },
          "points": 15
        },
        {
          "id": 4,
          "letter": "B",
          "problem": {
            "id": 13,
            "name": "1, 10, 100, 1000...",
            "site": "acmp"
          },
          "points": 7
        }
      ]
    }
  ],
  "students": [
    {
      "id": 42,
      "name": "Илья Кузнецов",
      "results": [
        {
          "contestId": 1,
          "contestProblemId": 1,
          "status": "success",
          "attempts": 1,
          "solvedAfterContest": false
        },
        {
          "contestId": 1,
          "contestProblemId": 2,
          "status": "success",
          "attempts": 3,
          "solvedAfterContest": false
        },
        {
          "contestId": 2,
          "contestProblemId": 3,
          "status": "success",
          "attempts": 1,
          "solvedAfterContest": false
        }
      ]
    },
    {
      "id": 43,
      "name": "Екатерина Орлова",
      "results": [
        {
          "contestId": 1,
          "contestProblemId": 1,
          "status": "success",
          "attempts": 2,
          "solvedAfterContest": false
        },
        {
          "contestId": 2,
          "contestProblemId": 3,
          "status": "success",
          "attempts": 1,
          "solvedAfterContest": false
        },
        {
          "contestId": 2,
          "contestProblemId": 4,
          "status": "failed",
          "attempts": 1,
          "solvedAfterContest": false
        }
      ]
    }
  ]
}
```

# Задачи (системные, оцененные)

## GET    /api/v1/problems — список задач

401 Unauthorized — эндпоинт требует JWT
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

403 Forbidden — нет прав на доступ к задачам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к задачам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к задачам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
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
            "rate": 42,
            "tags": ["dp", "greedy", "рюкзак"]
        },
        {
            "id": 2,
            "name": "Кратчайший путь",
            "link": "https://acmp.ru/xyz",
            "site": "acmp",
            "rate": 38,
            "tags": ["графы", "дейкстра"]
        }
    ]
}
```

## GET    /api/v1/problems/{problemId} — детали задачи 

401 Unauthorized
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

403 Forbidden — нет прав на доступ к задачам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к задачам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к задачам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — задачи нет (в т.ч. если problemId не число).
```json
{
  "title": "Задача не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Задача не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "id": 1,
    "name": "Задача о рюкзаке",
    "link": "https://timus.ru/abc_problem",
    "site": "timus",
    "rate": 4.2,
    "tags": ["dp", "greedy", "рюкзак"],
    "statement": "Тут написано условия задачи со страницы сайта",
    "isForked": true
}
```

## POST   /api/v1/problems — создать задачу и форкнуть себе

401 Unauthorized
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

403 Forbidden — нет прав на доступ к задачам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к задачам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к задачам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидный link, tags или rate.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "link": [
      "Некорректная ссылка"
    ],
    "tagsId": [
      "Слишком много тегов (максимум 10)",
      "Тег не найден"
    ],
    "rate": [
      "Оценка должна быть в диапазоне от 0 до 1000"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — ссылка не с поддерживаемого сайта
```json
{
  "title": "Недопустимый сайт",
  "status": 400,
  "errors": {
    "link": [
      "Допустимые сайты: timus, acmp"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

409 Conflict — пользователь уже форкнул эту задачу.
```json
{
  "title": "Вы уже добавили эту задачу в свой архив",
  "status": 409,
  "errors": {
    "$": [
      "Вы уже добавили эту задачу в свой архив"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

201 Created, name и site извлекаются бэкендом из link
```json
{
    "message": "Задача добавлена"
}
```

## GET    /api/v1/my-problems — мой личный архив оцененных задач

401 Unauthorized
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

403 Forbidden — нет прав на доступ к задачам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к задачам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к задачам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "myProblems": [
        {
            "id": 1,
            "problem": {
                "id": 1,
                "name": "Задача о рюкзаке",
                "site": "timus"
            },
            "rate": 344,
            "tags": ["обратный корень", "дейкстра"]
        },
        {
            "id": 2,
            "problem": {
                "id": 2,
                "name": "A+B",
                "site": "timus"
            },
            "rate": 10,
            "tags": ["математика"]
        }
    ]
}
```

## GET    /api/v1/my-problems/{id} — моя оцененная задача

401 Unauthorized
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

403 Forbidden — нет прав на доступ к задачам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к задачам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к задачам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — записи нет или она принадлежит другому пользователю (не раскрываем существование чужих).
```json
{
  "title": "Задача не найдена в вашем архиве",
  "status": 404,
  "errors": {
    "$": [
      "Задача не найдена в вашем архиве"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
  "id": 1,
  "problem": {
    "id": 1,
    "name": "Задача о рюкзаке",
    "link": "https://timus.ru/abc_problem",
    "site": "timus",
    "rate": 100,
    "tags": ["dp", "greedy", "рюкзак"]
  },
  "rate": 344,
  "tags": ["обратный корень", "дейкстра"]
}
```

## PUT    /api/v1/my-problems/{id} — изменить оценку/тэги. Изменения отражаются во всех активных пуллах

401 Unauthorized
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

403 Forbidden — нет прав на доступ к задачам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к задачам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к задачам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — записи нет или она чужая
```json
{
  "title": "Задача не найдена в вашем архиве",
  "status": 404,
  "errors": {
    "$": [
      "Задача не найдена в вашем архиве"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные поля.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "tagsId": [
      "Слишком много тегов (максимум 10)",
      "Тег не найден"
    ],
    "rate": [
      "Оценка должна быть в диапазоне от 0 до 1000"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Данные изменены"
}
```

## DELETE /api/v1/my-problems/{id} — убрать из личного архива. Задача исчезает из всех активных пуллов

401 Unauthorized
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

403 Forbidden — нет прав на доступ к задачам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к задачам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к задачам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — записи нет или она чужая.
```json
{
  "title": "Задача не найдена в вашем архиве",
  "status": 404,
  "errors": {
    "$": [
      "Задача не найдена в вашем архиве"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{ "message": "Задача удалена из личного архива" }
```


# Пуллы задач

## GET    /api/v1/pools/active — список моих активных пуллов

401 Unauthorized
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

403 Forbidden — нет прав на доступ к пуллам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к пуллам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к пуллам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "pools": [
        {
            "id": 1,
            "name": "Подготовка к олимпиаде",
            "description": "Мои лучшие задачи",
            "tags": ["dp", "graphs"],
            "tasksCount": 12
        },
        {
            "id": 2,
            "name": "Старые задачи",
            "description": "",
            "tags": [],
            "tasksCount": 5
        }
    ]
}
```

## GET    /api/v1/pools/archive — список моих архивных пуллов

401 Unauthorized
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

403 Forbidden — нет прав на доступ к пуллам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к пуллам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к пуллам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "pools": [
        {
            "id": 1,
            "name": "Подготовка к олимпиаде",
            "description": "Мои лучшие задачи",
            "tags": ["dp", "graphs"],
            "tasksCount": 12
        },
        {
            "id": 2,
            "name": "Старые задачи",
            "description": "",
            "tags": [],
            "tasksCount": 5
        }
    ]
}
```

## POST   /api/v1/pools/active — создать пулл 

401 Unauthorized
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

403 Forbidden — нет прав на доступ к пуллам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к пуллам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к пуллам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные поля.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
        "Имя обязательно",
        "Максимальная длина 100 символов"
    ],
    "description": [
        "Максимальная длина 1000 символов"
    ],
    "tagsId": [
      "Слишком много тегов (максимум 10)",
      "Тег не найден"
    ],
    "problemsId": [
      "Задачи не могут повторяться",
      "Id задачи не может быть отрицательным"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — Задача в спсике myProblemsId отсутствует в моих оцененных задачах
```json
{
  "title": "Задача не найдена в вашем архиве",
  "status": 404,
  "errors": {
    "$": [
      "Задача не найдена в вашем архиве"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

201 Created
```json
{
    "message": "Пулл создан"
}
```

## GET    /api/v1/pools/active/{poolId} — информация о активном пулле (задачи, описание)

401 Unauthorized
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

403 Forbidden — нет прав на доступ к пуллам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к пуллам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к пуллам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — записи нет или она чужая.
```json
{
  "title": "Пулл не найден в ваших активных пуллах",
  "status": 404,
  "errors": {
    "$": [
      "Пулл не найден в ваших активных пуллах"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "id": 3,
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
```

## GET    /api/v1/pools/archive/{poolId} — информация о архивном пулле (задачи, описание)

401 Unauthorized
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

403 Forbidden — нет прав на доступ к пуллам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к пуллам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к пуллам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — записи нет или она чужая.
```json
{
  "title": "Пулл не найден в вашем архиве",
  "status": 404,
  "errors": {
    "$": [
      "Пулл не найден в вашем архиве"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
  "id": 3,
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
```

## PUT    /api/v1/pools/active/{poolId} — редактировать активный пулл

401 Unauthorized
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

403 Forbidden — нет прав на доступ к пуллам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к пуллам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к пуллам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — записи нет или она чужая.
```json
{
  "title": "Пулл не найден в ваших активных пуллах",
  "status": 404,
  "errors": {
    "$": [
      "Пулл не найден в ваших активных пуллах"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — Задача в спсике myProblemsId отсутствует в моих оцененных задачах
```json
{
  "title": "Задача не найдена в вашем архиве",
  "status": 404,
  "errors": {
    "$": [
      "Задача не найдена в вашем архиве"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные поля.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
        "Имя обязательно",
        "Максимальная длина 100 символов"
    ],
    "description": [
        "Слишком длинное описание",
        "Максимальная длина 1000 символов"
    ],
    "tagsId": [
      "Слишком много тегов (максимум 10)",
      "Тег не найден"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Пулл изменен"
}
```

## DELETE /api/v1/pools/active/{poolId} — удалить пулл (фактически → в архив) Фиксируется текущее состояние пулла

401 Unauthorized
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

403 Forbidden — нет прав на доступ к пуллам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к пуллам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к пуллам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — записи нет или она чужая.
```json
{
  "title": "Пулл не найден в ваших активных пуллах",
  "status": 404,
  "errors": {
    "$": [
      "Пулл не найден в ваших активных пуллах"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{ "message": "Пулл перемещён в архив" }
```

## POST   /api/v1/pools/archive/{poolId} — вернуть из архива. Восстанавливается пулл с учётом актуальных оценённых задач

401 Unauthorized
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

403 Forbidden — нет прав на доступ к пуллам (статус student).
```json
{
  "title": "Недостаточно прав для доступа к пуллам",
  "status": 403,
  "errors": {
    "$": [
      "Недостаточно прав для доступа к пуллам"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — пулла нет или он чужой.
```json
{
  "title": "Пулл не найден в вашем архиве",
  "status": 404,
  "errors": {
    "$": [
      "Пулл не найден в вашем архиве"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{ "message": "Пулл восстановлен из архива" }
```

# Контесты

> Здесь упрощенная реализация: нельзя добавлять задачи (можно тоьлко добавить пулл), нельзя указывать учеников к задаче.

## GET    /api/v1/groups/{groupId}/contests — список контестов группы

401 Unauthorized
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

403 Forbidden — текущий пользователь не состоит в группе.
```json
{
  "title": "Нет доступа к этой группе",
  "status": 403,
  "errors": {
    "$": [
      "Нет доступа к этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет (в т.ч. если groupId не число).
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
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
            "problemsCount": 12,
            "startsAt": "2026-11-07T14:30:00Z",
            "endsAt": "2026-11-09T14:30:00Z"
        },
        {
            "id": 43,
            "name": "Пара 2",
            "description": "Для пары 2",
            "problemsCount": 12,
            "startsAt": "2026-11-07T14:30:00Z",
            "endsAt": "2026-11-09T14:30:00Z"
        }
    ]
}
```

## POST   /api/v1/groups/{groupId}/contests — создать контест. 	Создаётся независимая копия задач с баллами

401 Unauthorized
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

403 Forbidden — текущий пользователь не состоит в группе.
```json
{
  "title": "Нет доступа к этой группе",
  "status": 403,
  "errors": {
    "$": [
      "Нет доступа к этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

403 Forbidden — состоит в группе, но нет прав на создание (только manager).
```json
{
  "title": "Только менеджер может создать контест",
  "status": 403,
  "errors": {
    "$": [
      "Только менеджер может создать контест"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет(в т.ч. если groupId не число).
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — пулла нет или чужой (в т.ч. если poolId не число).
```json
{
  "title": "Пулл не найден в активных пуллах",
  "status": 404,
  "errors": {
    "$": [
      "Пулл не найден в активных пуллах"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные поля.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
      "Имя обязательно",
      "Максимальная длина 100 символов"
    ],
    "description": [
      "Максимальная длина 1000 символов"
    ],
    "startsAt": [
      "Обязательное поле в формате 2025-12-10T14:30:45"
    ],
    "endsAt": [
      "Обязательное поле в формате 2025-12-10T14:30:45",
      "Дата окончания должна быть позже даты начала"
    ],
    "pool": [
      "Обязательное поле"
    ],
    "pool.problems": [
      "Список задач должен полностью соответствовать выбранному пуллу",
      "Задачи не могут повторяться"
    ],
    "pool.problems.points": [
      "Обязательное поле",
      "Формат ввода: целове число от 1 до 100"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

201 Created
```json
{
    "message": "контест создан"
}
```

## GET    /api/v1/groups/{groupId}/contests/{contestId} — детали контеста

401 Unauthorized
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

403 Forbidden — текущий пользователь не состоит в группе.
```json
{
  "title": "Нет доступа к этой группе",
  "status": 403,
  "errors": {
    "$": [
      "Нет доступа к этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет(в т.ч. если groupId не число).
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — контеста нет (в т.ч. если contestId не число).
```json
{
  "title": "Контест не найден",
  "status": 404,
  "errors": {
    "$": [
      "Контест не найден"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
  "id": 42,
  "name": "Пара 1",
  "description": "Для пары 1",
  "startsAt": "2026-11-07T14:30:00Z",
  "endsAt": "2026-11-09T14:30:00Z",
  "problemsCount": 1,
  "problems": 
  [
      {
          "problem": {
              "id": 1,
              "name": "Задача о рюкзаке",
              "link": "https://timus.ru/abc_problem",
              "site": "timus",
              "statement": "какое-то условие с сайта"
          },
          "rate": 344,
          "tags": ["обратный корень", "дейкстра"],
          "points": 10
      }
  ]
}
```

## PUT    /api/v1/groups/{groupId}/contests/{contestId} — редактировать контест (имя, даты, описание)

401 Unauthorized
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

403 Forbidden — текущий пользователь не состоит в группе.
```json
{
  "title": "Нет доступа к этой группе",
  "status": 403,
  "errors": {
    "$": [
      "Нет доступа к этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

403 Forbidden — нет прав на редактирование (только manager).
```json
{
  "title": "Только менеджер может редактировать контест",
  "status": 403,
  "errors": {
    "$": [
      "Только менеджер может редактировать контест"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет(в т.ч. если groupId не число).
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — контеста нет (в т.ч. если contestId не число).
```json
{
  "title": "Контест не найден",
  "status": 404,
  "errors": {
    "$": [
      "Контест не найден"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

400 Bad Request — невалидные поля.
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
      "Имя обязательно",
      "Максимальная длина 100 символов"
    ],
    "description": [
      "Описание слишком длинное",
      "Максимальная длина 1000 символов"
    ],
    "startsAt": [
      "Обязательное поле в формате 2025-12-10T14:30:45"
    ],
    "endsAt": [
      "Обязательное поле в формате 2025-12-10T14:30:45",
      "Дата окончания должна быть позже даты начала"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
    "message": "Контест обновлен"
}
```

## DELETE /api/v1/groups/{groupId}/contests/{contestId} — удалить контест

401 Unauthorized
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

403 Forbidden — текущий пользователь не состоит в группе.
```json
{
  "title": "Нет доступа к этой группе",
  "status": 403,
  "errors": {
    "$": [
      "Нет доступа к этой группе"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

403 Forbidden — нет прав на удаление (только manager)
```json
{
  "title": "Только менеджер может удалить контест",
  "status": 403,
  "errors": {
    "$": [
      "Только менеджер может удалить контест"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — группы нет(в т.ч. если groupId не число).
```json
{
  "title": "Группа не найдена",
  "status": 404,
  "errors": {
    "$": [
      "Группа не найдена"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

404 Not Found — контеста нет (в т.ч. если contestId не число).
```json
{
  "title": "Контест не найден",
  "status": 404,
  "errors": {
    "$": [
      "Контест не найден"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{ "message": "Контест удален" }
```



# Тэги

## GET    /api/v1/tags — список системных тэгов

401 Unauthorized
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
    "tags": [
        { "id": 1, "name": "bfs" },
        { "id": 2, "name": "dfs" },
        { "id": 3, "name": "Дейкстра" },
        { "id": 4, "name": "dp" }
    ]
}
```

## GET    /api/v1/tags/{id} - тэг по id

401 Unauthorized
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

404 Not Fount
```json
{
  "title": "Тэг не найден",
  "status": 404,
  "errors": {
    "$": [
      "Тэг не найден"
    ]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

200 OK
```json
{
  "id": 1, 
  "name": "bfs" 
}
```