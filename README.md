# spo-teremok

Эталонный каркас для агента, не готовое приложение. Задача реализации — [PROMPT.md](PROMPT.md).

- C# проекты, зависимости и SQL-заготовки: backend/Teremok.slnx.
- Примеры: Auth.Core/users/Email.cs, Auth.Application/endpoints/auth/RegisterEndpoint.cs, GetMeEndpoint.cs, Auth.Database/users/UsersRepository.cs.
- Общие Err/валидация: backend/shared/SharedCore, SharedApi.
- Пример Svelte page-state: frontend/src/routes/(app)/studio/[workId]/[roleId].
- Версии и форматирование: global.json, .node-version, .editorconfig, Directory.Packages.props, frontend/package.json, frontend/.prettierrc.

TODO и HTTP 501 отмечают места будущей реализации. Auth-примеры также не заменяют завершённую регистрацию/подтверждение/сессии. Инфраструктура пока задана в deploy/topology.json, не запущена. После реализации: один Compose, один домен, HTTPS; минимальные команды добавить сюда.
