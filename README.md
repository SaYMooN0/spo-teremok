# Теремок

Веб-приложение для совместной озвучки произведений. Администратор публикует текст с ролями, пользователи записывают дубли и публикуют озвучки ролей. Готовые сборки доступны в каталоге без входа.

## Локальный запуск

Скопируйте `.env.example` в `.env`. Задайте отдельные пароли PostgreSQL, JWT-ключ, ключ для Auth-прокси и внутренний ключ сервисов через `openssl rand -hex 32`. Заполните также пароли MinIO и данные первого администратора. После первого входа смените временный пароль. Запуск использует Docker Compose v2.

```sh
docker compose -f compose.yaml -f compose.dev.yaml --profile dev up -d --build
```

Веб открыт на `http://localhost:3000`, письма доступны на `http://localhost:8025`. Миграции пяти баз выполняются автоматически до готовности API. Для сборки из исходников используйте .NET и Node из `global.json` и `.node-version`.

## Импорт произведений

```sh
docker compose run --rm --no-deps importer --file /data/work.json --validate-only
docker compose run --rm --no-deps importer --file /data/work.json --email admin@example.test
```

Импортёр запросит пароль в терминале. Он читает `examples/` или каталог из `IMPORT_DIR`. Повтор идентичного JSON возвращает тот же черновик. После импорта откройте произведение в админке и опубликуйте его.

## VPS, обновление и резервные копии

Направьте DNS домена на VPS. Заполните в `.env` `TEREMOK_DOMAIN`, `PUBLIC_ORIGIN=https://ваш-домен`, `ACME_EMAIL` и параметры SMTP. Установите `ASPNETCORE_ENVIRONMENT=Production`. Для SMTP с STARTTLS задайте `Smtp__EnableSsl=true` и соответствующий порт. Публично доступны только порты Traefik 80/443.

```sh
docker compose --profile edge up -d --build
docker compose --profile edge ps
```

Для согласованной резервной копии остановите стек и скопируйте тома PostgreSQL, Kafka, MinIO и Traefik. Храните копию `.env` отдельно с ограниченным доступом. При восстановлении заполните тома из одной копии до запуска. Для обновления после резервного копирования обновите рабочую ветку и повторите `up -d --build`.
