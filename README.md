# Теремок

Веб-приложение для совместной озвучки произведений. Администратор публикует текст с ролями, пользователи записывают дубли и публикуют озвучки ролей. Готовые сборки доступны в каталоге без входа.

## Локальный запуск

Скопируйте `.env.example` в `.env`. Задайте отдельные пароли PostgreSQL, JWT-ключ, ключ для Auth-прокси и внутренний ключ сервисов через `openssl rand -hex 32`. Заполните также пароли MinIO и данные первого администратора. После первого входа смените временный пароль. Запуск использует Docker Compose v2.

```sh
docker compose -f compose.yaml -f compose.dev.yaml --profile dev up -d --build
```

### Логи разработки

Заполните `GRAFANA_ADMIN_PASSWORD` в `.env`. Сначала запустите приёмник логов, затем приложение с тем же файлом Compose и именем проекта. Это позволяет собрать вывод инициализации и одноразовых задач с момента их запуска.

```sh
docker compose -f compose.yaml -f compose.observability.yaml --profile observability up -d --wait alloy loki grafana
docker compose -f compose.yaml -f compose.dev.yaml -f compose.observability.yaml --profile dev --profile observability up -d --build
```

Откройте [Теремок · Логи](http://127.0.0.1:3300/d/teremok-logs) под пользователем `GRAFANA_ADMIN_USER` (`admin` по умолчанию). В списке работают фильтры по сервису, категории, уровню и периоду. Поиск выполняется в Loki. Для поиска событий одного запроса вставьте `X-Request-ID`, для рендера — `RenderId`. Нажмите на запись, чтобы раскрыть её поля, и прокрутите список вниз, чтобы загрузить более ранние события.

`LOG_RETENTION` задаёт срок хранения в Loki, по умолчанию `168h`. `APP_LOG_LEVEL` и `FRAMEWORK_LOG_LEVEL` управляют выводом API и Renderer. `GRAFANA_PORT` и `LOG_INGEST_PORT` настраивают локальные порты. Пароль из `.env` применяется при первом запуске с новым томом Grafana. Именованный том Loki сохраняет принятые записи при пересоздании контейнеров. `docker compose logs` остаётся доступен. Если Alloy отключён или UDP-пакет потерян, соответствующая запись не попадает в Loki.

Для импорта с логами добавьте тот же файл Compose к команде запуска импортера. Например:

```sh
docker compose -f compose.yaml -f compose.observability.yaml run --rm --no-deps importer --file /data/work.json --validate-only
```

Веб открыт на `http://localhost:3000`, письма доступны на `http://localhost:8025`. Миграции пяти баз выполняются автоматически до готовности API. Для сборки из исходников используйте .NET и Node из `global.json` и `.node-version`.

### Кеш реплик

При сохранении дубля сервис читает опубликованную реплику из Redis. При промахе или сбое он получает реплику из PostgreSQL. В `.env` задаются адрес `FRAGMENT_CACHE_ENDPOINT`, время хранения `FRAGMENT_CACHE_TTL_SECONDS` и таймаут `FRAGMENT_CACHE_TIMEOUT_MS`. По умолчанию реплика хранится один час. Пустой адрес отключает кеш.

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
