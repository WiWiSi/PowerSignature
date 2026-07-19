# Local deployment

## Что поднимается

Команда `docker compose up -d --build` поднимает:

- `nginx`
- `frontend`
- `backend`
- `analysis-worker`
- `postgres`
- `rabbitmq`
- `valkey`
- `seaweedfs`
- `rabbitmq-setup`
- `seaweedfs-init`

## Порты

Снаружи доступны:

- `80` -> nginx HTTP
- `443` -> nginx HTTPS
- `5433` -> PostgreSQL
- `5672` -> RabbitMQ AMQP
- `15672` -> RabbitMQ Management UI
- `1883` -> RabbitMQ MQTT
- `6379` -> Valkey
- `8333` -> SeaweedFS S3 API

Важно: только PostgreSQL опубликован на нестандартном внешнем порту `5433`, потому что локальный PostgreSQL уже занимает `5432`. Внутри Docker-сети сервис всё равно доступен как `postgres:5432`.

## PostgreSQL dump

Положите дамп в `deploy/postgres/init/`.

Поддерживаются:

- `.sql`
- `.sql.gz`
- `.dump`
- `.backup`

Восстановление выполняется только при первом запуске на пустом `postgres_data` volume.

Чтобы восстановить заново:

```powershell
docker compose down -v
docker compose up -d --build
```

## RabbitMQ

Создаются пользователи:

- `device_004700383434510B32393532`
- `backend`
- `python_worker`

Проверка:

```powershell
docker compose ps
```

Или откройте `http://localhost:15672` и войдите пользователем `backend`.

Там должны быть:

- очереди `backend_queue`, `analysis.request`, `analysis.response`, `patterns.update`
- exchange `stm_exchange`
- binding `stm.*.data` в `backend_queue`

## SeaweedFS

Используется S3 endpoint `http://localhost:8333`.

Создаются bucket:

- `patterns`
- `works`

Почему два bucket:

backend читает паттерны из bucket `patterns`, а финальные результаты сейчас сохраняет в bucket `works` через код `ActualSignatureStorage`

Проверка:

```powershell
docker compose logs seaweedfs-init
```

## Быстрый запуск

```powershell
docker compose up -d --build
docker compose ps
```

## Ручная проверка

RabbitMQ:

```powershell
docker compose logs rabbitmq-setup
```

SeaweedFS:

```powershell
docker compose logs seaweedfs-init
```

PostgreSQL:

```powershell
docker compose exec postgres pg_isready -U postgres -d diplom
```
