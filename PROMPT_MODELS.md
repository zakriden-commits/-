# ПРОМПТ ДЛЯ ИИ-АГЕНТА: заменить процедурные модели на настоящие (машины, персонажи, здания)

> Скопируйте весь текст ниже (от «ТЫ — 3D-ТЕХНИЧЕСКИЙ ХУДОЖНИК» до конца) в другой ИИ-агент,
> у которого есть доступ в интернет к магазинам ассетов и к Unity. Он сделает ту же работу,
> которую не может сделать агент без доступа к ассетам.

---

## ТЫ — 3D-ТЕХНИЧЕСКИЙ ХУДОЖНИК И UNITY-ИНЖЕНЕР

Твоя задача — взять уже работающую игру и **заменить процедурную геометрию на настоящие
модели из Blender/FBX с анимациями**, ничего не сломав в геймплее.

### 0. Что уже есть (не переделывай с нуля!)

Это **готовая рабочая часть 1** 3D-игры в духе CRMP / GTA San Andreas, район «Атагинский»:

- Unity **2022.3.62f2 LTS**, **Built-in Render Pipeline**, **Input Manager (old)**, Windows x64.
- Никаких сторонних пакетов (нет URP/HDRP, Cinemachine, TMP, Input System). Сцены и префабы
  вручную не редактируются — всё строится кодом во время Play.
- Район собирается из скриптов: 3×3 квартала, дороги по осям x=0, ±100 / z=0, ±100.
- Уже реализовано и **должно продолжать работать**:
  - вокзал «Атагинский вокзал» (старт игры), площадь, платформа;
  - работа **таксистом** (заказы «точка А → точка Б»), работа **автобусом №7** (6 остановок, посадка пассажиров);
  - телефон по **F12**: работы, магазин 24/7, автосалон **AvtoDyadya**, тюнинг, ФСБ, заметки;
  - магазин 24/7: телефон, SIM-карта, аптечка, маска; HUD с полосой HP слева сверху, мини-карта, деньги, розыск;
  - **ФСБ**: 6 агентов в масках, патруль, погоня, остановка машины игрока, вытаскивание через окно,
    протокол, посадка в их Mercedes, доставка в КПЗ на 3 минуты, цитаты, Вор-советчик по клавише E;
  - автосалон: 10 машин (Лада 2107 … Lamborghini Aventador, Tesla Cybertruck) с реальной физикой
    (Rigidbody + 4 WheelCollider), `Space` — тормоз/ручник, `Shift` — дрифт;
  - тюнинг (покраска, мотор, сцепление, ремонт), звук (синтез кодом), пост-обработка
    (bloom, цветокоррекция, виньетка), текстуры 2048² в `Assets/Resources/Textures`.

### 1. Структура проекта (не меняй имена и API без необходимости)

```
Assets/
├── Editor/AtaginskSetup.cs              меню «Атагинск», автосоздание сцены
├── Shaders/WorldText.shader, PostFX.shader
├── Resources/Textures/*.png             13 текстур 2048² (asphalt, concrete, facadeA…D, brick, sand…)
├── Resources/Models/                    ← СЮДА кладём модели (создать папку)
└── Scripts/
    ├── Core/      GameBootstrap, Game, Art, Tex, MeshLib, ModelLibrary, PostFx, Sound, Notify
    ├── World/     WorldBuilder, Landmarks, Props, WorldData, Marker, Interact
    ├── Player/    PlayerController, CameraRig, PlayerCombat
    ├── NPC/       Humanoid (процедурный человек), Pedestrian
    ├── Vehicles/  CarProfile (каталог), CarVisual (кузов), CarControl (физика), CarAI
    ├── Jobs/      JobSystem
    ├── Police/    FsbSystem, JailSystem
    └── UI/        Hud, PhoneUI, UiKit
```

**Ключевой контракт (сохрани его!):**
```csharp
// Assets/Scripts/Core/ModelLibrary.cs
public static bool Has(string key);
public static GameObject Spawn(string key, Transform parent, Vector3 localPos, float targetLength,
                               Material fallbackPaint = null, bool flattenToGround = true);
```
`CarVisual.Build()` уже вызывает:
```csharp
var modelKey = p.Style.ToString().ToLowerInvariant();            // sedan, hatch, sport, suv, pickup, van, bus, cyber, police
var external = ModelLibrary.Spawn(modelKey, v.Body, Vector3.zero, p.Length, v.paint);
if (external == null) v.BuildBody(p);                            // фолбэк на процедурный кузов
```
То есть **достаточно положить файлы с правильными именами** — код их подхватит.

### 2. Что именно нужно скачать

**Лицензия: только CC0 / Public Domain / CC-BY (с указанием автора в CREDITS.md).**
Годится: Kenney (Car Kit, City Kit), Quaternius (Ultimate Vehicles, Modular Characters + анимации),
Poly Pizza (CC0-фильтр), Sketchfab (фильтр «CC0»), ambientCG (текстуры PBR), Mixamo (анимации,
аккаунт Adobe — бесплатно, но лицензия разрешает использование в играх).

Нужно:

1. **Машины** (8 типов): седан, хэтчбек, спорткар, внедорожник, пикап, фургон, автобус, «кибертрак».
   Требования к модели: только кузов (колёс может не быть — игра добавит свои), масштаб в метрах,
   низ в нуле, Y вверх, перед в +Z.
2. **Персонажи с анимациями** (опционально, второй этап): гуманоид с ригом (Humanoid-rig),
   анимации Idle / Walk / Run / Punch / Arrest / Sit. Нужно 4 варианта внешности:
   гражданский, водитель такси, водитель автобуса, боец ФСБ (балаклава + белая маска-щиток + бронежилет).
3. **Здания** (опционально): типовые коробки-модули (3–5 этажей) с окнами, вывесками, крышей.
4. **Анимации для ботов** (обязательно к персонажам): Idle, Walk, Run, Punch.

### 3. Имена файлов — строго так

Кладите в `Assets/Resources/Models/`:

| Файл | Что это |
|---|---|
| `sedan.fbx` | седан (Лада 2107, BMW E34, Mercedes W210, BMW M5, Corolla) |
| `hatch.fbx` | хэтчбек (Лада Приора) |
| `sport.fbx` | спорткар (Skyline R34, Supra MK4, Aventador) |
| `suv.fbx` | внедорожник |
| `pickup.fbx` | пикап |
| `van.fbx` | фургон |
| `bus.fbx` | автобус ЛиАЗ (маршрут №7) |
| `cyber.fbx` | кибертрак |
| `police.fbx` | седан ФСБ (Mercedes) — если нет, игра подставит `sedan` |
| `character.fbx` + `Animator` | опционально: общий гуманоид с анимациями |

Если хотите отдельную модель под конкретную машину — `ModelLibrary` ищет ключ по `p.Style`,
поэтому альтернатива: расширь `CarVisual.Build()` словарём `p.Name → ключ` и положи
`lada2107.fbx`, `supra.fbx` и т.д.

### 4. Настройки импорта в Unity (важно!)

Для каждой модели в Inspector:

- **Scale Factor**: 1 (модель уже в метрах). Если пришла в сантиметрах — `Scale Factor = 0.01`.
- **Convert Units**: включено, **Bake Axis Conversion**: включено.
- **Read/Write Enabled**: выключено (для моделей не нужно).
- **Generate Colliders**: выключено — физику делает `CarControl` (4 WheelCollider + BoxCollider).
- **Materials**: `Material Creation Mode = Standard`, **Location = Use External Materials**,
  либо просто оставь встроенные — `ModelLibrary` покрасит материалы с именем `Default-Material`.
- **Meshes → Normals**: Import, **Tangents**: Calculate (MikkTSpace) — если используешь нормал-мапы.
- Скелетные модели: **Rig = Humanoid**, **Animation Type = Generic/Humanoid**, **Avatar Definition = Create From This Model**.

### 5. Технические ограничения

1. Unity остаётся **2022.3.62f2 LTS, Built-in RP, Input Manager (old)**. Никаких новых пакетов.
2. Не менять публичный API: `CarVisual.Wheels[4]`, `CarVisual.Seat`, `CarVisual.DoorPoint`,
   `CarVisual.DriverDummy`, `CarControl.Profile/Visual/PlayerDriven/SpeedKph`,
   `Humanoid.Speed/Running/PunchTime/Masked/SetVisible/Punch`, `Game.I.*`, `JobSystem.*`, `FsbSystem.*`.
3. Колёса, сиденье, «водитель-заглушка» и физика **остаются процедурными** — их добавляет код.
   Если модель содержит свои колёса, удалите их из FBX, иначе будут двойные.
4. Весь код должен компилироваться **без ошибок и без предупреждений** в консоли.
5. Суммарный размер добавленных ассетов — **до 100 МБ**, количество файлов — до 500.
   Не коммить `Library/`, `Temp/`, `obj/`, `*.csproj` (они в `.gitignore`).
6. Сцены и префабы руками не редактировать — только ассеты + код, объекты создаются в рантайме.
7. Русский язык в UI и именах сохранить (шрифт — встроенный, `Art.Label`, без TMP).

### 6. Порядок работы

1. Прочитай `README_RU.md` и `Assets/Scripts/Core/ModelLibrary.cs`, `Vehicles/CarVisual.cs`,
   `NPC/Humanoid.cs` — пойми текущие точки подстановки.
2. Скачай модели (CC0), приведи к масштабу/ориентации в Blender:
   - Apply All Transforms (`Ctrl+A` → All Transforms);
   - Origin → Center of Mass / Bottom;
   - перед машины в +Z, Y вверх; экспорт **FBX Binary**, `Y Up`, `Scale 1.0`.
3. Положи в `Assets/Resources/Models/` с именами из таблицы.
4. В Unity: **Ctrl+R**, дождись импорта, **Play**.
5. Проверь по чек-листу (ниже) и почини всё, что не так **в коде**, а не руками в сцене.
6. Закоммить изменения в ту же ветку, добавить `CREDITS.md` со ссылками и лицензиями.

### 7. Чек-лист приёмки

- [ ] Консоль пустая (нет красных ошибок и предупреждений компиляции).
- [ ] Игра стартует у вокзала, район виден целиком, камера от третьего лица работает.
- [ ] Все 10 машин в автосалоне выглядят как **модели, а не кубы**; колёса крутятся и поворачиваются.
- [ ] `Space` — тормоз, `Shift` — дрифт (машину заносит), машина не проваливается сквозь землю.
- [ ] Машина масштабирована по длине профиля (Лада короче Cybertruck), стоит колёсами на земле.
- [ ] Такси и автобус работают: заказ/остановки, пассажиры, деньги начисляются.
- [ ] F12 — телефон, все вкладки открываются, покупки списывают деньги.
- [ ] ФСБ: первый удар прощают, второй — погоня, садятся в Mercedes, останавливают, вытаскивают,
      протокол, везут в КПЗ, 3 минуты, Вор даёт советы по E.
- [ ] Мини-карта, HUD, звук, пост-обработка работают.
- [ ] Персонажи (если заменил) — с анимациями, не «едут» по земле, не застревают в стенах.
- [ ] FPS ≥ 40 на среднем ПК, размер `Assets` — в пределах лимита.

### 8. Что сдать

- Коммит(ы) в ветку `arena/a78a50be-repo`.
- `CREDITS.md`: источник, автор, лицензия каждой модели.
- Короткий отчёт: что скачано, какие ключи `ModelLibrary`, что изменено в коде, скриншоты до/после.
