# PostgreSQL init

Положите дамп БД в эту папку: `deploy/postgres/init/`.

Поддерживаются форматы:

- `001_dump.sql`
- `001_dump.sql.gz`
- `001_dump.dump`
- `001_dump.backup`

Как это работает:

- При первом запуске на пустом `postgres_data` volume файлы `.sql` и `.sql.gz` будут восстановлены стандартным механизмом PostgreSQL из `/docker-entrypoint-initdb.d/`.
- Файлы `.dump` и `.backup` будут восстановлены скриптом `999_restore_custom_dump.sh` через `pg_restore --clean --if-exists --no-owner --no-privileges`.
- Повторно эти скрипты не запускаются, пока volume `postgres_data` уже содержит инициализированную БД.

Если нужно восстановить дамп заново:

```powershell
docker compose down -v
docker compose up -d --build
```
