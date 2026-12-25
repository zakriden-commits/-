# Атагинск — Unity 2022.3

Этот каталог содержит кодовую Unity-версию игры и подготовленные FBX-ассеты.
Сцены и префабы не редактируются вручную: `GameBootstrap` создаёт мир при Play.

## Требования

- Unity **2022.3.62f2 LTS**, Windows x64;
- Built-in Render Pipeline;
- встроенные модули **Vehicles** и **IMGUI** (`com.unity.modules.vehicles` и
  `com.unity.modules.imgui`, уже указаны в `Packages/manifest.json`);
- `TextMesh`/`Font` использует встроенный TextRendering API без отдельного
  package `com.unity.modules.textrendering` (в Unity 2022.3 его нет);
- старый Input Manager (`activeInputHandler = 0`);
- встроенный шрифт через `Art.Label`/`TextMesh`, без TextMeshPro;
- для повторной генерации моделей — Blender 4.5 Python или совместимый `bpy`.

URP/HDRP, Cinemachine, Input System и сторонние Unity-пакеты не нужны.

## Запуск в Unity

1. Откройте каталог как Unity-проект версии 2022.3.62f2 и дождитесь импорта.
2. Editor setup автоматически настраивает ModelImporter и пытается создать
   `Assets/Resources/AnimatorControllers/Humanoid.controller` после импорта.
   Если проект уже был импортирован до добавления setup, выполните
   **Ataginsk → Setup models and animator** один раз.
3. Нажмите Play. Мир, игрок, 10 машин, пешеходы, HUD и телефон создаются кодом.
   Старт — у вокзала; камера — от третьего лица.

Управление: WASD, Shift — бег/дрифт, Space — прыжок/тормоз, E — взаимодействие
и выход, F12 — телефон, ЛКМ — удар. В машине Space тормозит, Shift помогает
дрифту. Заказы такси/автобуса №7, покупки и последовательность ФСБ/КПЗ доступны
через телефон, а взаимодействия с объектами — в мире игры.

## Ассеты

Все финальные модели лежат в `Assets/Resources/Models/`:

| Ключ | Содержимое |
| --- | --- |
| `sedan`, `hatch`, `sport`, `suv`, `pickup`, `van`, `bus`, `cyber`, `police` | кузов без wheel/tire mesh; колёса добавляет `CarVisual` |
| `character` / `character_civilian` | гражданский humanoid |
| `character_taxi` | водитель такси с Bone-skinned cap |
| `character_bus` | водитель автобуса с Bone-skinned cap |
| `character_fsb` | балаклава, белая маска и бронежилет, привязанные к костям |
| `building1`, `building2`, `building3` | исходные стены/окна/двери/крыша; 3, 4 и 5 этажей (у `building3` добавлены 2 реальных фасадных уровня) |

У каждого humanoid после Unity import должны быть takes `Idle`, `Walk`, `Run`,
`Punch`, `Sit`, `Arrest` (FBX importer может добавлять префикс вроде
`Armature|Walk`; код находит clips по суффиксу). Модели подготовлены в метрах,
Y-up/+Z-front после конвертации Unity, с низом в нуле в rest pose.

Текстуры находятся в `Assets/Resources/Models/Textures/<asset>/` и имеют
уникальные префиксы asset. Это исключает перезапись общих имён
`DiffuseColor_Texture` между машинами. Editor setup задаёт поиск материалов
`Everywhere`, поэтому вложенные asset-папки находит даже Unity с локальным
поиском по умолчанию. В FBX записаны только относительные пути к текстурам,
без машинно-зависимых `/tmp` или `/home/user` путей.

## Диагностические превью

В `Documentation/Screenshots/` есть пары «исходный FBX → prepared FBX» для
sedan, humanoid и всех трёх зданий. Это CPU/software mesh preview, а **не
Unity-скриншоты**: они не подтверждают import, текстуры, анимацию, foot-slide
или FPS. Unity-проверки остаются в списке `UNITY_REPORT.md`.

## Публичный игровой API

Сохранены существующие точки подстановки и поля/методы:

- `ModelLibrary.Has`, `ModelLibrary.Spawn`, `ModelLibrary.SpawnCharacter`;
- `CarVisual.Wheels[4]`, `Seat`, `DoorPoint`, `DriverDummy`;
- `CarControl.Profile`, `Visual`, `PlayerDriven`, `SpeedKph`;
- `Humanoid.Speed`, `Running`, `PunchTime`, `Masked`, `SetVisible`, `Punch`;
- `Game.I.*`, `JobSystem.*`, `FsbSystem.*`.

Физика остаётся в `CarControl`; колёса, driver dummy и fallback-геометрия
остаются процедурными. FBX wheel mesh удаляется и сразу отключается, чтобы не
было двойных колёс.

## Повторная генерация моделей

Исходники должны лежать в отдельной папке с именами `sedan.fbx`, `hatch.fbx`,
`character.fbx`, `bus.fbx` и т.д. Cybertruck задаётся отдельным GLB:

```bash
python tools/unity_model_pipeline.py \
  --source-dir /path/to/pristine-sources \
  --output-dir /path/to/generated-models \
  --cyber-source /path/to/cybertruck.glb
```

Pipeline использует только Blender FBX/GLTF import/export. Он не изменяет
исходники. После генерации скопируйте `.fbx` и `Textures/` в
`Assets/Resources/Models/`, затем выполните Unity import. Лицензии и авторство
см. в [CREDITS.md](CREDITS.md).

## Проверка

Подробный отчёт и фактически выполненные проверки: [UNITY_REPORT.md](UNITY_REPORT.md).
Runtime C#-скрипты успешно скомпилированы в GitHub Actions против reference
assemblies Unity **2022.3.62**. В этом sandbox Unity Editor отсутствует, поэтому
Unity import, компиляция editor-скриптов, пустая консоль, Play, скриншоты
до/после и FPS ≥40 здесь не претендуют на подтверждение.
