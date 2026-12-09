# Release-please: факты и ограничения

Research-тикет: [#5](https://github.com/aleha84/ai-for-developers-project-386/issues/5), дочерний к карте [#1](https://github.com/aleha84/ai-for-developers-project-386/issues/1).

Цель файла — собрать проверяемые факты по release-please применительно к этому репозиторию. Финальную стратегию выбирает отдельный тикет [#16](https://github.com/aleha84/ai-for-developers-project-386/issues/16); здесь нет рекомендации «делать так».

Дата исследования: 2026-12-09. Источники — официальный репозиторий `googleapis/release-please`, README `googleapis/release-please-action` и документация GitHub Actions. Ссылки на каждый существенный тезис — в тексте и в разделе «Источники».

## Краткие выводы

1. Release-please читает Conventional Commits, поддерживает release PR, обновляет changelog и версии файлов, ставит git-тег и создаёт GitHub Release. Публикацией в пакетные менеджеры (npm, NuGet) он не занимается: «It does not handle publication to package managers or handle complex branch management» ([README](https://github.com/googleapis/release-please/blob/main/README.md#release-please)).
2. Встроенной стратегии для .NET/NuGet нет. В списке поддерживаемых типов есть `node`, `simple`, `python`, `rust` и другие, но не `dotnet`/`nuget` ([README, Strategy types](https://github.com/googleapis/release-please/blob/main/README.md#strategy-language-types-supported)). Запрос на NuGet-стратегию открыт, PR не смержен по состоянию на 2026-12-09 ([issue #2984](https://github.com/googleapis/release-please/issues/2984), [PR #2983](https://github.com/googleapis/release-please/pull/2983)).
3. Два npm-пакета репозитория (`contract/`, `frontend/`) — штатный случай manifest-монорепо: для каждого пути можно включить `release-type: node`; release-please обновит `package.json`, `package-lock.json` и `CHANGELOG.md` ([manifest-releaser](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md), [node.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/node.ts#L33-L101)).
4. Для .NET-части нужен обходной путь: `simple` с файлом версии, либо `extra-files` с generic/XML-апдейтером. Сейчас в `backend/` нет ни `<Version>`, ни `version.txt`, поэтому источник версии для backend придётся завести отдельно ([customizing.md, Updating arbitrary files](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#updating-arbitrary-files)).
5. Минимальный набор: `.github/workflows/release-please.yml`, `release-please-config.json`, `.release-please-manifest.json`; права `contents: write`, `issues: write`, `pull-requests: write`; токен по умолчанию `GITHUB_TOKEN` ([release-please-action README](https://github.com/googleapis/release-please-action#basic-configuration), [Workflow Permissions](https://github.com/googleapis/release-please-action#workflow-permissions)).
6. `GITHUB_TOKEN` хватает на создание PR и тегов, но события от него не запускают обычные workflow; для PR, созданных токеном, GitHub теперь создаёт запуски в состоянии «approval required» ([GitHub docs, GITHUB_TOKEN](https://docs.github.com/en/actions/concepts/security/github_token#when-github_token-triggers-workflow-runs)). Если CI должен автоматически идти на release PR, нужен PAT или GitHub App token ([release-please-action, Other Actions on Release PRs](https://github.com/googleapis/release-please-action#other-actions-on-release-please-prs)).
7. Теги: `vX.Y.Z` или `<component>-vX.Y.Z` в зависимости от `include-component-in-tag`; `include-v-in-tag` по умолчанию `true` ([manifest-releaser, Subsequent Versions](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#subsequent-versions), [base.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/base.ts#L152-L153)).
8. Если GitHub Release для версии уже существует, GitHub API отвечает `422 already_exists`; release-please превращает это в `DuplicateReleaseError`, пишет warning, снимает/ставит labels; если все релизы в запуске оказались дубликатами — бросает ошибку ([github-api.ts](https://github.com/googleapis/release-please/blob/main/src/github-api.ts#L676-L742), [manifest.ts](https://github.com/googleapis/release-please/blob/main/src/manifest.ts#L1274-L1320)).

## 1. Как release-please работает

- Основа — [Conventional Commits](https://www.conventionalcommits.org/). `fix:` → patch, `feat:` → minor, `feat!:`/`fix!:`/`refactor!:` и т.п. → major ([README, How should I write my commits?](https://github.com/googleapis/release-please/blob/main/README.md#how-should-i-write-my-commits)).
- «Releasable unit» — коммит с префиксом `feat`, `fix` или `deps`; `chore` и `build` релиз не создают. Для Java и Python дополнительно учитывается `docs` ([README, Release Please bot does not create a release PR](https://github.com/googleapis/release-please/blob/main/README.md#release-please-bot-does-not-create-a-release-pr-why)).
- Release PR поддерживается в актуальном состоянии по мере мержа новых коммитов. После мержа release-please обновляет changelog и «language specific files», ставит тег на коммит и создаёт GitHub Release ([README, What's a Release PR?](https://github.com/googleapis/release-please/blob/main/README.md#whats-a-release-pr)).
- Жизненный цикл PR виден по labels: `autorelease: pending` → `autorelease: tagged`; `autorelease: published` — рекомендуемая конвенция для публикации, release-please её сам не ставит ([README, What's a Release PR?](https://github.com/googleapis/release-please/blob/main/README.md#whats-a-release-pr)).
- Рекомендуется squash-merge и линейная история: иначе changelog собирается из промежуточных коммитов PR, которые в main не имели смысла ([README, Linear git commit history](https://github.com/googleapis/release-please/blob/main/README.md#linear-git-commit-history-use-squash-merge)).
- Релиз можно форсировать через `Release-As: x.y.z` в теле коммита; release-please откроет PR на указанную версию ([README, How do I change the version number?](https://github.com/googleapis/release-please/blob/main/README.md#how-do-i-change-the-version-number)).
- Release-please не публикует пакеты и не управляет сложным ветвлением ([README](https://github.com/googleapis/release-please/blob/main/README.md#release-please)).

### Что обновляется для `node`-пакета

Node-стратегия собирает обновления для:

- `package.json` — поле `version`;
- `package-lock.json` и `npm-shrinkwrap.json` (если файлы есть; `createIfMissing: false`);
- `samples/package.json` (если есть);
- `CHANGELOG.md` (по умолчанию, путь настраивается);
- `changelog.json` (если существует).

Источник: [src/strategies/node.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/node.ts#L33-L101); запись версии в `package.json` — [src/updaters/node/package-json.ts](https://github.com/googleapis/release-please/blob/main/src/updaters/node/package-json.ts#L51-L60). Флаг `private` в `package.json` стратегией не проверяется — обновляется любое поле `version`.

### Что обновляется для `simple`

`simple` обновляет `version.txt` (имя переопределяется опцией `version-file`) и `CHANGELOG.md`. Обновление файла версии создаётся с `createIfMissing: false`: если файла нет, release-please пишет warning `file ... did not exist` и пропускает его, поэтому файл версии нужно завести заранее ([src/strategies/simple.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/simple.ts#L27-L53), [src/github.ts](https://github.com/googleapis/release-please/blob/main/src/github.ts#L845-L860)). В документации `simple` описан как «a repository with a version.txt and a CHANGELOG.md» ([README, Strategy types](https://github.com/googleapis/release-please/blob/main/README.md#strategy-language-types-supported)).

## 2. Факты о текущем репозитории

Проверено по файлам в `main`:

| Что | Факт |
| --- | --- |
| `contract/package.json` | `"name": "call-calendar-contract"`, `"version": "0.1.0"`, `"private": true`; есть `package-lock.json` |
| `frontend/package.json` | `"name": "frontend"`, `"version": "0.0.0"`, `"private": true`; есть `package-lock.json` |
| Корневой `package.json` | отсутствует |
| `backend/CallCalendar.Api/CallCalendar.Api.csproj` | `net10.0`, без `<Version>` |
| `backend/Directory.Build.props` | анализаторы и warnings-as-errors, без версии |
| `.github/workflows/ci.yml` | `permissions: contents: read`, запуск на `push` и `pull_request`, `mise run check` |
| Changelog-файлы | в репозитории отсутствуют |
| Git-теги релизов | в локальном клоне и на `origin` тегов нет (`git tag --list`, `git ls-remote --tags origin` пусты) |

Следствия:

- `node`-стратегия применима к `contract/` и `frontend/` без дополнительных файлов версии; обе зависимости уже имеют lock-файлы.
- Для backend нет готового поля версии. `node`-стратегию к `backend/` применить нельзя (нет `package.json`), `simple` потребует создать `version.txt`, а generic/XML-апдейтер потребует добавить в XML аннотацию или элемент версии ([customizing.md](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#updating-arbitrary-files)).
- Текущий CI имеет только `contents: read`; workflow release-please должен задать свои права явно ([workflow syntax, permissions](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#permissions)).

## 3. Какие файлы и workflow нужны

### Manifest-режим

Release-please может работать без manifest (через `release-type` в action), но для нескольких пакетов нужен manifest-режим. Manifest-режим требует два файла в корне целевой ветки:

- `release-please-config.json` — конфигурация пакетов;
- `.release-please-manifest.json` — последние выпущенные версии по путям.

Manifest должен существовать на tip целевой ветки; на первом запуске он может быть пустым (`{}`). Release-please сам записывает в него новые версии. Ручная правка manifest допустима только при bootstrap ([manifest-releaser, Manifest](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#manifest)).

Минимальный конфиг для двух node-пакетов (иллюстрация, не выбор стратегии):

```json
{
  "packages": {
    "contract": { "release-type": "node" },
    "frontend": { "release-type": "node" }
  }
}
```

Пути — каталоги относительно корня, а не файлы ([manifest-releaser, Bootstrap manually](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#bootstrap-manually)).

### Workflow

Официальный пример action v4 ([release-please-action README](https://github.com/googleapis/release-please-action#basic-configuration)):

```yaml
on:
  push:
    branches:
      - main

permissions:
  contents: write
  issues: write
  pull-requests: write

name: release-please

jobs:
  release-please:
    runs-on: ubuntu-latest
    steps:
      - uses: googleapis/release-please-action@v4
        with:
          token: ${{ secrets.MY_RELEASE_PLEASE_TOKEN }}
```

Факты по action:

- `token` по умолчанию — `secrets.GITHUB_TOKEN`; пример выше передаёт PAT, потому что иначе CI не запустится на release PR ([Action Inputs](https://github.com/googleapis/release-please-action#action-inputs), [GitHub Credentials](https://github.com/googleapis/release-please-action#github-credentials)).
- `config-file` по умолчанию `release-please-config.json`, `manifest-file` — `.release-please-manifest.json` ([Action Inputs](https://github.com/googleapis/release-please-action#action-inputs)).
- Action v4 использует manifest по умолчанию, если не задан `release-type` ([Upgrading from v3 to v4](https://github.com/googleapis/release-please-action#upgrading-from-v3-to-v4)).
- `release-type` задаёт простой режим без manifest и без тонкой настройки ([Advanced Release Configuration](https://github.com/googleapis/release-please-action#advanced-release-configuration)).
- `include-component-in-tag` добавляет префикс компонента к тегам и веткам, позволяя выпускать несколько библиотек из одного репозитория ([Action Inputs](https://github.com/googleapis/release-please-action#action-inputs)).

### Bootstrap

Два способа:

1. CLI: `release-please bootstrap --token=... --repo-url=<owner>/<repo> --release-type=<type>` — открывает PR с начальными config/manifest ([manifest-releaser, Bootstrap with CLI](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#bootstrap-with-cli)).
2. Вручную: создать `release-please-config.json` и `.release-please-manifest.json`, закоммитить в целевую ветку ([manifest-releaser, Bootstrap manually](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#bootstrap-manually)).

При первом запуске версию можно задать записью в manifest (`{"path": "1.1.1"}`) или ограничить историю через `bootstrap-sha` ([manifest-releaser, Bootstrapping](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#bootstrapping)).

### Дополнительные файлы

`extra-files` позволяет обновлять произвольные файлы:

- generic-апдейтер с аннотациями `x-release-please-version`, `x-release-please-start-version` и т.п.;
- JSON — поле по `jsonpath`;
- XML — элемент по `xpath`;
- YAML и TOML — аналогично.

Источник: [customizing.md, Updating arbitrary files](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#updating-arbitrary-files).

Это документированный способ обновлять, например, `<Version>` в `Directory.Build.props` или `version` в `package.json`, если пакет не описан как `node`-пакет. Для `.csproj`/`.props` есть XML-апдейтер, но не отдельная .NET-стратегия.

## 4. Варианты конфигурации

Ниже — варианты, которые технически поддерживаются. Выбор — за #16.

### Вариант A. Монорепо-манифест: `contract` + `frontend` как node, backend отдельно

```json
{
  "packages": {
    "contract": { "release-type": "node" },
    "frontend": { "release-type": "node" },
    "backend": { "release-type": "simple" }
  }
}
```

Что получается:

- у каждого пути свой компонент, свой `CHANGELOG.md`, свой тег `<component>-vX.Y.Z` (если включён компонент в теге);
- по умолчанию все пакеты собираются в один release PR ([manifest-releaser](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#manifest-driven-release-please));
- `backend/version.txt` должен существовать до первого запуска: при `createIfMissing: false` отсутствующий файл пропускается с warning `file ... did not exist`, и версия backend никуда не записывается ([simple.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/simple.ts#L27-L53), [github.ts](https://github.com/googleapis/release-please/blob/main/src/github.ts#L845-L860));
- вместо `simple` можно оставить backend вне manifest и версионировать только npm-пакеты; тогда backend не получает тега и changelog.

### Вариант B. Один общий релиз на весь репозиторий

Идея: один пакет в корне (`"."`), один тег `vX.Y.Z`, один `CHANGELOG.md`; версии `contract/`, `frontend/` и backend обновляются через `extra-files`.

Ограничения:

- `node` в корне требует корневой `package.json`, которого сейчас нет ([node.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/node.ts#L67-L90));
- `simple` в корне требует `version.txt` ([simple.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/simple.ts#L27-L53));
- обновление `contract/package.json` и `frontend/package.json` делается JSON-апдейтером с `jsonpath: "$.version"` ([customizing.md, Updating arbitrary JSON files](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#updating-arbitrary-json-files));
- backend — XML-апдейтер, если в XML появится версия ([customizing.md, Updating arbitrary XML files](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#updating-arbitrary-xml-files));
- changelog будет один на весь репозиторий, без разделения по пакетам.

Пример (иллюстративный):

```json
{
  "packages": {
    ".": {
      "release-type": "simple",
      "extra-files": [
        { "type": "json", "path": "contract/package.json", "jsonpath": "$.version" },
        { "type": "json", "path": "frontend/package.json", "jsonpath": "$.version" },
        { "type": "xml", "path": "backend/Directory.Build.props", "xpath": "//Version" }
      ]
    }
  }
}
```

Для XML-варианта в `Directory.Build.props` нужно предварительно добавить элемент `Version`; сейчас его там нет.

### Вариант C. Отдельные release PR на пакет

В manifest можно включить `"separate-pull-requests": true` — тогда release-please создаёт отдельный PR на каждый пакет вместо одного общего ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)). Это меняет количество PR и порядок мержа, но не меняет модель версий и тегов.

### Общие свойства всех вариантов

- Manifest-режим поддерживает и один пакет, и много пакетов ([manifest-releaser](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md)).
- Путь `"."` — специальный случай для корня репозитория ([manifest-releaser, Releasing Root Path](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#releasing-root-path-of-library-)).
- Release-please учитывает коммиты, затрагивающие файлы внутри пути пакета; для этого и нужна привязка к каталогам ([customizing.md, Subdirectories](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#subdirectories-paths-in-a-repository)).

## 5. Версии, теги и changelog

### Стратегии версионирования

| Стратегия | Поведение |
| --- | --- |
| `default` | breaking → major, feat → minor, fix → patch |
| `always-bump-patch` | всегда patch |
| `always-bump-minor` | всегда minor |
| `always-bump-major` | всегда major |
| `service-pack` | service pack для Java/backport (например, `1.2.3-sp.1`) |
| `prerelease` | prerelease-номер или prerelease-тип |

Источник: [customizing.md, Versioning Strategies](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#versioning-strategies).

Дополнительно:

- `bump-minor-pre-major` — breaking change до 1.0.0 поднимает minor, а не major;
- `bump-patch-for-minor-pre-major` — feat до 1.0.0 поднимает patch, а не minor;
- `release-as` — принудительная версия; после мержа PR его нужно убрать или поднять, иначе следующие запуски продолжат использовать ту же версию ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)).

### Теги

- Тег строится из версии, опционального компонента, опционального разделителя и опциональной `v` ([base.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/base.ts#L299-L307)).
- `include-v-in-tag` по умолчанию `true` ([base.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/base.ts#L152-L153)).
- `include-component-in-tag: false` даёт тег вида `v1.2.3`; иначе используется `<component>-v1.2.3` ([manifest-releaser, Subsequent Versions](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#subsequent-versions)).
- Для монорепо компонент — это имя, по которому различаются релизы и теги; его можно задать явно ([troubleshooting, What is a component?](https://github.com/googleapis/release-please/blob/main/docs/troubleshooting.md#what-is-a-component)).
- `tag-separator` меняет разделитель между компонентом и версией ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)).

### Changelog

- По умолчанию changelog группирует записи по типу коммита и ссылается на PR и коммиты ([customizing.md, Changelog Types](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#changelog-types)).
- Альтернатива — `changelog-type: github`: заметки генерирует GitHub API ([customizing.md, Changelog Types](https://github.com/googleapis/release-please/blob/main/docs/customizing.md#changelog-types)).
- Путь changelog задаётся `changelog-path` относительно каталога пакета; по умолчанию `CHANGELOG.md` ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)).
- `skip-changelog` отключает обновление changelog ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)).
- Секции и их порядок настраиваются `changelog-sections` ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)).

Важно для этого репозитория: `docs:`-коммиты для node-пакетов не являются releasable unit, поэтому серия только docs-коммитов не создаст release PR ([README](https://github.com/googleapis/release-please/blob/main/README.md#release-please-bot-does-not-create-a-release-pr-why)).

## 6. Права, токен и ограничения GitHub Actions

### Права workflow

Официально требуются:

```yaml
permissions:
  contents: write
  issues: write
  pull-requests: write
```

`contents` — теги и релизы, `issues` — labels, `pull-requests` — PR ([release-please-action, Workflow Permissions](https://github.com/googleapis/release-please-action#workflow-permissions)).

Если в workflow указать хотя бы одно право, все неуказанные становятся `none` ([workflow syntax, permissions](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#permissions)). Текущий `ci.yml` с `contents: read` не подходит для release-please.

### Настройка репозитория

Для личного репозитория по умолчанию:

- `GITHUB_TOKEN` имеет только read для `contents` и `packages`;
- workflow не разрешено создавать и одобрять pull requests.

Обе настройки меняются в Settings → Actions → General ([Managing GitHub Actions settings, Setting the permissions of the GITHUB_TOKEN](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository#setting-the-permissions-of-the-github_token-for-your-repository), [Preventing GitHub Actions from creating or approving pull requests](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository#preventing-github-actions-from-creating-or-approving-pull-requests)).

Даже с `permissions: pull-requests: write` release-please не сможет создать PR, если настройка «Allow GitHub Actions to create and approve pull requests» выключена. В README action это отмечено как отдельное требование ([release-please-action, Workflow Permissions](https://github.com/googleapis/release-please-action#workflow-permissions)).

### `GITHUB_TOKEN` и повторный запуск workflow

- События, вызванные `GITHUB_TOKEN`, не создают новые запуски workflow — это защита от рекурсии. Исключения: `workflow_dispatch` и `repository_dispatch`.
- Для `pull_request` с типами `opened`, `synchronize`, `reopened` запуски создаются в состоянии **approval required**: PR показывает баннер, и пользователь с write-доступом должен одобрить запуск.
- Для остальных событий запусков нет.

Источник: [GitHub docs, When GITHUB_TOKEN triggers workflow runs](https://docs.github.com/en/actions/concepts/security/github_token#when-github_token-triggers-workflow-runs).

Практическое следствие: если release PR должен проходить обязательный CI автоматически, нужен PAT или GitHub App installation token; `GITHUB_TOKEN` потребует ручного одобрения запуска ([release-please-action, Other Actions on Release PRs](https://github.com/googleapis/release-please-action#other-actions-on-release-please-prs)).

Дополнительно: `fork: true` требует токен пользователя, который может создавать форки; `GITHUB_TOKEN` для этого не подходит ([Action Inputs](https://github.com/googleapis/release-please-action#action-inputs)).

### Прочие ограничения Actions

- Release-please работает через GitHub API; для больших монорепо документация предлагает `sequential-calls` и настройку глубин поиска, чтобы снизить риск throttling/timeout ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)).
- По умолчанию поиск релизов ограничен последними 400, коммитов — последними 500; для старой истории это может потребовать увеличения ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)).
- `draft: true` без `force-tag-creation: true` может сломать поиск предыдущего релиза: GitHub не создаёт тег для draft release, и release-please не находит предыдущий релиз ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)).
- Если release PR закрыли и переоткрыли, label `autorelease: closed` сам не заменяется на `autorelease: pending`; нужен ручной возврат labels и `release-please:force-run` ([troubleshooting, What if my release PR is merged with autorelease:closed?](https://github.com/googleapis/release-please/blob/main/docs/troubleshooting.md#what-if-my-release-pr-is-merged-with-autoreleaseclosed)).

## 7. Что происходит, если версия уже существует

Здесь важно различать три сущности: версия в manifest, git-тег и GitHub Release.

### Обычный расчёт следующей версии

Release-please берёт последнюю выпущенную версию из `.release-please-manifest.json`, ищет коммиты после соответствующего релиза и применяет versioning strategy. Если новых releasable-коммитов нет, release PR не создаётся ([README, Release Please bot does not create a release PR](https://github.com/googleapis/release-please/blob/main/README.md#release-please-bot-does-not-create-a-release-pr-why), [manifest-releaser, Manifest](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#manifest)).

Поэтому ручное изменение `version` в `package.json` не задаёт «следующую версию»: источник истины — manifest и теги/релизы, а `package.json` перезаписывается при релизе ([manifest-releaser, Manifest](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#manifest)).

### Тег существует, а GitHub Release отсутствует

Manifest умеет «backfill» релизов по тегам: если для пути найден ожидаемый тег, он считается релизом с этим тегом и SHA ([manifest.ts, backfillReleasesFromTags](https://github.com/googleapis/release-please/blob/main/src/manifest.ts#L855-L915)). То есть голый git-тег без GitHub Release не обязан ломать следующий запуск.

### GitHub Release для версии уже существует

При создании релиза GitHub API возвращает `422` с ошибкой `already_exists`; release-please оборачивает это в `DuplicateReleaseError` ([github-api.ts](https://github.com/googleapis/release-please/blob/main/src/github-api.ts#L676-L742), [errors/index.ts](https://github.com/googleapis/release-please/blob/main/src/errors/index.ts#L77-L84)).

Поведение manifest-релиза:

- дубликаты не считаются фатальными сразу: release-please пишет `Duplicate release tag: ...`, собирает их в список и продолжает;
- если хотя бы один релиз создан, в PR добавляется комментарий со списком созданных релизов;
- если все кандидаты — дубликаты, после снятия `autorelease: pending` и установки `autorelease: tagged` бросается первая ошибка дубликата, и job падает;
- если дубликаты есть, но не все, job завершается успешно.

Источник: [manifest.ts](https://github.com/googleapis/release-please/blob/main/src/manifest.ts#L1274-L1320).

Отдельно: `force-tag-creation: true` создаёт git-ref тега и игнорирует `422`, если тег уже существует ([github-api.ts](https://github.com/googleapis/release-please/blob/main/src/github-api.ts#L676-L695)). Это не отменяет ошибку при уже существующем GitHub Release.

### Версия задана через `release-as` и уже выпущена

`release-as` принудительно задаёт версию и после мержа PR должен быть удалён или поднят; иначе следующие запуски продолжат использовать то же значение ([manifest-releaser, Configfile](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#configfile)). Если эта версия уже имеет GitHub Release, сработает ветка `DuplicateReleaseError` выше.

### Схема тегов не совпала

Если release-please ищет тег `<component>-v<version>`, а в репозитории теги `v<version>`, появляется ошибка `Expected 1 releases, only found 0`; лечится настройкой `include-component-in-tag: false` ([manifest-releaser, Subsequent Versions](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#subsequent-versions)).

### Версия уже существует в npm registry

Release-please не публикует пакеты и не проверяет registry ([README](https://github.com/googleapis/release-please/blob/main/README.md#release-please)). Конфликт версии в npm — задача шага публикации, а не release-please. В этом репозитории `contract` и `frontend` помечены `private`, поэтому публикация в npm им не нужна.

## 8. Ограничения, существенные для этого репозитория

1. **Нет .NET-стратегии.** Backend нельзя описать как `release-type: dotnet`; нужен `simple`, generic/XML extra-files или отказ от версионирования backend ([README, Strategy types](https://github.com/googleapis/release-please/blob/main/README.md#strategy-language-types-supported), [issue #2984](https://github.com/googleapis/release-please/issues/2984)).
2. **Нет корневого `package.json`.** Вариант «один node-пакет в корне» требует создать корневой `package.json`; иначе только `simple` или manifest с несколькими путями.
3. **Два независимых npm-пакета.** У них разные имена и текущие версии (`0.1.0` и `0.0.0`), поэтому нужно решить, версионировать их раздельно или синхронно.
4. **Приватные пакеты.** `private: true` не мешает release-please обновлять версию, но означает, что релиз не обязан сопровождаться публикацией ([node.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/node.ts#L33-L101)).
5. **Conventional Commits.** История должна быть линейной и с корректными префиксами; иначе changelog будет неполным или релиз не создастся ([README](https://github.com/googleapis/release-please/blob/main/README.md#linear-git-commit-history-use-squash-merge)).
6. **Один release PR на компонент.** Пока висит PR с `autorelease: pending`, новый PR не создаётся; застрявший label нужно снимать вручную ([README](https://github.com/googleapis/release-please/blob/main/README.md#release-please-bot-does-not-create-a-release-pr-why)).
7. **CI на release PR.** С `GITHUB_TOKEN` обязательные проверки могут требовать ручного одобрения; с PAT/App — идут автоматически ([GitHub docs](https://docs.github.com/en/actions/concepts/security/github_token#when-github_token-triggers-workflow-runs)).
8. **Настройка репозитория.** Для личного репозитория нужно явно разрешить Actions создавать PR ([GitHub docs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository#preventing-github-actions-from-creating-or-approving-pull-requests)).
9. **Manifest — источник истины.** Ручные правки версий в `package.json` будут перезаписаны; менять manifest вручную можно только на bootstrap ([manifest-releaser](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md#manifest)).
10. **Release-please не деплоит и не публикует.** Если в проекте нет публикации артефактов, ценность release-please сводится к версиям, changelog, тегам и GitHub Releases ([README](https://github.com/googleapis/release-please/blob/main/README.md#release-please)).

## 9. Что осталось решить тикету #16

Ни один из пунктов ниже здесь не выбирается:

1. Одна версия на весь репозиторий или отдельные версии у `contract`, `frontend`, `backend`.
2. Какие пакеты вообще участвуют в релизах: только npm-пакеты, только backend, или все три.
3. Где хранить версию backend: новый `version.txt`, `<Version>` в `Directory.Build.props`, `<Version>` в `.csproj`, или не версионировать backend.
4. Схема тегов: `vX.Y.Z` или `<component>-vX.Y.Z`; включает ли тег компонент; нужен ли `tag-separator`.
5. Один общий changelog или changelog на пакет; где он лежит.
6. Один комбинированный release PR или `separate-pull-requests`.
7. `GITHUB_TOKEN` или PAT/GitHub App; включать ли настройку «Allow GitHub Actions to create and approve pull requests»; должны ли проверки идти на release PR автоматически.
8. Начальные версии и `bootstrap-sha`; нужен ли первый принудительный релиз.
9. Нужны ли `release-as`, prerelease, `bump-*-pre-major` и прочие настройки versioning strategy.
10. Нужен ли release-please вообще, если публикации пакетов и деплоя нет, а версии нужны только для тегов/changelog.

## Источники

Официальная документация release-please:

- [googleapis/release-please — README](https://github.com/googleapis/release-please/blob/main/README.md)
- [docs/manifest-releaser.md](https://github.com/googleapis/release-please/blob/main/docs/manifest-releaser.md)
- [docs/customizing.md](https://github.com/googleapis/release-please/blob/main/docs/customizing.md)
- [docs/cli.md](https://github.com/googleapis/release-please/blob/main/docs/cli.md)
- [docs/troubleshooting.md](https://github.com/googleapis/release-please/blob/main/docs/troubleshooting.md)
- [googleapis/release-please-action — README](https://github.com/googleapis/release-please-action)

Исходный код release-please (поведение, которое не всегда описано в docs):

- [src/strategies/node.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/node.ts)
- [src/strategies/simple.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/simple.ts)
- [src/strategies/base.ts](https://github.com/googleapis/release-please/blob/main/src/strategies/base.ts)
- [src/updaters/node/package-json.ts](https://github.com/googleapis/release-please/blob/main/src/updaters/node/package-json.ts)
- [src/manifest.ts](https://github.com/googleapis/release-please/blob/main/src/manifest.ts)
- [src/github-api.ts](https://github.com/googleapis/release-please/blob/main/src/github-api.ts)
- [src/errors/index.ts](https://github.com/googleapis/release-please/blob/main/src/errors/index.ts)

.NET/NuGet:

- [issue #2984 — feature request: nuget strategy](https://github.com/googleapis/release-please/issues/2984)
- [PR #2983 — feat: add NuGet strategy with nuspec updater](https://github.com/googleapis/release-please/pull/2983)

GitHub Actions:

- [GITHUB_TOKEN](https://docs.github.com/en/actions/concepts/security/github_token)
- [Workflow syntax: permissions](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#permissions)
- [Managing GitHub Actions settings for a repository](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository)
- [Conventional Commits](https://www.conventionalcommits.org/)
- [Semantic Versioning](https://semver.org/)
