# BUJDB — учёт заказов, оборудования и проверок

WPF-приложение (.NET 8) для работы с PostgreSQL: клиенты, контрагенты, заказы, комплекты (`Set`), блоки (`Block`), элементы (`Element`), производители, проверки (`Check`), статусы и пользователи с мягким удалением.

**Стек:** C# / .NET 8 WPF · `Npgsql 9.0.3` · `ClosedXML 0.105.0` · `CommunityToolkit.Mvvm` · PostgreSQL

## Возможности

- Страницы входа, главная, клиенты, заказы, пользователи, проверки + 5 форм `AddEdit*`.
- **Импорт заказа из Excel** (`Utils/OrderExcelParser.cs`): клиент из `C1–C3`, реквизиты заказа из `C4–C6`, поиск заголовка «Комплект», разбор иерархии `Set → Block → Element` и автосоздание производителя.
- **Журнал аудита** (`Utils/AuditLogger.cs`): пользователь, страница, поле, старое/новое значение в `D:\DBLOG\audit.log`, потокобезопасная запись и защита файла атрибутом read-only.
- Мягкое удаление и восстановление пользователей (`CheckDel`), проверка соединения, GenerateId через `MAX(id)+1`.
- Схема БД в `BUJ.sql` (дамп pgAdmin 17.4; текстовые колонки в формате `bytea` с конвертацией в моделях).

## Конфигурация (важно)

**Никаких паролей в исходниках.** Строка подключения читается из переменной окружения `DB_CONNECTION_STRING` или из локального `appsettings.json` (не коммитится):

```powershell
copy appsettings.example.json appsettings.json
# отредактируйте Host/Port/Database/Username/Password
dotnet build BUJDB.sln
```

```powershell
$env:DB_CONNECTION_STRING = "Host=localhost;Port=5432;Database=BUJ;Username=...;Password=..."
```

`appsettings.json`, `bin/`, `obj/`, `.vs/`, `*.log` и `*.nupkg` исключены через `.gitignore`.
