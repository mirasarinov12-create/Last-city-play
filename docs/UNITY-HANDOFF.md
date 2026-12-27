# LAST CITY · передача Unity-проекта

> Дата: 27.12.2026. Этот файл — точка входа для того, кто продолжит разработку.
> Он описывает, что уже сделано, что проверено, а что — нет.

---

## 1. Что здесь есть

| Что | Где | Состояние |
|---|---|---|
| Unity-проект | `unity/` | прототип, написан, **ещё не запускался в редакторе** |
| Технический план | `docs/UNITY-MIGRATION-PLAN.md` | актуален |
| Таблица механик | `docs/MECHANICS-MATRIX.md` | актуальна |
| Отчёт о проделанной работе | `docs/UNITY-REPORT.md` | актуален |
| Список оставшихся задач | `docs/UNITY-TODO.md` | актуален |
| Инструкция по запуску | `unity/README.md` | актуальна |
| Старая браузерная игра | `index.html`, `tests/` | **не трогаем**, это референс механик |

Ветка разработки: `arena/d395dc39-last-city-play`. Ветка `main` не меняется.

---

## 2. Что нужно сделать первым (это и есть главный шаг)

Проект **ни разу не импортировался в Unity**. В среде, где он писался, редактора
Unity не было, и C#-компилятора тоже не было. Поэтому всё, что ниже, — это
статические проверки, а не проверка работоспособности.

Порядок на стороне разработчика:

1. Поставить Unity Hub и редактор **Unity 6.3 LTS (`6000.3.31f1`)**.
2. Открыть папку `unity/` через Unity Hub («Add project from disk»).
3. Дождаться импорта. В первый раз Unity:
   - создаст недостающие файлы `ProjectSettings/` (`TagManager.asset`,
     `GraphicsSettings.asset`, `QualitySettings.asset` и другие);
   - создаст `Packages/packages-lock.json`;
   - перепишет `ProjectSettings/ProjectVersion.txt` реальной ревизией.
   Это нормально. Эти файлы **не** хранятся в репозитории — см. `unity/.gitignore`
   и раздел «Про .meta» в `unity/README.md`.
4. Открыть меню **LAST CITY → Настроить проект**. Скрипт
   `unity/Assets/LastCity/Editor/LastCityProjectSetup.cs` создаст URP-ассеты
   (`Assets/LastCity/Settings/`), выставит Player Settings (в том числе IL2CPP,
   графические API, ориентацию экрана) и добавит сцену в сборку.
   Скрипт отрабатывает и сам при первом открытии проекта; каждый его шаг
   выполняется отдельно, поэтому отсутствие URP не мешает настройкам.
5. Открыть `Assets/LastCity/Scenes/LastCity.unity` и нажать **Play**.

Ожидаемый результат: сверху видно город с улицами и светофорами, по улицам ездят
машины, ходят прохожие, внизу HUD с деньгами, здоровьем, часами и заданием.

### Если при импорте появились ошибки компиляции

Самые вероятные места:

- `Scripts/Util/UnityCompat.cs` — прослойка совместимости между версиями Unity.
  Если редактор новее и API изменился — правьте здесь.
- `Scripts/Input/InputService.cs` — использует новый Input System.
- `Scripts/UI/UiButton.cs` — своя реализация кнопки без `EventSystem`,
  чтобы ввод работал и мышью, и пальцем.
- `Scripts/Player/PlayerCamera.cs` — камера от первого и третьего лица.
- `Scripts/Police/PoliceSystem.cs` и `Scripts/City/RoadGraph.cs` — поиск пути
  по перекрёсткам.

---

## 3. Что уже работает (по коду)

| Механика | Файлы |
|---|---|
| Сборка мира из кода | `Core/GameBootstrap.cs`, `City/CityBuilder.cs` |
| Камера: третье лицо **и первое лицо** | `Player/PlayerCamera.cs`, `Player/PlayerAvatar.cs` |
| Движение игрока | `Player/PlayerController.cs` |
| Взаимодействие (E) и выход из машины (F) | `Player/PlayerInteractor.cs`, `Player/Interactable.cs` |
| Машины, вождение | `Vehicles/VehicleController.cs`, `Vehicles/VehicleFactory.cs` |
| Трафик, полосы, светофоры | `Vehicles/TrafficSystem.cs`, `City/TrafficLight.cs` |
| Прохожие и группы | `Npc/NpcAgent.cs`, `Npc/NpcDirector.cs` |
| Полиция: патруль, штраф, погоня по улицам | `Police/PoliceSystem.cs`, `City/RoadGraph.cs` |
| Задания (4 штуки, $500–$1000) | `Missions/MissionCatalog.cs`, `Missions/MissionManager.cs` |
| Деньги, ремонт, заправка, лечение | `Economy/EconomyService.cs` |
| Сервисные точки (5 типов) | `City/ServicePoint.cs`, `City/ServicePointBehaviour.cs` |
| HUD, мини-карта, магазин | `UI/HudController.cs`, `UI/MinimapRenderer.cs` |
| Мобильный ввод | `UI/MobileControls.cs`, `Input/InputService.cs` |
| Сохранения (с восстановлением мира) | `Core/SaveSystem.cs`, `Core/GameBootstrap.cs` |
| Смена времени суток | `Core/GameClock.cs` |
| Сборка под Android и Windows | `Editor/LastCityBuild.cs`, `Editor/LastCityProjectSetup.cs` |

---

## 4. Что НЕ проверено (честно)

| Проверка | Статус | Почему |
|---|---|---|
| Компиляция в Unity | ❌ не проверено | в среде нет редактора Unity и C#-компилятора |
| Импорт сцены | ❌ не проверено | сцена собрана руками, Unity её ещё не видел |
| Play Mode | ❌ не проверено | следствие предыдущего |
| Сборка Android / Windows | ❌ не проверено | нужен редактор с модулями Build Support |
| URP-ассеты | ⚠️ создастся сам | их нет в репозитории, создаёт `LastCityProjectSetup.cs` |
| Камера от первого лица | ⚠️ только статика | новый код, в Play Mode не проверялся |
| Светофоры, полосы, маршруты трафика | ⚠️ только статика | переписанный `TrafficSystem` не запускался |
| Погоня полиции по маршруту | ⚠️ только статика | `PoliceSystem` + `RoadGraph` не запускались |
| Мобильные кнопки (газ/тормоз) | ⚠️ только статика | `UiButton` теперь умеет `OnPress`/`OnRelease`, но на телефоне не проверялось |

Полный список открытых вопросов — в `docs/UNITY-TODO.md`.

---

## 5. Как проверять без Unity

```bash
# Синтаксис C# и ссылки между своими классами
node unity/Tools/check-csharp.js unity/Assets/LastCity
node unity/Tools/check-members.js unity/Assets/LastCity

# Метаданные Unity: создать недостающие .meta
node unity/Tools/generate-meta.js unity

# Старая браузерная версия (не должна сломаться от Unity-работ)
node --test tests/vehicle-damage.test.mjs tests/city-life.test.mjs
```

`check-csharp.js` и `check-members.js` — это **эвристики**, а не компилятор:
они ловят незакрытые скобки, несовпадение namespace и ссылки на несуществующие
члены наших же типов. Заменой компиляции они не являются.

В GitHub Actions есть workflow `.github/workflows/unity-checks.yml` — он запускает
ровно эти проверки на каждом PR. Сборку игры он не делает.

---

## 6. Правила проекта

1. `main` не меняется напрямую.
2. PR не объединяются без разрешения владельца.
3. Старые файлы (`index.html`, `tests/`, `docs/AUDIT.md`) не удаляются и не правятся.
4. Новый файл в `Assets/` → прогнать `generate-meta.js` и закоммитить `.meta` вместе с ним.
5. Работа идёт поэтапно: сначала основа проекта, потом игровой контент.
6. Технический план и прототип не выдаются за готовую игру.
7. **Никогда не писать, что сборка успешна, если она не запускалась.**

---

## 7. Связь с PR #28

PR **#28** (`fix/unity-input-save-restoration`) — черновик, база — текущая ветка.
Его правки **перенесены в эту ветку вручную** и доведены до ума:

| Что было в PR #28 | Что в этой ветке сейчас |
|---|---|
| `UiButton` хранит `OnPress`/`OnRelease` | так же + вызов `OnRelease` при отпускании мышью и пальцем |
| `MobileControls` прячет ручку джойстика, гасит удержания | так же + кнопки «Вид» и «Выход» |
| `InputService.EndFrame` чистит внешние команды | перенесено, но с важной поправкой: одноразовые команды сбрасываются **в `Update` после чтения**, а не в `EndFrame`. Иначе нажатие экранной кнопки терялось бы между кадрами (HUD обрабатывает касания позже, чем `GameBootstrap`). |
| `GameBootstrap` восстанавливает позиции и состояние машины | так же + машина садится за руль, если игрок был в ней |
| `VehicleController.RestorePersistentState` | так же |
| `SaveSystem` читает резервную копию | так же |

PR #28 **не объединён** и остаётся открытым — решать это владельцу. Дублирующих
систем в проекте нет: всё сделано внутри существующих классов.

---

## 8. Куда двигаться дальше (по приоритету)

1. Открыть проект в Unity, починить ошибки компиляции, запустить Play.
2. Проверить в Play: движение, оба вида камеры, взаимодействие из машины, трафик, погоню.
3. Доделать URP-настройки (свет, тени, пост-обработка) под «стилизованный low-poly».
4. Сборка Android: тест на реальном телефоне (таймфрейм, память, управление).
5. Контент: больше машин, зданий, NPC, заданий, звук.
6. Экран загрузки и отдельная сцена меню (сейчас мир строится целиком в `Awake`).

Подробный список — в `docs/UNITY-TODO.md`.

---

## 9. Как это попало в GitHub

- Ветка: `arena/d395dc39-last-city-play`
- PR: открыт в `main`, **не объединён** (см. ссылку в описании PR).
- GitHub Actions: `.github/workflows/pages.yml` (старая браузерная версия) и
  `.github/workflows/unity-checks.yml` (проверки Unity-проекта).
