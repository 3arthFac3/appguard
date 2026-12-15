# AppGuard – протокол за онлайн управление (v1)

Клиентът (услугата AppGuard на всеки компютър) вече поддържа този протокол. Остава да се направи
сървърът (уеб конзолата). Всички заявки са JSON (UTF-8) по **HTTPS**.

Клиентът се свързва на всеки `SyncIntervalSeconds` секунди (по подразбиране 300), само ако в
панела е отметнато **„Онлайн управление → Включено“**.

## 1. Регистрация на компютър

`POST /api/v1/enroll`

```json
{
  "DeviceId": "2c7b2921-a7bc-4796-bc9a-a2ec37acfe73",
  "EnrollmentKey": "ключ-от-конзолата",
  "Computer": "KAB2-PC07",
  "Group": "СУ Христо Ботев / Кабинет 2",
  "OsVersion": "Microsoft Windows NT 10.0.26200.0",
  "AgentVersion": "0.1.0"
}
```

Отговор `200`/`201`: `{ "DeviceToken": "дълъг-случаен-токен" }`

Токенът се пази в `C:\ProgramData\AppGuard\device.json` и се изпраща като
`Authorization: Bearer <DeviceToken>` при всички следващи заявки. При отговор `401` клиентът
изтрива токена и се регистрира наново.

## 2. Сигнал „жив съм“

`POST /api/v1/devices/{DeviceId}/heartbeat`

```json
{
  "DeviceId": "...", "Computer": "KAB2-PC07", "Group": "...",
  "OsVersion": "...", "AgentVersion": "0.1.0",
  "PolicyRevision": 12, "ServerRevision": 5, "Enforce": true,
  "Time": "2026-12-14T20:00:00.0000000Z"
}
```

## 3. Изтегляне на политика

`GET /api/v1/devices/{DeviceId}/policy?since={ServerRevision}`

- `204` или `304`: няма промени.
- Клиентът прилага политиката, ако `Revision` е различна от последната получена, защото компютърът може да бъде преместен в друга група.
- `200`: нова политика:

```json
{
  "Revision": 6,
  "Policy": {
    "Enforce": true,
    "Language": "bg",
    "DefaultProfileId": "students",
    "AdministratorsProfileId": "admins",
    "Profiles": [ { "Id": "base", "Name": "Base", "Mode": "Restricted", "BlockSystemTools": false,
                    "SystemTools": [], "Rules": [ { "Id": "...", "Name": "...", "Type": "Folder",
                    "Value": "%ProgramFiles%\\AppGuard\\", "Enabled": true } ] } ],
    "Assignments": [ { "Sid": "S-1-5-21-...", "Account": "PC\\ivan", "IsGroup": false, "ProfileId": "staff" } ],
    "Support": { "Company": "...", "Phone": "...", "Email": "...", "Website": "...", "MessageBg": "", "MessageEn": "" }
  }
}
```

Форматът на `Policy` е същият като `C:\ProgramData\AppGuard\policy.json`. Паролата на панела и
настройките за връзка със сървъра остават локални и не се презаписват от сървъра.

Видове правила (`Type`): `Path` (точен файл), `Folder` (начало на пътя), `Hash` (SHA-256),
`Publisher` (част от Subject на валиден цифров подпис, напр. `O=Mozilla Corporation`).
Пътищата може да съдържат `%ProgramFiles%`, `%ProgramFiles(x86)%`, `%ProgramData%`, `%WINDIR%`.

## 4. Изпращане на събития

`POST /api/v1/devices/{DeviceId}/events`. Тялото е масив от събития:

```json
[ { "Time": "...", "Action": "Blocked", "Computer": "KAB2-PC07", "DeviceId": "...",
    "User": "KAB2-PC07\\uchenik", "UserSid": "S-1-5-21-...", "SessionId": 1, "ProcessId": 4242,
    "ProcessName": "game.exe", "Path": "C:\\Users\\uchenik\\Downloads\\game.exe",
    "ProfileId": "students", "ProfileName": "Ученици / Students", "Reason": "not-allowed" } ]
```

Отговор `2xx` = събитията са приети и клиентът ги изтрива от опашката (`outbox.jsonl`).
При грешка клиентът ще опита отново при следващата синхронизация.

## 5. Мигновени команди (long polling)

`GET /api/v1/devices/{DeviceId}/commands?wait=50`

Клиентът държи тази заявка отворена постоянно. Сървърът отговаря веднага, ако има команди,
или след `wait` секунди с празен списък. После клиентът веднага пита отново.

```json
{ "Commands": [ { "Id": 7, "Kind": "sync", "Payload": "" },
                { "Id": 8, "Kind": "message", "Payload": "\"Компютрите ще се рестартират в 14:00\"" } ] }
```

- `sync`: веднага изтегля политиката и изпраща събитията.
- `message`: показва съобщение на всички влезли потребители. `Payload` е JSON низ.

## 6. Снимка на локалните настройки

`POST /api/v1/devices/{DeviceId}/snapshot`, тяло `{ "Revision": 12, "Policy": { ... } }`

Изпраща се при всяка локална промяна, без паролата и без настройките за връзка. От нея конзолата
може да създаде групова политика („Вземи от компютър“).

## Присвояване на профил по име

В груповите политики `Assignments[].Sid` е празно, а `Account` е име на локален акаунт (`Uchitel`).
Такова присвояване важи на всеки компютър, където има потребител с това име.

## Сървърът

Реализацията е в папка `server/` (Python FastAPI + SQLite). Инструкциите са в `server/README.md`.

## Препоръки за сървъра

- Многоклиентска структура: Фирма → Клиент (училище/офис) → Група (кабинет) → Компютър.
- Ключ за регистрация за всеки клиент; компютрите влизат автоматично в неговата група.
- Шаблони на политики по група: всички компютри в „Кабинет 2“ получават еднакви профили.
- Табло: кои компютри са онлайн, последни блокирания, заявки „разреши тази програма“.
