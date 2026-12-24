# Ассеты проекта «Nurmadog»

> **Важно о том, что я НЕ могу сделать сам:** в среде агента нет доступа к сторонним
> каталогам моделей, анимаций и звуков (разрешены только github.com, npm, pypi и
> похожие хосты для пары библиотек). Поэтому **скачивание всех ассетов ниже делаешь
> ты вручную**. Файлы не попадают в репозиторий — они вписываются в проект и живут в
> папках под `Assets/`. Проверяй лицензию на странице источника перед релизом!

Правила хранения:

- Модели: `Assets/Art/Models/`
- Текстуры: `Assets/Art/Textures/`
- Звуки: `Assets/Audio/`
- Анимации (можно хранить прямо в папках сцен/пресетов; для контроллера — `Assets/Animations/`)
- Материалы: `Assets/Materials/`
- UI-шрифты: `Assets/UI/Fonts/`
- Сцены: `Assets/Scenes/`

Имя файла — латиницей (кириллица в путях и отладочных выводах — часто источник
проблем с импортом и сборкой).

---

## 1. Модели бойцов (3 шт. — Humanoid, с лицами)

| Целевой путь | Кто | Требования | Источник (бесплатно) |
|---|---|---|---|
| `Assets/Art/Models/Beleya.fbx` | «Беля» | хилый, немного бороды, чёрные волосы с круглой белой прядью; губы и лицо читаются хорошо | Mixamo + правки в Blender; Sketchfab (соискать «male fighter»); Kenney |
| `Assets/Art/Models/Shram.fbx` | «Шрам» | невысокий, накачанный, жёлтые волосы, шрам на лице | Mixamo + правки в Blender; Sketchfab |
| `Assets/Art/Models/Sergy.fbx` | «Серый» | обычное телосложение, аккуратные серые волосы | Mixamo; Sketchfab |

- Rig: **Humanoid**, Skeleton: generic; Scale: 1.0 (единицы в файле считаются как метры).
- Пока файлы пустые — игра не должна падать: скрипты играют с предупреждениями
  в Console, если файла нема (TODO — добавить в GameManager/PlayerController).
- Лицо: в FBX **обязателен** отдельный head-меш с текстурой лица. Мимика
  (visemes/mouth shapes) — опционально; хотя бы читаемое лицо с текстурой.
- Рекомендую Mixamo (бесплатно, учётная запись Adobe) — это Humanoid FBX с rig.
  **Проверь лицензию на сайте** (Mixamo обычно разрешает использование в
  играх, но всегда проверяй актуальные условия). Если лицензия не подходит —
  найди другую модель в Sketchfab с лицензией CC0/CC-BY (фильтр «No redistribution»
  НЕ включать) либо смоделируй в Blender сам.
- Точка: в Arena я видел упоминание «Blender + MPFB2». **Я не знаю, что такое
  «MPFB2»** — я не могу проверить этот инструмент и его лицензию. Скажи мне,
  что это, и я подскажу, как им пользоваться; иначе используй Mixamo + Blender.

## 2. Офис-ринг (сцена боя)

| Целевой путь | Что | Источник |
|---|---|---|
| `Assets/Art/Models/Ring_Outlet.fbx` или отдельные меши (floor, ropes, skirting, balcony) | ринг в закрытом офисе: сцена-пол, канаты, свет над сценой | Sketchfab (поиск «office ring», CC0); Kenney Interior (CC0) |
| `Assets/Art/Textures/office_floor_albedo.png` | пол офиса (панели, ковёр-ковролин) | Poly Haven (CC0), Kenney |
| `Assets/Art/Textures/office_wall_*.png` | стены, стекло, светильники | Poly Haven, Kenney |

- Пока модель нет — сцена будет пустой (boot-сцена остаётся валидной).
- Цель: «закрытый офис», не стадион. Сетки можно собрать из примитивов (комедийно) —
  но итоговая версия должна выглядеть как реальная офисная сцена. Для теста —
  можно проходить пока с временными мешами (greybox), но финальная цель — модель.

## 3. Зрители (для кат-сцены 5)

| Целевой путь | Что | Источник |
|---|---|---|
| `Assets/Art/Models/Crowd/*.fbx` (5–6 штук, низкополигональные) | люди, сидящие/стоящие в офисе | Sketchfab (free people); Kenney (CC0) |

- Анимации зрителей: 7-8 переходных кадров (shocked jump, hands up, laughing).
- Зрители должны иметь тот же Humanoid rig, чтобы можно было клипить их анимации.

## 4. Судья

| Целевой путь | Что | Источник |
|---|---|---|
| `Assets/Art/Models/Judge.fbx` | лысый, борода (внешний вид по требованию), костюм с надписью «СУДЬЯ» | Mixamo / Sketchfab (проверь лицензию) |

- Надпись «СУДЬЯ» — текстура на рубашку: создаётся в Unity материалом
  на плоском (или на меше рубашки) — CanvasTexture + UGUI; **не нужно** 3D-текстом.
- Файл для надписи: `Assets/Art/Textures/judge_shirt_text.png` (рисовать/вставить).

## 5. Больничная сцена (сцена 7–8)

| Целевой путь | Что | Источник |
|---|---|---|
| `Assets/Art/Models/Hospital/*.fbx` | койка, палата (пол, стена, лампа, шкаф) | Kenney Interiores (CC0); Sketchfab (проверить) |

## 6. Звуки (целевые пути в `Assets/Audio/`, формат .ogg/.mp3)

| Целевой путь | Что | Источник |
|---|---|---|
| `Assets/Audio/hit_light.ogg` | удар по корпусу (лёгкий) | Freesound (проверить CC-лицензию); Mixkit (free, check terms) |
| `Assets/Audio/hit_heavy.ogg` | тяжёлый удар | Mixkit/Freesound (проверить) |
| `Assets/Audio/head_hit.ogg` | удар в голову | Mixkit/Freesound (проверить) |
| `Assets/Audio/whoosh.ogg` | виляние/взмах руки | Mixkit (проверить) |
| `Assets/Audio/breathe_loop.ogg` | дыхание с усталостью (loop) | Freesound (проверить) |
| `Assets/Audio/crowd_shock.ogg` | шок зрителей | Freesound (проверить) |
| `Assets/Audio/crowd_laugh.ogg` | смех/реплика зрителя | Freesound (проверить) |
| `Assets/Audio/gong.ogg` | гонг (начало/конец раунда) | Mixkit/Freesound (проверить) |
| `Assets/Audio/knockdown_thud.ogg` | падение вниз (thud) | Mixkit (проверить) |
| `Assets/Audio/getup_groan.ogg` | стон/вставание | Mixkit (проверить) |
| `Assets/Audio/hospital_ambience.ogg` | фон больницы (loop) | Freesound (проверить) |

- Source licenses: **Freesound** — CC0/CC-BY/CC-BY-SA (проверяй, что разрешено
  включение в игру; ищи фильтр по лицензии). **Mixkit** — free for use (проверяй
  актуальные условия). Лицензии всегда сверяй в источнике перед релизом.

## 7. Анимации (Humanoid, в `Assets/Animations/`)

Список будет уточняться на этапе 2–3, но начальный — обязателен:

| Файл | Что | Источник |
|---|---|---|
| `attack_left_straight.anim` (1 прямой L) | Humanoid, ~0.4–0.7 сек | Mixamo (free, проверить лицензию); Blender |
| `attack_left_side.anim` (2 боковой L) | Humanoid | Mixamo |
| `attack_left_uppercut.anim` (3 апперкот L) | Humanoid | Mixamo |
| `attack_right_straight.anim` (4 прямой R) | Humanoid | Mixamo |
| `attack_right_side.anim` (5 боковой R) | Humanoid | Mixamo |
| `attack_right_uppercut.anim` (6 апперкот R) | Humanoid | Mixamo |
| `idle_fight.anim` | idle стоя в бою, готовый к удару | Mixamo / Blender |
| `walk_forward.anim` | передвижение вперед | Mixamo |
| `hit_light.anim` | лёгкая влетает в нас | Mixamo / Blender |
| `hit_heavy.anim` | тяжёлый толчок/отбрасывание | Mixamo / Blender |
| `knockdown.anim` | падение на пол (с выбросом) | Mixamo / Blender |
| `getup.anim` | вставание в нокдауне | Mixamo / Blender |
| `knockout_down.anim` | нокдаун со снятым ударом | Mixamo / Blender |
| `faint_out.anim` | «выход» из сознания | Mixamo / Blender |
| `celebrate_jump.anim` | прыжок радости (Шрам) | Mixamo |
| `head_snap_headbang.anim` | поворот головы (реакция) | Mixamo / Blender |
| `judge_countdown.anim` | судья считает (ручное жест) | Mixamo / Blender |
| `crowd_shock.anim` | реакция зрителя (руки вверх) | Mixamo / Blender |
| `hospital_lie.anim` | лёжа в больничной койке | Mixamo / Blender |
| `getup_fail.anim` | не встает (для нокдауна) | Mixamo / Blender |

- Все анимации — Humanoid rig, формат .anim (через Animation clip в Blender/Mixamo).

## 8. Текстуры (`Assets/Art/Textures/`)

| Файл | Назначение | Источник |
|---|---|---|
| `office_metal_grey.png` | металл, офисные панели | Poly Haven (CC0) |
| `office_carpet_dark.png` | ковёр (ринг-пол) | Poly Haven, Kenney |
| `office_wood.png` | древесина (стол, ринг) | Poly Haven |
| `normal/*.png` | нормали для текстур | Poly Haven (CC0) |

## 9. UI и шрифты

| Файл | Что | Источник |
|---|---|---|
| `Assets/UI/Fonts/UI_Font.ttf` | шрифт UI, с поддержкой кириллицы (Roboto, Montserrat, Oswald, Rubik, PT Sans — OFL лицензия) | Google Fonts (OFL, проверять) |

- Потом перетащить .ttf в Unity → создать TMP Font Asset (Free Fonts
  через TMP essential window: Alt+Shift+T? — в 2022.3: **Window → TextMeshPro → Import TMP Font Asset**).

## 10. Локализация / текст

Весь текст в меню и UI — на русском. Списка дополнительных локализаций нет.

---

## Настройки импорта (Unity 2022.3)

| Объект | Что поставь |
|---|---|
| FBX модели | Rig: **Humanoid**; Animation Type: **Humanoid**; Skeleton: Generic; Scale Factor: 1 (единицей = метр); материала Unity Update Materials? **Disable** и перепривязывать руками, либо оставить Unity Materials |
| FBX модели — звук/фона | Animation Type: Legacy (для статики сними флаг); Optimize: **Strip Bone Swaps**? нет — оставь дефолт |
| Анимации | Animation Type: **Humanoid**; Bake: None (не baking); Loop: keep |
| Albedo/Антипуб | Texture: Compression = **DXT1/BC1** (или BC5 для нормалей), sRGB = **enabled** |
| Normal map | Compression DXT5/BC5, sRGB = **disabled** |
| Звуки (.ogg/.mp3) | Load Type: **Decompress On Load** для ударов/всплесков, **Streaming** для музыки и тяжелых loop-звуков (breathing loop — Streaming? нет, Decompress для тестов; финальная — оптимизировать) |
| Текстуры UI (Canvas Texture) | Alpha Hit: Static (read/write), которым вы создадите CanvasTexture |

## Известные оговорки

- В этой песочнице я сам **не могу скачать** ничего из списка выше
  (разрешены только github / npm / pypi). Скачивание — за тобой.
- Полный список файлов ассетов — для Этапа 6 (мы будем настраивать их
  Editor-скриптом, чтобы не ломать проект).
- Пока ассеты отсутствуют, игра не должна падать: любые отсутствующие файлы
  должны вызывать только предупреждения в Console (см. правила проекта).
