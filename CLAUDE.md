# Подготовка к собеседованию

Репозиторий для тренировки технических собеседований: по папке на технологию. Пользователь пишет по-русски; тексты задач, комментарии и README тоже на русском.

| Папка | Содержимое |
|---|---|
| `dotnet/` | C# / .NET, задачи для live coding (решение `dotnet/Interview.sln`) |
| `postgresql/` | песочница PostgreSQL: база `shop` и тренировки по темам |
| `golang/` | Go, задачи для live coding (модуль `golang/go.mod`) |
| `rust/` | Rust, задачи для live coding (крейт `rust/Cargo.toml`) |
| `python/` | Python, задачи для live coding (`unittest`, `python/tasks/`) |
| `dotnet-microservices/` | большой учебный проект на .NET (микросервисы, брокеры, БД), строится по этапам |
| `kubernetes/` | Kubernetes, учебник с упражнениями (`kubernetes/tutorial/`, проверка `run.sh`) |
| `system-design/` | задачи на проектирование: `tasks/NN-имя/` с `README.md` и `reference.md` |
| `theory/` | вопросы по теории .NET с ответами под `<details>` |
| `behavioral/` | поведенческое интервью (STAR, вопросы) |
| `tracker/` | трекер повторения на Python (`py -3.13 -m unittest discover -s tracker`) |

Новая технология: отдельная папка в корне со своим `README.md` и строка в корневом `Readme.md`.

## .NET (`dotnet/`)

- .NET 10, Nullable, ImplicitUsings, xunit 2.9.3. Команды запускай из `dotnet/`.
- Задача `TaskN_Name`: заготовка с условием в комментариях и `throw new NotImplementedException()`, решение с разбором в подпапке `Solution/`, тесты в `tests/Tasks.Tests/TaskN_<Класс>Tests.cs`.
- Задачи с собеседований лежат в `src/Tasks/InterviewTasks/` (та же структура, namespace `Tasks.InterviewTasks.TaskN_Name`). Для них в заготовке есть блок «Какие вопросы задать интервьюеру?».
- Заготовка и решение дублируют все типы. Тесты по умолчанию подключают заготовку; чтобы проверить эталон, замени `using` на `...Solution` (после проверки верни обратно).
- Каждая новая задача: заготовка, решение, тесты и строка в таблице `dotnet/README.md` (колонка сложности, сортировка по сложности внутри раздела).
- Запускай тесты фильтром `~TaskNNN_` с подчёркиванием: `~Task11` заденет и Task11_MinStack, у которой нет решения.
- Задачи code review лежат в `src/Tasks/CodeReview/`: заготовка содержит компилируемый код с дефектами, каждый тест ловит один дефект и на заготовке падает.
- Задачи по ASP.NET Core и EF Core: `src/WebTasks/` и `tests/WebTasks.Tests/` (TestServer, SQLite в памяти; EF Core 10.x).
- `src/Diagnostics/` — стенд с намеренными проблемами: не «чини» `Scenarios.cs`.
- Проверка обоих состояний разом: `bash verify.sh tests/Tasks.Tests 153 154` (временно переключает `using` на `.Solution` и возвращает файлы).
- Тесты не должны зависеть от реального времени: используй `ManualTimeProvider`, `ManualDelay`, `TestWait` из `tests/Tasks.Tests/Infrastructure`. Таймаут `[Fact(Timeout=...)]` только на async-тестах.
- Прежде чем сказать «готово», прогони тесты задачи и против решения (все проходят), и против заготовки (все падают).

## PostgreSQL (`postgresql/`)

- `database/init.sql` создаёт базу `shop` (в схеме только первичные ключи, данные воспроизводимы через `setseed`), `database/docker-compose.yml` поднимает `learn-postgres` (postgres:17-alpine).
- `exercises/NN-тема.md`: задачи от лёгких к сложным, решения под `<details>`, числа «Проверь себя» сняты на данных из `init.sql`. Если меняешь `init.sql`, числа нужно перепроверить.
- Задачи, меняющие данные, выполняются в `BEGIN ... ROLLBACK` или на временных таблицах.
- Числа «Проверь себя» снимай на чистой базе из `init.sql` (отдельная база, например `shop_ref`), а не на рабочей `shop`: в ней могут быть лишние индексы. Задачи, которым нужны настоящие таблицы, функции или два сеанса, называй с префиксом `tmp_` и заканчивай `DROP`. Каждую задачу запускай до записи ответа.
- Учебник `tutorial/NN-тема.md` (для .NET-разработчика, индекс `tutorial/README.md`) генерируется: правь шаблоны `tutorial/src/NN-тема.in`, а не готовые `.md`. `py -3.13 tutorial/build.py [фильтр]` (из `postgresql/`) выполняет каждый блок `@@sql` на `shop_ref` (контейнер `learn-postgres`) и подставляет настоящий результат; `@@sql err` разрешает ошибки, `@@sql nores` не показывает результат. Всё, что меняет данные или схему, оборачивай в `BEGIN ... ROLLBACK` или временные таблицы (материализованное представление нельзя строить над временными: используй `tmp_`-таблицу внутри транзакции). Не включай в результат нестабильное (время, `idx_scan`, `EXPLAIN ANALYZE`); планы снимай с `SET max_parallel_workers_per_gather = 0` и `EXPLAIN (COSTS OFF)`. Перед «готово»: сборка проходит без ошибок, `shop_ref` не содержит лишних объектов.

## Go (`golang/`)

- Go 1.25+, только стандартная библиотека (без внешних зависимостей). Команды запускай из `golang/`.
- Задача `tasks/NN_name/`: `types.go` (общие типы), `stub.go` (тег `//go:build !solution`, условие и `panic("not implemented")`), `solution.go` (тег `//go:build solution`, решение с разбором), `name_test.go`. Сигнатуры в заготовке и решении должны совпадать.
- Против эталона: `go test -tags solution ./tasks/NN_name`, против заготовки: `go test ./tasks/NN_name` (пакет падает на первой панике).
- Тесты со временем и утечками горутин пишутся на `testing/synctest` (`synctest.Test`, `synctest.Wait`); решения используют настоящие `time.*`, без своих часов. После `time.Sleep` в тесте вызывай `synctest.Wait()`, прежде чем проверять результат фоновой горутины.
- Каждая блокирующая операция в решении идёт через `select` с `ctx.Done()`; при готовности нескольких веток `select` Go выбирает случайную, поэтому нужные проверки (например, отмены) делай до него.
- Новая задача: заготовка, решение, тесты и строка в таблице `golang/README.md` (сортировка по сложности). Перед «готово»: `go vet ./...`, `gofmt -l .`, `go test -tags solution -count=5 ./...` проходит, а `go test ./...` падает во всех пакетах.

- Учебник `tutorial/NN_тема/` (для .NET-разработчика, индекс `tutorial/README.md`, окружение `tutorial/00_setup.md`): `LESSON.md`, `demo_test.go` (`Example_xxx` с `// Output:`, без пробела в конце строки вывода), `stub.go`, `solution.go`, `<pkg>_test.go`, при необходимости `types.go`. Проверка та же: `go test -tags solution ./tutorial/...` проходит, `go test ./tutorial/...` падает во всех пакетах.
- Имена пакетов выбирай до генерации файлов и не правь их `sed` по всему набору: он переименует и пути файлов (`strings_test.go`).
- Тест `synctest` с долгими горутинами заканчивай `time.Sleep(time.Minute)`, иначе паника «main bubble goroutine has exited but blocked goroutines remain».

## Rust (`rust/`)

- Edition 2024, только стандартная библиотека. Команды запускай из `rust/`.
- Задача `src/tNN_name/`: `mod.rs` (выбор по фиче), `stub.rs` (условие и `todo!()`), `solution.rs` (решение с разбором), `tests.rs`. Новый модуль добавь в `src/lib.rs`. Заготовка обязана компилироваться, иначе ломается весь крейт: для трейтов добавляй `impl` с `todo!()`.
- Против эталона: `cargo test --features solution`, против заготовки: `cargo test` (все тесты падают). Перед «готово» ещё `cargo fmt`.
- Новая задача: заготовка, решение, тесты и строка в `rust/README.md` (сортировка по сложности).
- Учебник `src/tutorial/lNN_тема/` (индекс `src/tutorial/README.md`): `LESSON.md`, `demo.rs` (всегда проходящие `#[test]` с assert), `stub.rs`, `solution.rs`, `tests.rs`, при необходимости `types.rs` (общие типы; `impl` пишет учащийся). `mod.rs` у уроков одинаковые (stub/solution по фиче + `#[cfg(test)] mod demo; mod tests;`), у `pub use` стоит `#[allow(unused_imports)]`. Урок регистрируется в `src/tutorial/mod.rs`, а он в `src/lib.rs`.
- Проверка учебника: `cargo test --features solution tutorial` проходит, а `cargo test tutorial` падает во всех `tests::` (демо проходят всегда). В заготовках с `-> impl Fn...` ставь замыкание-заглушку (`move |x| todo!()`): голое `todo!()` не компилируется. Тесты на потоки проверяют результат, а не время; проверки на зависание — через `recv_timeout`.

## Python (`python/`)

- Python 3.11+, только стандартная библиотека, `unittest`. В bash `python` это заглушка Microsoft Store: запускай `py -3.13`. Команды из `python/`.
- Задача `tasks/tNN_name/`: `__init__.py` (подключает `stub` или `solution` по `SOLUTION=1`), `stub.py`, `solution.py`, `test_*.py` (импорт из `.`).
- Против эталона: `SOLUTION=1 py -3.13 -W error -m unittest discover -t . -s tasks`, против заготовки: то же без переменной (все тесты падают). В докстрингах не пиши одиночные `\W`, `\w`: это SyntaxWarning.
- Новая задача: заготовка, решение, тесты и строка в `python/README.md` (сортировка по сложности).
- Учебник `tutorial/lNN_тема/` (для .NET-разработчика, индекс `tutorial/README.md`): `LESSON.md`, `test_demo.py` (всегда проходящие примеры), `stub.py`, `solution.py`, `test_<тема>.py`; `__init__.py` урока такой же, как у задач. Проверка: `SOLUTION=1 py -3.13 -W error -m unittest discover -t . -s tutorial` проходит, без переменной падают все тесты, кроме `test_demo`. Тест, который проходит на заготовке, ничего не доказывает: убирай (например, `NotImplementedError` является подклассом `RuntimeError`, не ждите его через `assertRaises(RuntimeError)`). Тесты с потоками и `asyncio` проверяй барьерами и счётчиками, а паузы держи в пределах 10–50 мс.

## Kubernetes (`kubernetes/`)

- Учебник `tutorial/lNN_тема/` (для .NET-разработчика, индекс `tutorial/README.md`): `LESSON.md`, `demo/*.yaml`, `exercises/NN-*.yaml` (заготовки с `# TODO`), `solutions/NN-*.yaml`, `check.sh`. Общая библиотека `tutorial/lib.sh`, запуск `tutorial/run.sh`. Команды из `kubernetes/tutorial/`, в Windows через Git Bash.
- Проверка: `./run.sh lNN [N]` (заготовки), `SOLUTION=1 ./run.sh lNN` (эталон), `./run.sh all`, `./run.sh clean`. Перед «готово»: с `SOLUTION=1` проходит всё, без него падает всё.
- Каждое упражнение идёт в своём namespace `tut-<урок>-e<N>-<случайное>` с меткой `tut.verify=1`; кластерных объектов не создавай, свои namespace пользователя (`learn-*`, argocd и др.) не трогай. `lib.sh` отказывается работать вне локального контекста (`kind-*`, `docker-desktop`, `minikube`, ...).
- Образы только уже скачанные и публичные: `nginx:1.28/1.29`, `busybox:1.37`, `curlimages/curl:8.17.0`. Нет metrics-server и ingress, `helm` не нужен.
- В Git Bash `lib.sh` ставит `MSYS_NO_PATHCONV=1` (иначе `/usr/...` в аргументах превращается в путь Windows), а пути к манифестам переводит `cygpath -m`. Проверки не должны зависеть от времени: ждут условий (`wait_for`, `wait_rollout`), а не `sleep`.

## Микросервисный проект (`dotnet-microservices/`)

- Источник правды по устройству: `docs/architecture.md` (диаграммы Mermaid). Меняешь код, который меняет схему, обнови и диаграмму. Все этапы реализованы; статус и цифры нагрузки в `README.md`.
- Инфраструктура: `docker compose -f infra/docker-compose.yml up -d` (проект `shopms`, порты нестандартные 55432/55672/59092/56379/59200, чтобы не пересекаться с другими локальными контейнерами пользователя; чужие контейнеры и кластер `kind-learn` не трогай). В Git Bash для `docker exec ... /opt/...` ставь `MSYS_NO_PATHCONV=1`.
- Тесты запускай из `dotnet-microservices/`: `dotnet test tests/Shop.UnitTests` (без инфраструктуры) и `dotnet test tests/Shop.IntegrationTests` (нужен compose; изоляция префиксом `t{hex}_`, всё созданное удаляется). Перед «готово»: сборка `Shop.sln` без предупреждений и оба проекта зелёные.
- Для Kafka и Redis в адресах пиши `127.0.0.1`, не `localhost`: на Windows `localhost` сначала пробует IPv6 и каждое подключение теряет около 2 секунд.
- Версии EF Core, Npgsql, JwtBearer закреплены на 10.x (11.x не поддерживает net10.0): не обновляй вслепую.
- Сервисы локально: `./scripts/start.sh`, `./scripts/stop.sh` (останавливают только свои процессы по pid-файлам в `.run/`); перед пересборкой остановить, иначе DLL заняты. Нагрузка: `LOADTEST=1 ./scripts/start.sh`, `./scripts/k6.sh <сценарий>`, `./scripts/check-invariants.sh`. Кириллицу в тела запросов отправляй не через curl в Git Bash (кодировка), а скриптом (`scripts/smoke.py`).
- Пароли и dev-ключ JWT учебные, настоящие секреты не добавляй.

## Сайт (`site/`)

- VitePress, публикуется на GitHub Pages воркфлоу `.github/workflows/pages.yml` при пуше в `main`.
- `site/gen.mjs` собирает страницы из файлов под git (`site/content/` и `sidebar.json` генерируются, руками не правь): все markdown, задачи и уроки из исходников, отдельные страницы решений. Разбор на странице решения берётся из верхнего комментария файла решения.
- Названия и сложность задач берутся из таблиц в README: новую задачу без строки в таблице сайт .NET не покажет.
- Команды из `site/`: `npm ci`, `npm run dev`, `npm run build` (около 5 минут).

## Правила

- Не коммить и не пушь без просьбы. Ветка по умолчанию `main`.
- Пароль в `docker-compose.yml` учебный; настоящие секреты в репозиторий не добавляй.
- Перед удалением или перезаписью пользовательских файлов смотри на содержимое.
