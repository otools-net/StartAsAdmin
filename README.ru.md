<div align="center">

<img src="src/App/Assets/StartAsAdmin.svg" width="96" height="96" alt="Логотип StartAsAdmin">

# StartAsAdmin

### Ваши средства администрирования запускаются вместе с Windows. С повышенными правами. Без запроса пароля.

[![CI](https://github.com/otools-net/StartAsAdmin/actions/workflows/ci.yml/badge.svg)](https://github.com/otools-net/StartAsAdmin/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/otools-net/StartAsAdmin?include_prereleases&sort=semver&label=release)](https://github.com/otools-net/StartAsAdmin/releases)
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Offline](https://img.shields.io/badge/telemetry-none-10893E)

[English](README.md) · [Español](README.es.md) · **Русский**

[**Скачать**](https://github.com/otools-net/StartAsAdmin/releases/latest) ·
[Руководство пользователя](docs/user-guide/ru/01-getting-started.md) ·
[Как это работает](#как-это-работает) ·
[Безопасность](#безопасность)

<br>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ru/managed-tasks-dark.png">
  <img src="docs/images/ru/managed-tasks-light.png" width="860" alt="Управляемые задачи StartAsAdmin: программы, которые при входе запускаются от имени администратора с повышенными правами">
</picture>

</div>

---

## Проблема

Вы поступаете разумно: повседневная работа — в **обычной учётной записи**, а для изменений есть отдельная
**учётная запись администратора**. Но некоторым программам, которые должны работать постоянно (мониторам оборудования,
регуляторам вентиляторов, средствам для RGB-подсветки и периферии), нужны права администратора. Поэтому **каждый вход**
начинается так:

> 🛑 *Контроль учётных записей: разрешить этому приложению вносить изменения на вашем устройстве?*
> *Введите пароль администратора…* (по разу для каждой из этих программ)

У всех привычных обходных путей есть своя цена:

| Обходной путь | Нет запроса при входе | Окно и значок в области уведомлений видны | UAC остаётся включённым | Запуск с повышенными правами |
|---|:---:|:---:|:---:|:---:|
| Раздел Run / папка автозагрузки | ❌ | ✅ | ✅ | ✅ после запроса |
| Планировщик заданий с «наивысшими правами» от имени администратора | ✅ | ❌ работает скрыто | ✅ | ✅ |
| Отключить UAC / работать администратором | ✅ | ✅ | ❌ | ✅ |
| **StartAsAdmin** | ✅ | ✅ | ✅ | ✅ |

## Решение

StartAsAdmin один раз устанавливает небольшую службу Windows. При каждом входе она запускает выбранные вами программы
**от имени вашей учётной записи администратора, сразу с повышенными правами, на вашем рабочем столе**: окна и значки в
области уведомлений появляются как обычно, а запрос UAC не появляется вовсе, потому что программе никогда не нужно
повышать права. UAC остаётся включённым, а вы продолжаете работать обычным пользователем.

Windows запрашивает пароль администратора **только во время настройки StartAsAdmin** и больше никогда — при входе.

## Возможности

<table>
<tr>
<td width="50%" valign="top">

### 🛡️ Управляемые задачи
Программы, которые при входе запускаются от имени администратора с повышенными правами, **без запроса UAC**. Задержка и
порядок для каждой программы (перетаскиванием карточек), переключатель включения и кнопка **Пробный запуск**, которая запускает программу прямо
сейчас точно так же, как при входе.

</td>
<td width="50%" valign="top">

### 🧭 Вся автозагрузка в одном списке
Разделы реестра Run и RunOnce, папки автозагрузки и задания при входе — для вас и для всех пользователей. Отключайте
элементы (совместимо с диспетчером задач), удаляйте их с автоматической резервной копией или **переносите в StartAsAdmin**
одним щелчком.

</td>
</tr>
<tr>
<td valign="top">

### 📊 Панель запуска
Сколько длилась загрузка Windows, когда каждая программа была готова после входа, время по программам и сбои —
чтобы было видно, что на самом деле замедляет вход. Уведомление сообщает, что StartAsAdmin работает при входе
(его можно выключить), и о каждой программе, которую не удалось запустить.

</td>
<td valign="top">

### 🪄 Мастера на каждом шаге
Мастер настройки устанавливает службу, сохраняет пароль администратора (проверенный в Windows, в зашифрованном виде) и
переносит программы, которые сейчас запрашивают пароль. Мастер задач проверяет каждое значение по ходу ввода.

</td>
</tr>
<tr>
<td valign="top">

### 🔒 Безопасность в основе
Изменять задачи могут только администраторы с повышенными правами. Пароли может прочитать только SYSTEM. Программы,
которые может подменить обычный пользователь, блокируются. Приложение отказывается связываться с поддельной службой.

</td>
<td valign="top">

### 🎨 Как родная в Windows 11
Fluent-дизайн с Mica, светлая и тёмная темы, английский, испанский и русский языки (приложение и руководство),
встроенное руководство пользователя и переносная версия в одном файле.
Работает полностью офлайн: без телеметрии, без рекламы, без учётной записи.

</td>
</tr>
</table>

## Снимки экрана

<table>
<tr>
<td width="50%">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ru/dashboard-dark.png">
  <img src="docs/images/ru/dashboard-light.png" alt="Панель мониторинга с историей длительности загрузки и временем готовности каждой программы">
</picture>
<p align="center"><b>Панель мониторинга</b>: время загрузки и готовность каждой программы</p>
</td>
<td width="50%">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ru/startup-entries-dark.png">
  <img src="docs/images/ru/startup-entries-light.png" alt="Все элементы автозагрузки из реестра, папок автозагрузки и планировщика заданий">
</picture>
<p align="center"><b>Элементы автозагрузки</b>: всё, что запускается вместе с Windows</p>
</td>
</tr>
<tr>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ru/wizard-setup-6-dark.png">
  <img src="docs/images/ru/wizard-setup-6-light.png" alt="Мастер настройки: перенос существующих программ автозагрузки в StartAsAdmin">
</picture>
<p align="center"><b>Мастер настройки</b>: перенос программ, запрашивающих пароль</p>
</td>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ru/wizard-task-5-dark.png">
  <img src="docs/images/ru/wizard-task-5-light.png" alt="Шаг проверки в мастере задач с пробным запуском">
</picture>
<p align="center"><b>Мастер задач</b>: проверка, сохранение и пробный запуск</p>
</td>
</tr>
<tr>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ru/wizard-setup-2-dark.png">
  <img src="docs/images/ru/wizard-setup-2-light.png" alt="Мастер настройки объясняет, как работает StartAsAdmin">
</picture>
<p align="center"><b>Как это работает</b> — объяснение до установки</p>
</td>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/ru/settings-dark.png">
  <img src="docs/images/ru/settings-light.png" alt="Настройки: тема, язык, служба, сохранённые учётные записи и сведения о программе">
</picture>
<p align="center"><b>Настройки</b>: тема, язык, служба и учётные записи</p>
</td>
</tr>
</table>

## Начало работы

1. **[Скачайте](https://github.com/otools-net/StartAsAdmin/releases/latest)** `StartAsAdmin-<версия>-portable.exe`
   (нужен [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)) или
   `-portable-selfcontained.exe` (среда выполнения не нужна) и запустите его.
2. Откроется **мастер настройки**:
   1. **Перезапустить от имени администратора**: Windows *один раз* запросит пароль администратора, потому что вы настраиваете StartAsAdmin.
   2. **Установить службу**: StartAsAdmin копируется в `C:\Program Files\Otools.net\StartAsAdmin`, и служба запускается.
   3. **Учётная запись администратора**: например, `.\Admin` и её пароль (проверяется, хранится в зашифрованном виде).
   4. **Перенос программ**: отметьте те, что запрашивают пароль при входе.
3. Выйдите из системы и войдите снова. Программы запустятся **без запроса**.

Полное руководство пользователя — в [docs/user-guide/ru](docs/user-guide/ru/01-getting-started.md) и в самом приложении
(**Справка**). Язык выбирается в разделе **Настройки → Язык**.

**Требования:** Windows 10 или 11 (x64), учётная запись администратора и её пароль, а также .NET 10 Desktop Runtime,
если вы не используете автономную сборку.

## Как это работает

```
 Вход ─► служба StartAsAdmin (LocalSystem)
           │  ждёт задержку каждой задачи
           │  LogonUser(Admin) → связанный токен с повышенными правами → сеанс вошедшего пользователя
           ▼
         CreateProcessAsUser(winsta0\default)  ─►  программа работает с повышенными правами на вашем рабочем столе
```

Процесс создаётся **сразу с повышенными правами**, поэтому окно согласия Windows (`consent.exe`) вообще не участвует.
Задачи могут также использовать **планировщик заданий** («выполнить с наивысшими правами»), что тоже обходится без UAC,
но не может показать интерфейс другой учётной записи, поэтому подходит только для фоновых средств.

Подробности (на английском): [agents/architecture/service-launch.md](agents/architecture/service-launch.md).

## Безопасность

Служба может запускать программы от имени администратора, поэтому она надёжно защищена:

- **Только администраторы с повышенными правами** могут добавлять, изменять и проверять задачи и сохранять пароли
  (проверяется олицетворением клиента канала).
- **Пароли** проверяются в Windows, шифруются через DPAPI от имени SYSTEM, хранятся в папке, доступной только SYSTEM,
  и никогда не передаются обратно в приложение.
- **Подменяемые программы блокируются**: если обычный пользователь может изменить программу или её папку, запуск
  отклоняется, если только администратор явно его не разрешил.
- **Исполняемый файл службы находится в Program Files**, куда обычные пользователи не могут записывать.
- **Никаких поддельных служб**: приложение связывается только с каналом, владельцем которого являются
  SYSTEM/Администраторы; служба создаёт канал с `FirstPipeInstance` и отклоняет сетевых клиентов.

Подробнее (на английском): [agents/architecture/security.md](agents/architecture/security.md).

## Версии

StartAsAdmin использует [семантическое версионирование](https://semver.org/lang/ru/). Каждый [выпуск](https://github.com/otools-net/StartAsAdmin/releases)
содержит:

| Файл | Для чего |
|---|---|
| `StartAsAdmin-<версия>-portable.exe` | Один файл, нужен .NET 10 Desktop Runtime (~17 МБ) |
| `StartAsAdmin-<версия>-portable-selfcontained.exe` | Один файл, больше ничего устанавливать не нужно (~185 МБ) |
| `StartAsAdmin-<версия>-win-x64.zip` | Обычная папка: приложение, `service\` и `Help\` |
| `SHA256SUMS.txt` | Контрольные суммы всех файлов |

Для обновления запустите новую версию и выберите **Настройки → Установить / обновить**.

<details>
<summary><b>Сборка из исходного кода</b></summary>

<br>

Нужны .NET 10 SDK и git (версия вычисляется по тегам git).

```powershell
dotnet build Otools.Net.StartAsAdmin.slnx                 # Debug
dotnet build Otools.Net.StartAsAdmin.slnx -c Release      # без предупреждений (предупреждения считаются ошибками)
dotnet test  --solution Otools.Net.StartAsAdmin.slnx      # модульные и интеграционные тесты
./build/smoke-test.ps1                                    # отрисовывает каждую страницу/шаг мастера на en, es и ru, сообщает об ошибках привязки
./build/publish.ps1 [-SelfContained]                      # artifacts/publish/StartAsAdmin (папка)
./build/publish.ps1 -Portable [-SelfContained]            # artifacts/publish/StartAsAdmin-portable/StartAsAdmin.exe (один файл)
./build/package-release.ps1                               # artifacts/release: файлы выпуска из таблицы выше
```

**Переносная сборка**: один `StartAsAdmin.exe`, который запускается откуда угодно (USB-накопитель, «Загрузки»). Он
содержит обычную структуру папок в виде zip-архива; **Установить службу** распаковывает её в
`C:\Program Files\Otools.net\StartAsAdmin`, так что установленная копия — обычная папка.

**Версии** берутся из тегов git с помощью [MinVer](https://github.com/adamralph/minver): тег `v1.2.0` даёт `1.2.0`,
последующие коммиты — `1.2.1-alpha.0.N`. Отправка тега `v*.*.*` запускает
[процесс выпуска](.github/workflows/release.yml), который собирает, тестирует и публикует выпуск на GitHub.
Каждый push и pull request запускает [CI](.github/workflows/ci.yml). Подробности (на английском):
[agents/conventions/versioning.md](agents/conventions/versioning.md).

В решении используются централизованное управление пакетами (`Directory.Packages.props`), SonarAnalyzer.CSharp и
анализаторы .NET с `TreatWarningsAsErrors` в Release. Тексты интерфейса хранятся в файлах `.resx` (английский,
испанский и русский): см. [agents/conventions/localization.md](agents/conventions/localization.md) (на английском).

| Путь | Содержимое |
|---|---|
| `src/Core` | Модели, абстракции, протокол канала, проверка, расчёты для панели |
| `src/Infrastructure` | Поставщики реестра / папок автозагрузки / планировщика заданий, хранилище, хранилище DPAPI, код запуска Win32, клиент/сервер канала |
| `src/Service` | Служба Windows (Generic Host) |
| `src/App` | Приложение WPF (WPF-UI, MVVM), мастера, страницы |
| `tests/<Проект>.Tests` | Тесты xUnit v3 для каждого проекта |
| `docs/` | Руководство пользователя (`docs/user-guide`, `es/`, `ru/`), снимки экрана и план реализации ([docs/PLAN.md](docs/PLAN.md)) |
| `agents/` | База знаний для ИИ-агентов: начните с [AGENTS.md](AGENTS.md) |

</details>

## Устранение неполадок

См. [docs/user-guide/ru/07-troubleshooting.md](docs/user-guide/ru/07-troubleshooting.md). Сообщения службы находятся в
*Просмотр событий → Приложение* (источник **Otools.net.StartAsAdmin**, на английском).

## О программе

StartAsAdmin входит в **Otools.net** — семейство небольших программ, которые уважают вашу конфиденциальность. Она работает
полностью офлайн: не собирает данные, не показывает рекламу и не требует онлайн-аккаунта. Всё, что она хранит, остаётся
на вашем компьютере. Сохранённые пароли зашифрованы, и прочитать их может только служба StartAsAdmin.

## Лицензия

StartAsAdmin — свободное программное обеспечение под [лицензией MIT](LICENSE).
