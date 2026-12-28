#!/usr/bin/env node
/**
 * Проверки контрактов Unity-проекта LAST CITY.
 *
 * Это проверки исходников, а не замена компиляции Unity и Play Mode:
 * они ловят те ошибки, которые Unity не покажет, пока проект не откроют
 * в редакторе (несуществующий API, забытый сброс ввода, потерянная резервная копия).
 *
 *   node Tools/check-project-contracts.js .
 */

const fs = require('fs');
const path = require('path');

const projectRoot = process.argv[2] || path.resolve(__dirname, '..');
const assetsRoot = path.join(projectRoot, 'Assets', 'LastCity');

if (!fs.existsSync(assetsRoot)) {
  console.error('Не найдена папка Assets/LastCity. Запускать из корня Unity-проекта.');
  process.exit(2);
}

const failures = [];

function read(relative) {
  const file = path.join(assetsRoot, relative);
  if (!fs.existsSync(file)) {
    failures.push(`Нет обязательного файла: ${relative}`);
    return '';
  }
  return fs.readFileSync(file, 'utf8');
}

function requireText(source, pattern, label) {
  if (!pattern.test(source)) failures.push(`Нарушен контракт: ${label}`);
}

function forbidText(source, pattern, label) {
  if (pattern.test(source)) failures.push(`Нарушен запрет: ${label}`);
}

// ---------------------------------------------------------------- редактор и сборка

const setup = read('Editor/LastCityProjectSetup.cs');
requireText(setup, /FindProperty\("m_AlwaysIncludedShaders"\)/, 'список Always Included Shaders правится через SerializedProperty');
requireText(setup, /AssetDatabase\.LoadAssetAtPath<GraphicsSettings>|LoadAllAssetsAtPath/, 'GraphicsSettings грузится через AssetDatabase');
forbidText(setup, /GraphicsSettings\.alwaysIncludedShaders\s*=/, 'несуществующий публичный API GraphicsSettings.alwaysIncludedShaders');
requireText(setup, /SetScriptingBackend\(NamedBuildTarget\.Android,\s*ScriptingImplementation\.IL2CPP\)/, 'Android собирается через IL2CPP');
requireText(setup, /AndroidApiLevel24/, 'минимальный API Android 24');

// ---------------------------------------------------------------- ввод

const input = read('Scripts/Input/InputService.cs');
const updateStart = input.indexOf('public static void Update()');
const updateEnd = input.indexOf('public static void EndFrame()', updateStart);
if (updateStart < 0 || updateEnd < 0) {
  failures.push('В InputService не найдены Update/EndFrame');
} else {
  const updateBody = input.slice(updateStart, updateEnd);
  const endFrameBody = input.slice(updateEnd);
  requireText(updateBody, /_externalAction\s*=\s*false/, 'одноразовое действие сбрасывается в Update');
  requireText(updateBody, /_externalHorn\s*=\s*false/, 'одноразовый сигнал сбрасывается в Update');
  requireText(updateBody, /_externalJump\s*=\s*false/, 'одноразовый прыжок сбрасывается в Update');
  requireText(updateBody, /_externalExit\s*=\s*false/, 'одноразовый выход сбрасывается в Update');
  forbidText(endFrameBody, /_external(?:Action|Horn|Jump|Exit)\s*=\s*false/, 'одноразовый экранный ввод нельзя сбрасывать до Update');
}

// ---------------------------------------------------------------- экранное управление

const mobile = read('Scripts/UI/MobileControls.cs');
requireText(mobile, /InputService\.SetExternalJump\(true\)/, 'на телефоне есть кнопка прыжка');
requireText(mobile, /InputService\.SetExternalBrake\(true\)/, 'на телефоне есть кнопка тормоза');
requireText(mobile, /ButtonScope\.OnFoot/, 'набор кнопок зависит от того, пешком игрок или за рулём');
requireText(mobile, /InputService\.SetExternalExit\(true\)/, 'на телефоне есть выход из машины');
requireText(mobile, /SetActive\(visible\)/, 'видимость экранных кнопок переключается по ситуации');

const router = read('Scripts/UI/UiButton.cs');
requireText(router, /!button\.Rect\.gameObject\.activeInHierarchy/, 'скрытые кнопки не ловят нажатия');
requireText(router, /OnPress\?\.Invoke\(\)/, 'кнопка сообщает о нажатии');
requireText(router, /OnRelease\?\.Invoke\(\)/, 'кнопка сообщает об отпускании');

// ---------------------------------------------------------------- автосалон и витрина

const hud = read('Scripts/UI/HudController.cs');
requireText(hud, /private void SelectCar\(int index\)/, 'выбор машины отделён от покупки');
requireText(hud, /private void BuySelectedCar\(\)/, 'покупка — отдельное действие');
requireText(hud, /_showroom\.Show\(definition\)/, 'витрина показывает выбранную машину');
requireText(hud, /_showroom\.SetActive\(false\)/, 'витрина выключается вместе с окном');
forbidText(hud, /Заправить/, 'заправка доступна только на АЗС, а не в меню автосалона');

const showroom = read('Scripts/UI/CarShowroom.cs');
requireText(showroom, /new RenderTexture\(/, 'витрина рендерится в RenderTexture');
requireText(showroom, /VehicleFactory\.Create\(definition,\s*_pivot\)/, 'витрина показывает настоящую модель машины');
requireText(showroom, /_texture\.Release\(\)/, 'текстура витрины освобождается при уничтожении');
requireText(showroom, /1 << PreviewLayer/, 'сцена витрины живёт на отдельном слое');
requireText(showroom, /mainCamera\.cullingMask &= ~\(1 << PreviewLayer\)/, 'слой витрины исключён из кадра игровой камеры');

// ---------------------------------------------------------------- сохранения

const save = read('Scripts/Core/SaveSystem.cs');
requireText(save, /TryReadFile\(SavePath,\s*out previousSnapshot\)/, 'повреждённое сохранение не затирает резервную копию');
requireText(save, /TryReadFile\(BackupPath,\s*out snapshot\)/, 'при повреждённом основном файле читается резервная копия');

// ---------------------------------------------------------------- покупка и сервисы

const economy = read('Scripts/Economy/EconomyService.cs');
requireText(economy, /GameEvents\.RaiseCarPurchased\(index\)/, 'покупка публикует событие, мир ставит машину на парковку');
requireText(economy, /public bool Refuel\(out string message\)/, 'заправка машины реализована в экономике');

const service = read('Scripts/City/ServicePointBehaviour.cs');
requireText(service, /case ServicePointType\.FuelStation:/, 'АЗС заправляет машину');
requireText(service, /case ServicePointType\.CarShop:/, 'автосалон открывает меню покупок');

const bootstrap = read('Scripts/Core/GameBootstrap.cs');
requireText(bootstrap, /GameEvents\.CarPurchased \+= OnCarPurchased/, 'покупка подхватывается миром');
requireText(bootstrap, /_interactor\.ExitVehicle\(\)/, 'перед заменой машины игрок высаживается');

// ---------------------------------------------------------------- загрузка мира

requireText(bootstrap, /StartCoroutine\(BuildWorldRoutine\(\)\)/, 'мир строится по кадрам, а не целиком в Awake');
requireText(bootstrap, /LoadingScreen\.Create\(transform\)/, 'во время загрузки показывается экран загрузки');
requireText(bootstrap, /_loading\.Hide\(\)/, 'экран загрузки убирается после сборки мира');
forbidText(bootstrap, /private void BuildWorld\(\)/, 'мир не должен собираться одним блоком без yields');

const city = read('Scripts/City/CityBuilder.cs');
requireText(city, /public System\.Collections\.IEnumerator BuildStaged\(/, 'город строится по шагам');
requireText(city, /yield return null;/, 'между шагами города управление возвращается движку');
forbidText(city, /public void Build\(int seed\)/, 'нет синхронной сборки города целиком — она замирала бы на телефоне');

const loading = read('Scripts/UI/LoadingScreen.cs');
requireText(loading, /_fill\.fillAmount = clamped/, 'полоса загрузки показывает реальный прогресс');
requireText(loading, /Image\.Type\.Filled/, 'прогресс рисуется заполняемой полосой');
requireText(loading, /Destroy\(_canvas\.gameObject\)/, 'экран загрузки освобождается после сборки мира');

// ---------------------------------------------------------------- графика и производительность

const quality = read('Scripts/Core/GraphicsQuality.cs');
requireText(quality, /public enum QualityPreset/, 'есть уровни графики');
requireText(quality, /ScalableBufferManager\.ResizeBuffers\(/, 'уровень графики меняет масштаб рендера');
requireText(quality, /Application\.targetFrameRate = 30/, 'на низком уровне игра ограничена 30 кадрами');
requireText(quality, /LightShadows\.None/, 'на низком уровне тени отключаются');
requireText(quality, /public static int TrafficCarCount/, 'число машин зависит от уровня графики');
requireText(quality, /public static int PedestrianCount/, 'число прохожих зависит от уровня графики');

requireText(bootstrap, /GraphicsQuality\.Changed \+= OnQualityChanged/, 'смена графики подхватывается миром');
requireText(bootstrap, /_traffic\.Respawn\(GraphicsQuality\.TrafficCarCount/, 'смена графики пересоздаёт трафик');
requireText(bootstrap, /_npcs\.Respawn\(GraphicsQuality\.PedestrianCount/, 'смена графики пересоздаёт прохожих');
requireText(bootstrap, /State\.Quality = snapshot\.Quality/, 'уровень графики восстанавливается из сохранения');

const state = read('Scripts/Core/GameState.cs');
requireText(state, /public QualityPreset Quality/, 'уровень графики хранится в состоянии игрока');

const hudMenu = read('Scripts/UI/HudController.cs');
requireText(hudMenu, /private void CycleQuality\(\)/, 'уровень графики переключается в меню');
requireText(hudMenu, /private void ToggleFpsCounter\(\)/, 'в меню есть счётчик кадров для проверки на телефоне');

// ---------------------------------------------------------------- звук

const audio = read('Scripts/Core/AudioSystem.cs');
requireText(audio, /AudioClip\.Create\(/, 'звуки делаются кодом, без файлов');
requireText(audio, /public void PlayHorn\(\)/, 'есть сигнал');
requireText(audio, /public void PlayClick\(\)/, 'есть щелчок интерфейса');
requireText(audio, /public void PlayImpact\(/, 'есть звук удара');
requireText(audio, /public void PlayExplosion\(/, 'есть звук взрыва');
requireText(audio, /public void PlayThunder\(\)/, 'есть звук грома');
requireText(audio, /public void SetEngine\(float speed, float maxSpeed\)/, 'звук двигателя зависит от скорости');
requireText(audio, /public void SetRain\(float wetness\)/, 'шум дождя зависит от погоды');

const audioHooks = read('Scripts/Vehicles/VehicleController.cs');
requireText(audioHooks, /AudioSystem\.Instance\.SetEngine\(/, 'машина игрока включает звук двигателя');
requireText(audioHooks, /AudioSystem\.Instance\.PlayImpact\(/, 'удары машины звучат');

const audioHud = read('Scripts/UI/HudController.cs');
requireText(audioHud, /private void ToggleSound\(\)/, 'в меню есть выключатель звука');

const audioSave = read('Scripts/Core/SaveSystem.cs');
requireText(audioSave, /public bool sound = true;/, 'настройка звука сохраняется');

// ---------------------------------------------------------------- промзона и свалка

const industrial = read('Scripts/City/IndustrialZoneBuilder.cs');
requireText(industrial, /public void Build\(District district, Transform parent, System.Random random\)/, 'промзона строится по кварталу');
requireText(industrial, /private void BuildScrapPiles/, 'в промзоне есть кучи хлама');
requireText(industrial, /private void BuildChimney/, 'в промзоне есть труба');
requireText(industrial, /private void BuildStorageTanks/, 'в промзоне есть цистерны');
requireText(industrial, /JunkPile\.Create\(_root/, 'кучи хлама ставятся в промзоне');

const junk = read('Scripts/City/JunkPile.cs');
requireText(junk, /public static JunkPile Create\(/, 'куча хлама создаётся кодом');
requireText(junk, /private void Scatter\(Collision collision, float speed\)/, 'в кучу можно въехать тараном');
requireText(junk, /if \(speed < 4f\) return;/, 'лёгкое касание кучу не разбивает');
requireText(junk, /debris\.SpawnDebris\(part, velocity/, 'разлетевшиеся части улетают как осколки');

const cityBuilder = read('Scripts/City/CityBuilder.cs');
requireText(cityBuilder, /if \(district\.Kind == DistrictKind\.Industrial\)/, 'промзона строится отдельно от обычных домов');

const industrialEvents = read('Scripts/City/CityEventSystem.cs');
requireText(industrialEvents, /case CityEventPlace\.Industrial:/, 'городское событие может быть в промзоне');
requireText(industrialEvents, /JunkPile pile = JunkPile\.Create/, 'свалка создаётся как городское событие');

const cityCatalog = read('Scripts/City/CityEventDefinition.cs');
requireText(cityCatalog, /Id = "scrap"/, 'есть событие «Расчистить свалку»');

// ---------------------------------------------------------------- окно управления

const controlsHud = read('Scripts/UI/HudController.cs');
requireText(controlsHud, /private void BuildControlsPanel\(\)/, 'есть окно «Управление»');
requireText(controlsHud, /CreateTextButton\(_menuList, "Управление"/, 'в меню есть пункт «Управление»');
requireText(controlsHud, /WASD — движение и управление машиной/, 'в окне перечислены клавиши');
requireText(controlsHud, /Левый стик — движение/, 'в окне описано управление на телефоне');

// ---------------------------------------------------------------- полицейский протокол и штрафы

const protocol = read('Scripts/Police/PoliceProtocol.cs');
requireText(protocol, /public bool StopRequested/, 'патруль может запросить остановку');
requireText(protocol, /public bool PayFine\(\)/, 'штраф можно оплатить');
requireText(protocol, /public bool AskWarning\(\)/, 'можно попросить предупреждение');
requireText(protocol, /public void Refuse\(\)/, 'можно отказаться от проверки');
requireText(protocol, /public static int FineForSpeed\(float speedKmh, float limitKmh, int priorOffences\)/, 'штраф считается по правилам браузерной версии');
requireText(protocol, /excess < 18f\) return prior > 0 \? 75 : 0;/, 'первое мелкое превышение бесплатно');

const protocolHud = read('Scripts/UI/HudController.cs');
requireText(protocolHud, /private void BuildProtocolPanel\(\)/, 'есть окно полицейского протокола');
requireText(protocolHud, /private void BuildRulesPanel\(\)/, 'есть окно «Штрафы и правила»');
requireText(protocolHud, /CreateTextButton\(_menuList, "Штрафы и правила"/, 'в меню есть пункт «Штрафы и правила»');

const protocolState = read('Scripts/Core/GameState.cs');
requireText(protocolState, /public class TrafficCitation/, 'нарушения хранятся с суммой и признаком оплаты');
requireText(protocolState, /public int FinesPaid;/, 'считается, сколько уплачено за штрафы');

const protocolSave = read('Scripts/Core/SaveSystem.cs');
requireText(protocolSave, /public int\[] citationFines/, 'суммы штрафов сохраняются');
requireText(protocolSave, /public bool\[] citationPaid/, 'признак оплаты сохраняется');

// ---------------------------------------------------------------- задания

const missions = read('Scripts/Missions/MissionManager.cs');
requireText(missions, /public bool CancelCurrent\(\)/, 'текущее задание можно отменить');
requireText(missions, /public string HintLine\(\)/, 'есть подсказка, что делать сейчас');
requireText(missions, /public List<Vector3> RemainingWaypoints\(\)/, 'мини-карта знает оставшиеся цели');
requireText(missions, /if \(Current\.ShowAllTargets\)/, 'задания с несколькими целями засчитывают любую цель');

const missionCatalog = read('Scripts/Missions/MissionCatalog.cs');
requireText(missionCatalog, /Name = "Поиск предметов"/, 'есть задание «Поиск предметов»');
requireText(missionCatalog, /Name = "Курьер"/, 'есть задание «Курьер»');
requireText(missionCatalog, /ShowAllTargets = true/, 'поиск предметов и курьер показывают все цели сразу');
requireText(missionCatalog, /StepDescriptions = new\[\]/, 'у заданий есть подсказка по шагам');

// ---------------------------------------------------------------- радио, фон города и сирена

const radio = read('Scripts/Core/RadioSystem.cs');
requireText(radio, /AudioClip\.Create\("RadioLoop"/, 'радио собирается кодом, без файлов');
requireText(radio, /private static readonly float\[\] Roots = \{ 220f, 175f, 196f, 165f \}/, 'корни мелодии перенесены из браузерной версии');
requireText(radio, /private static readonly int\[\] Scale = \{ 0, 7, 12, 15, 19, 15, 12, 7 \}/, 'гамма перенесена из браузерной версии');
requireText(radio, /public bool RadioEnabled = true;/, 'радио можно выключить');
requireText(radio, /GameEvents\.VehicleStateChanged \+= OnVehicleStateChanged;/, 'радио играет только в машине');

const radioHud = read('Scripts/UI/HudController.cs');
requireText(radioHud, /private void ToggleRadio\(\)/, 'в меню есть выключатель радио');

const radioSave = read('Scripts/Core/SaveSystem.cs');
requireText(radioSave, /public bool radio = true;/, 'настройка радио сохраняется');

const ambience = read('Scripts/Core/AudioSystem.cs');
requireText(ambience, /Build\("CityBedLoop", CityBedSamples\(\), true\)/, 'есть тихий фон города');
requireText(ambience, /private void UpdateBirds\(float dt\)/, 'есть редкие птицы');
requireText(ambience, /private void UpdateSiren\(float dt\)/, 'есть сирена полиции');
requireText(ambience, /_sirenHigh = Build\("SirenHigh"/, 'у сирены два чередующихся тона');

// ---------------------------------------------------------------- прогресс и задания

const progressHud = read('Scripts/UI/HudController.cs');
requireText(progressHud, /private void BuildProgressPanel\(\)/, 'есть окно прогресса и заданий');
requireText(progressHud, /private void RefreshProgress\(\)/, 'список заданий пересобирается');
requireText(progressHud, /ИЗ \{all\.Length\} ЗАДАНИЙ/, 'показывается счётчик выполненных заданий');
requireText(progressHud, /CreateTextButton\(_menuList, "Прогресс и задания"/, 'в меню есть вход в окно прогресса');
requireText(progressHud, /private void CancelCurrentMission\(\)/, 'текущее задание можно отменить');

const progressMissions = read('Scripts/Missions/MissionManager.cs');
requireText(progressMissions, /public bool CancelCurrent\(\)/, 'менеджер заданий умеет отменять текущее задание');

// ---------------------------------------------------------------- погода

const weather = read('Scripts/Core/WeatherSystem.cs');
requireText(weather, /public enum WeatherMode/, 'есть режимы погоды');
requireText(weather, /Changing = 0/, 'режим «меняется» — как в браузерной версии');
requireText(weather, /Clear = 1/, 'есть режим «ясно»');
requireText(weather, /Rain = 2/, 'есть режим «дождь»');
requireText(weather, /Cloudy = 3/, 'есть режим «облачно»');
requireText(weather, /GameConfig\.WeatherRainShare/, 'в режиме «меняется» дождь идёт часть цикла');
requireText(weather, /GameConfig\.RainDropCount/, 'дождь рисуется каплями');
requireText(weather, /_city\.RoadMaterial/, 'мокрый асфальт становится блестящим');
requireText(weather, /GraphicsQuality\.FogStartDistance/, 'в дождь туман становится ближе');
requireText(weather, /_clock\.WeatherDim = dim;/, 'погода приглушает солнце');

const weatherClock = read('Scripts/Core/GameClock.cs');
requireText(weatherClock, /public float WeatherDim/, 'часы учитывают погоду при освещении');
requireText(weatherClock, /public float Flash/, 'часы умеют вспышку молнии');

const weatherHud = read('Scripts/UI/HudController.cs');
requireText(weatherHud, /private void CycleWeather\(\)/, 'в меню есть переключатель погоды');
requireText(weatherHud, /"Погода: /, 'в меню показана текущая погода');

const weatherSave = read('Scripts/Core/SaveSystem.cs');
requireText(weatherSave, /public int weather = \(int\)WeatherMode\.Changing;/, 'выбранная погода сохраняется');

// ---------------------------------------------------------------- повреждения машины

const vehicleDamage = read('Scripts/Vehicles/VehicleDamage.cs');
requireText(vehicleDamage, /public class VehicleDamage : MonoBehaviour/, 'есть модель повреждений машины');
requireText(vehicleDamage, /GameConfig\.DamagePanelMaxHits/, 'деталь кузова отрывается после нескольких ударов');
requireText(vehicleDamage, /private void Detach\(Panel panel, bool violent\)/, 'деталь отрывается и улетает');
requireText(vehicleDamage, /public void Wreck\(\)/, 'разбитая машина разлетается на части');
requireText(vehicleDamage, /SpawnExplosion/, 'при разрушении машины происходит взрыв');
requireText(vehicleDamage, /public void Restore\(\)/, 'ремонт возвращает детали на место');
requireText(vehicleDamage, /GameConfig\.DamageSteeringFault/, 'перекос кузова тянет машину в рулке');

const debrisSystem = read('Scripts/Vehicles/DebrisSystem.cs');
requireText(debrisSystem, /public void SpawnDebris\(/, 'оторванные детали отлетают');
requireText(debrisSystem, /public void SpawnSparks\(/, 'при ударе летят искры');
requireText(debrisSystem, /GameConfig\.DebrisGravity/, 'детали падают на землю');

const explosion = read('Scripts/Vehicles/ExplosionEffect.cs');
requireText(explosion, /public static void Create\(/, 'взрыв создаётся кодом');
requireText(explosion, /Fireball/, 'у взрыва есть огненный шар');
requireText(explosion, /Shockwave/, 'у взрыва есть ударная волна');

const vehicleFactoryPanels = read('Scripts/Vehicles/VehicleFactory.cs');
requireText(vehicleFactoryPanels, /"PanelFront"/, 'у машины есть деталь кузова спереди');
requireText(vehicleFactoryPanels, /"PanelLeft"/, 'у машины есть деталь кузова сбоку');
requireText(vehicleFactoryPanels, /public static GameObject CreateWheel\(/, 'колесо можно вернуть на место после ремонта');

const vehicleDamageHook = read('Scripts/Vehicles/VehicleController.cs');
requireText(vehicleDamageHook, /_damage\.ApplyImpact\(point, normal, impact\)/, 'удар передаётся модели повреждений');
requireText(vehicleDamageHook, /public void Restore\(\)/, 'машину можно отремонтировать');
requireText(vehicleDamageHook, /if \(wheel\.parent != transform\) continue;/, 'оторванное колесо не крутится на машине');

const economyRepair = read('Scripts/Economy/EconomyService.cs');
requireText(economyRepair, /vehicle\.Restore\(\);/, 'ремонт в мастерской возвращает машину в порядок');

// ---------------------------------------------------------------- автобус и остановки

const busSystem = read('Scripts/Vehicles/BusSystem.cs');
requireText(busSystem, /public class BusSystem : MonoBehaviour/, 'есть система автобуса');
requireText(busSystem, /private void BuildRoute\(\)/, 'маршрут автобуса строится кодом');
requireText(busSystem, /private void SpawnCommuters\(int seed\)/, 'на остановках стоят пассажиры');
requireText(busSystem, /GameConfig\.BusStopHold/, 'автобус стоит на остановке несколько секунд');
requireText(busSystem, /GameConfig\.BusBoardTime/, 'пассажиры садятся перед отправлением');
requireText(busSystem, /GameConfig\.BusRideTime/, 'после посадки пассажир едет в автобусе');
requireText(busSystem, /light\.AllowsMovement\(leg\.RoadIndex\)/, 'автобус ждёт зелёного сигнала');
requireText(busSystem, /_traffic\.Obstacles\.Add\(Bus\)/, 'трафик видит автобус и тормозит перед ним');
requireText(busSystem, /Bus\.CanBeEntered = false;/, 'в автобус нельзя сесть: он едет по своему маршруту');

const busStop = read('Scripts/City/BusStop.cs');
requireText(busStop, /public bool HasWaiting/, 'остановка знает, ждёт ли кто-нибудь');
requireText(busStop, /public void NotifyBusArrived\(Vector3 doorPosition\)/, 'пассажиры идут к подъехавшему автобусу');
requireText(busStop, /public void BoardAll\(float rideSeconds\)/, 'пассажиры садятся в автобус');

const busStopBuilder = read('Scripts/City/BusStopBuilder.cs');
requireText(busStopBuilder, /public static GameObject Build\(/, 'навес остановки строится кодом');
requireText(busStopBuilder, /SignBoard|Sign/, 'у остановки есть знак');

const npcCommuter = read('Scripts/Npc/NpcAgent.cs');
requireText(npcCommuter, /public void InitializeCommuter\(/, 'прохожие умеют ждать автобус');
requireText(npcCommuter, /public bool IsWaitingForBus/, 'прохожие умеют ждать автобус');
requireText(npcCommuter, /public void BoardBus\(float rideSeconds\)/, 'прохожие умеют садиться в автобус');

const npcDirectorBus = read('Scripts/Npc/NpcDirector.cs');
requireText(npcDirectorBus, /public NpcAgent SpawnCommuter\(/, 'директор создаёт пассажиров у остановок');

// ---------------------------------------------------------------- городские события и сигнал
const cityEvents = read('Scripts/City/CityEventSystem.cs');
requireText(cityEvents, /public class CityEventMarker : Interactable/, 'событие отмечается столбом, с которым можно взаимодействовать');
requireText(cityEvents, /public void Complete\(CityEventDefinition definition\)/, 'событие можно выполнить');
requireText(cityEvents, /_state\.AddMoney\(definition\.Reward\)/, 'за событие платят деньгами');
requireText(cityEvents, /_state\.Heal\(definition\.Heal\)/, 'часть событий восстанавливает здоровье');
requireText(cityEvents, /private Vector3 RoadPosition\(\)/, 'событие умеет ставиться на улице');
requireText(cityEvents, /private Vector3 PlazaPosition\(\)/, 'событие умеет ставиться в парке');

const eventCatalog = read('Scripts/City/CityEventDefinition.cs');
requireText(eventCatalog, /Id = "cargo"/, 'есть событие с потерянным грузом');
requireText(eventCatalog, /Id = "busker"/, 'есть событие с уличным музыкантом');
requireText(eventCatalog, /Id = "parcel"/, 'есть событие с забытой сумкой');
requireText(eventCatalog, /Id = "roadside"/, 'есть событие с помощью водителю');
requireText(eventCatalog, /Id = "market"/, 'есть событие с уличной ярмаркой');
requireText(eventCatalog, /Place = CityEventPlace\.BusStop/, 'забытая сумка появляется на остановке автобуса');

const eventPlacement = read('Scripts/City/CityEventSystem.cs');
requireText(eventPlacement, /private Vector3 BusStopPosition\(\)/, 'событие умеет появляться на остановке автобуса');

const npcAgent = read('Scripts/Npc/NpcAgent.cs');
requireText(npcAgent, /public void ReactToHorn\(Vector3 hornPosition, Vector3 hornDirection\)/, 'прохожие реагируют на сигнал');
requireText(npcAgent, /GameConfig\.HornDodgeDuration/, 'прохожие отходят в сторону на несколько секунд');

const npcDirector = read('Scripts/Npc/NpcDirector.cs');
requireText(npcDirector, /GameEvents\.Horn \+= OnHorn/, 'директор прохожих слышит сигнал');

const vehicle = read('Scripts/Vehicles/VehicleController.cs');
requireText(vehicle, /GameEvents\.RaiseHorn\(transform\.position, transform\.forward\)/, 'машина игрока подаёт сигнал');
requireText(vehicle, /if \(!IsPlayerControlled\) return;/, 'сигнал работает только из машины игрока');
requireText(vehicle, /if \(!InputService\.Horn\) return;/, 'сигнал срабатывает только по нажатию');

const hudEvents = read('Scripts/UI/HudController.cs');
requireText(hudEvents, /private void UpdateCityEvent\(\)/, 'в интерфейсе видно активное городское событие');

// ---------------------------------------------------------------- итог

if (failures.length > 0) {
  console.error('Контракты проекта нарушены:');
  for (const failure of failures) console.error('  - ' + failure);
  process.exit(1);
}

console.log('Контракты Unity-проекта LAST CITY соблюдены.');
console.log('Это проверки исходников. Компиляция в Unity Editor, Play Mode и сборки на устройстве — отдельные этапы.');
