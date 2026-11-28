# Доведи spo-teremok до готового веб-приложения

Работай в этом репозитории. Сейчас здесь **эталонный каркас**, а не готовое приложение: TODO, HTTP 501 и страницы-заглушки надо реализовать. Структура, зависимости и примеры уже выбраны — не начинай с исследования или нового каркаса. Обычные детали решай сам; закончи продукт, а не план/документацию.

## Приоритет и примеры

1. Этот промпт — главный источник требований; затем локальные примеры и конфиги. Не переусложняй: нет задачи строить расширяемый фреймворк.
2. Старый Теремок: https://github.com/Gray-Advantage/Programming-of-corporate-systems-MIREA — сверить необходимые web-сценарии, API и текущий дизайн. JavaFX игнорировать; этот промпт отменяет перечисленные ниже старые фичи. Не переносить всю legacy-структуру и не менять исходный репозиторий.
3. Vokimi: https://github.com/SaYMooN0/vokimi_further_rewrite — подсмотреть стиль/приёмы только при конкретной неясности. Не копировать его DDD/EF/команды и продуктовые экраны.
4. Дизайн-skill: https://github.com/anthropics/skills/tree/main/skills/frontend-design — только дополнительный ориентир качества, не повод ребрендинга или смены библиотек.

Смотри готовые образцы вместо повторного проектирования:
- Backend: backend/services/Auth — Email, RegisterEndpoint, GetMeEndpoint, internal UsersRepository и транзакция user + outbox.
- Ошибки/валидация: backend/shared/SharedCore/errs и SharedApi/validation; сообщения определяются на frontend, не сервером.
- Frontend: frontend/src/routes/(app)/studio/[workId]/[roleId] — экземпляр page-state, _c_page, inline input. Кнопки с временными текстовыми символами заменить Hugeicons.
- Стек/форматирование: global.json, .node-version, Directory.Packages.props, frontend/package.json, .editorconfig, .prettierrc, ESLint/Stylelint. Версии не переисследовать. Это .NET 11/C#15, Svelte5, SvelteKit3, TypeScript6.
- SQL и инфраструктура: Database/migrations, SharedDatabase/migrations, deploy/topology.json; пример JSON — examples/work.json. Миграции/транспорт/хосты ещё нужно довести до работы.

## Архитектура

- Сохрани Auth, Catalog, TextWorkContent, DraftRecordings, Recordings, Renderer. Пять отдельных PostgreSQL БД, Kafka, закрытый S3/MinIO, FFmpeg, Traefik, SvelteKit Node/BFF. Чужую БД сервис не читает; текущие данные/аккаунты не мигрируем.
- Application -> Database/Messaging/Storage/Rendering -> Core -> SharedCore; общие технические проекты только для реального повторения. Репозитории и адаптеры internal, наружу DI-регистрация. Один endpoint — один файл; бизнес-последовательность прямо в endpoint/event handler, весь Dapper и транзакции в конкретных репозиториях.
- Без EF, DDD-агрегатов, MediatR/CQRS, универсального репозитория, сущностных базовых классов и слоёв-переадресаторов. VO — тип только допустимых значений: закрытое создание, неизменяемость, Create -> ErrOr, запрет null/пустого GUID, как Email/UserId. DTO/DB/Kafka primitives преобразовывать явно.
- Request filter создаёт проверенный input один раз, собирает все ошибки. Malformed JSON/validation -> 400, Content-Type -> 415; 401/403/404/409/413/429/500 по смыслу. Wire: errs[{code,field?,args?}], requestId. Frontend переводит коды на русский; unknown-code fallback. Не утекать SQL/exception/secrets. Не копировать дефекты валидации из Vokimi.
- **Все отправки в Kafka только через transactional outbox**, включая retries, ошибки и результаты рендера. Изменение + outbox атомарны; broker ack перед отметкой published. At-least-once, consumer inbox + изменение в одной транзакции, затем offset ack. Повтор не создаёт дублей. Никакого прямого producer из endpoint/CLI/worker.
- Wire event: eventId,type,version,aggregateId,occurredAt,correlationId,payload; Kafka содержит ссылки/метаданные, не аудиобайты. S3+SQL не транзакционны: готовый объект -> SQL-ссылка, бесхозные объекты убирать отложенно, снимки не удалять вместе с исходником.

## Пользователи и произведения

- Роли только User/Admin; вход email+пароль, публичный displayName, email не раскрывать. Регистрация, подтверждение email/повтор письма, восстановление/смена пароля, logout. Пароль 12–128, стандартный PasswordHasher; одноразовые hashed токены подтверждения 24ч/reset30мин. SMTP из env, dev Mailpit. Ответ восстановления не раскрывает наличие аккаунта, чувствительные endpoints rate-limit.
- SvelteKit BFF: HttpOnly/Secure/SameSite cookies, access JWT15мин + rotating refresh30дней, SSR и безопасный refresh без гонок, Origin/CSRF. В JS/localStorage токенов нет; внутренние C# API проверяют JWT, права и владельца. CLI может получать Bearer напрямую. Аудио proxy потоковый с Range, без многократного буферирования 100МБ.
- Bootstrap admin из env только при отсутствии аккаунта, email доверенно подтверждён, обязательная смена временного пароля; restart не сбрасывает пароль. До смены только me/change-password/logout. Admin не получает чужие приватные дубли.
- Work -> segments -> fragments с voice roles. Catalog владеет draft_document, метаданными и публикацией. Draft редактируется/удаляется админом. Published **полностью неизменяем и неудаляем**, включая текст/метаданные/роли; импорт тоже не обходит запрет.
- Publish: Catalog фиксирует Published + WorkPublished со снимком, Content через inbox сохраняет содержание + WorkContentReady, Catalog ставит content_ready. Публичный каталог только Published+ready. Пока событие доставляется, admin видит подготовку, а не возможность повторно изменить Published.
- TextWorkDeployer — C# CLI, **только JSON**, admin HTTP import -> outbox. Формат examples/work.json; порядок массивами; roleKey существует; keys уникальны в категории; пустые/неиспользуемые роли, сегменты и реплики запрещены. importKey: идентичный повтор no-op, изменения только Draft, Published409. IDs сохранять по keys. Полная проверка до атомарного применения, --validate-only без записи, публикация отдельно. Пароль не в аргументах/логах.
- Полностью убрать архив, коллекции, CSV/Excel/БД-экспорт и CSV-импорт, exporter-сервисы, user-management и аудит. Скачивание аудио оставить. Никаких Node.mjs для заполнения.

## Дубли и публикация роли

- Микрофон + upload; до100МБ и240сек на дубль. Вход WAV/MP3/OGG/WebM, содержимое/длительность измеряет ffprobe **до** обрезки/перекодирования. При сохранении пользователь выбирает MP3/WAV/OGG, MP3 по умолчанию; реальное FFmpeg-кодирование, не переименование расширения. MP3 mono128kbps, WAV PCM s16le mono48kHz, OGG Opus mono96kbps. MediaRecorder выбирает поддерживаемый браузером контейнер.
- Для N слов допустимо max(0.5,N/5) .. min(240,max(8,N*1.5+5)) секунд; Unicode-слова с внутренним дефисом/апострофом. Примеры:100слов20–155сек,3слова0.6–9.5сек. UI показывает диапазон/автостоп; backend авторитетен, допуск<=0.25сек. min>max — админ делит fragment перед публикацией. Это эвристика, ASR не нужен; не дополнять тишиной ради обхода.
- Исходное имя файла не показывать: сохраняемые name(1–80), createdAt,durationMs,format. Переименование label->input в той же строке с прежними размерами; Enter/галочка save, Escape/крестик cancel. Ошибка не сдвигает строку. Сортировка дата/длина/имя; направление icon-button с отражением, не select. Выбор хранится по ID и не теряется при сортировке.
- Готовность роли — оформленная зелёная шкала + количество/процент и aria, не дефолтный progress. Публикация: ровно один свой take на каждую реплику роли, snapshot независим от дальнейшего изменения/удаления take.
- Drafts копирует выбранное аудио в snapshot keys -> operation+items+RolePublicationRequested outbox. Recordings сохраняет published role/items+RolePublished outbox. Drafts отмечает успех; чекбокс «Удалить выбранные дубли после публикации» по умолчанию off. При on удаляются только выбранные исходники **после успеха**; сбой не теряет дубли. Остальные дубли сохраняются.

## Сборки и публичный доступ

- Гостю доступны опубликованный каталог, содержание и все успешные сборки. Запись, публикация роли и своя сборка требуют подтверждённого аккаунта. Приватный take доступен только владельцу. Публичное аудио фактически можно скачать, DRM не обещать.
- Сборка — одна опубликованная озвучка на каждую роль, включая озвучки других пользователей; сохранить publication IDs, проверить комплектность, соблюдать порядок fragments/segments. Один файл или по сегментам, выбор MP3/WAV/OGG. Четыре минуты ограничивают дубль, не произведение. Готовая сборка автоматически публична: автор-displayName, дата, формат, плеер/скачивание.
- Recordings сохраняет job+RenderRequested outbox. Renderer получает Kafka-уведомление, через внутренний HTTP берёт lease; делает FFmpeg/S3, передаёт complete/fail в Recordings. Там статус+outputs+RenderCompleted/Failed outbox атомарны. У Renderer нет своей БД/прямой Kafka-отправки результата.
- Не более4 Running на весь стенд; один Renderer host,4 worker loops. Queue/leases долговечны в Recordings; короткая атомарная claim-транзакция, heartbeat, возврат просроченных lease, fallback polling. Lease token защищает от устаревшего worker, стабильные IDs/keys дают идемпотентность. Временные ошибки максимум3попытки с задержкой; постоянные — стабильный failure-code. Не вводить distributed scheduler.
- Idempotency-Key для публикации/рендера, UNIQUE(owner,key)+request_hash; тот же ключ/другой payload409. Долгий POST202 с id/statusUrl. Списки20/макс100, whitelist сортировок+ID tie-breaker. FFmpeg без shell, ArgumentList, таймаут, очистка temporary files.
- Admin statistics оставить: пользователи, Published works, takes, published roles, renders, Queued/Running/Failed. Только агрегаты через внутренние API; недоступный сервис — неполные данные, не ложный0. Внутренние endpoints только docker-сеть+service credential, не наружу.

## Frontend и готовность

- Сохрани текущий светлый зелёный дизайн Теремка и Golos Text; стартовые токены в app.css. Hugeicons без декоративных анимаций, scale/вылетов/подпрыгиваний. Допустимы spinner, функциональное отражение сортировки, плавное заполнение progress. Никаких hero/ребрендинга/случайных градиентов.
- Svelte5 runes, strict TS, SSR; +page.server.ts данные, +page.svelte композиция, _c_page локальные компоненты, _c_shared/_c_pages_shared/_c_layout общие, _ts_* только TS. Компоненты PascalCase, модули kebab-case. Отдельный *-page-state.svelte.ts при сложных режимах/валидации/переходах, не по числу строк; new на экземпляр страницы, без SSR singleton. При смене roleId state обновляется; media/timers/objectURLs очищаются.
- Переиспользовать выбранные runed, svelte-sonner, svelte-relative-time и Hugeicons; никаких новых UI-фреймворков. Русский UI/словарь кодов, keyboard/focus/aria, loading/empty/error состояния, адаптивность; field-errors возле поля. API/result пример уже в lib/ts.
- Реализуй один VPS/Compose/домен/HTTPS по deploy/topology.json, реальные SQL migrations DbUp до readiness под advisory lock, volumes, healthchecks, .env.example и config validation, correlation logs. OpenAPI в dev, все сценарии через стабильный HTTP пригодны для будущего нагрузочного клиента.
- Не плодить MD/ADR, unit/integration/e2e/load-наборы и отчёты. Сейчас нужны приложение, build/typecheck/linters и ручная проверка реальных интеграций/прав/записи/форматов/перезапусков/очереди>4. Только короткий README с запуском, JSON-импортом, обновлением/backup. Не называй непроверенное проверенным.

Начни с реальных адаптеров/auth/импорта, затем каталог -> дубли/публикация -> рендер -> веб -> деплой. Сверь со старым web, что нужные сценарии не потеряны, с учётом отменённых фич. Убери все scaffold TODO/501 из реализованных потоков. Не останавливайся после примеров: итог — работающее приложение в этом репозитории.
