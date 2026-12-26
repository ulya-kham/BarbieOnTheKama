# PostgreSQL и миграции

[Запуск и создание новой базы](../Documentation/Launch.md) · [ER-диаграмма и ограничения](../Documentation/Database.md)

Первая миграция GameTables выполняет встроенные 01_schema.sql и 02_seed.sql в новой базе. Вторая, Accounts, добавляет Identity и связывает players.user_id с AspNetUsers.Id. Не выполняйте SQL и миграции повторно друг поверх друга. Не меняйте уже применённую миграцию для дальнейшей разработки.

В локальной установке Windows проектный сервер хранится в .local/data и слушает 127.0.0.1:55438. Для администрирования служит роль kama, для игры — kama_web. Каталог .local содержит приватные данные и не входит в Git. Из корня проекта в PowerShell можно использовать команды:

    ./Database/local.ps1 start
    ./Database/local.ps1 check
    ./Database/local.ps1 connect
    ./Database/local.ps1 stop

Команда start нужна только для остановленного экземпляра. В psql команда \dt выводит таблицы, \q завершает сеанс. Скрипт 03_check.sql проверяет исходный баланс и откатывает тестовую транзакцию. После изменения справочников ожидаемые количества могут отличаться.

## Отдельная роль приложения

Для чистой установки после миграций откройте psql в созданной игровой базе от имени администратора. Для новой роли с именем kama_web выполните команды ниже. Если роль уже есть, сначала убедитесь, что она принадлежит проекту. Не меняйте пароль существующей роли другого проекта.

```sql
CREATE ROLE kama_web LOGIN;
\password kama_web
GRANT CONNECT ON DATABASE barbie_on_the_kama TO kama_web;
GRANT USAGE ON SCHEMA public TO kama_web;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO kama_web;
REVOKE ALL ON "__EFMigrationsHistory" FROM kama_web;
GRANT USAGE ON ALL SEQUENCES IN SCHEMA public TO kama_web;
```

Команда \password выполняется в psql и запрашивает пароль интерактивно. Пример рассчитан на отдельную базу только с игровыми таблицами и Identity. Для последующих миграций используйте владельца схемы.
