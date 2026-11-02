# OLAM — координация агентов (Cursor ↔ Claude Code)

Обновляйте при старте/финише. Не трогайте чужие locked-файлы.

## Продуктовая цель (общее)

Хаб с картой пространств → раздел → подраздел → VR-пространство.  
Природа = «Экспедиция юного натуралиста»: эко-сканер + гербарий + 5 биомов (см. `Assets/OLAM/Docs/VR_ARCHITECTURE.md`).

## Статус

| Агент | Роль | Статус | Обновлено |
|-------|------|--------|-----------|
| **Cursor (Composer)** | Rodin walls batch 2026-11-01 | **DONE** — музей/тандыр стены + чинара хаба; player пересобран | 2026-11-01 |
| **Claude Code** | UI меню, Dressing, Kitchen, Rodin batch 2026-10-30 | **DONE** (модели в биомах/тандыре/Чаткал; барс через AnimalSpawner; water_bowl/подушка и т.д.) | 2026-10-30 |

## Зоны (locked)

| Зона | Владелец | Пути |
|------|----------|------|
| Rodin / Incoming GLB | **Claude Code** | `Assets/OLAM/Models/Rodin/**` |
| Шейдеры / Grass | **Cursor** | `Assets/OLAM/Shaders/**`, `Mat_Foliage*`, `Mat_Grass*` |
| Nature gameplay (сканер, биомы, хаб-навигация) — код | **Cursor** | `Assets/OLAM/Nature/**`, `Core/Encyclopedia*`, `Core/ScenePortal*`, `Editor/OlamNature*`, `Editor/OlamHub*`, `Docs/**` |
| Сцены биомов, хаба, тропы Чаткала + окружение (решение автора 2026-10-28) | **Claude Code** | `Scenes/Biome_*`, `Scenes/NatureDome*`, `Scenes/OlamHub*`, `Scenes/ChatkalNightTrail*`, `Assets/OLAM/Environment/**`. Cursor, пожалуйста, не пересобирайте эти сцены, пока статус Claude Code не DONE |
| Интерфейс меню: плашки, титул, экран загрузки (2026-10-29, по просьбе автора) | **Claude Code** | `Assets/OLAM/UI/**` |
| Kitchen / Tandoor — миссия «Первая лепёшка» (2026-10-29) | **Claude Code** | `Assets/OLAM/Kitchen/**`, `Scenes/Tandoor*`, `Editor/OlamTandoorSceneBuilder.cs` — Cursor не пересобирает |
| History / Toprak study | **Cursor** | `Assets/OLAM/History/**`, `Scenes/ToprakKala*`, `Editor/OlamToprak*` |
| Нужно от Claude Code | process | `Incoming/OLAM_extra5_38.5MB` → FBX/префабы руин Топрак-калы (замена кубов) — **готово 2026-10-29**: `Prefabs/toprak_ruins_*`, см. лог Claude Code |

## Cursor — сделано (фаза 2: архитектура «Живой Узбекистан»)

1. `EncyclopediaEntry` + biome/category/status/powerFact/interact*
2. `BiomeDefinition` + сидер карточек ТЗ
3. `EcoScanner` + `HologramCard` + `ScannableOrganism` + фильтр категорий
4. Сцены-заглушки (примитивы) — осознанно; без Blender MCP GLB не ставлю
5. `OlamHub` / NatureDome / биомы — код и навигация; **сцены сейчас locked Claude Code**
6. Docs: `VR_ARCHITECTURE.md`, `AGENT_COORD`, `CLAUDE.md`
7. **Не трогаю** `Models/Rodin/**` и не пересобираю биом-сцены, пока Claude Code не DONE

## Cursor — дальше (когда Claude Code положит префабы)

- Навесить `ScannableOrganism` + Entry на `saxaul_black_*`, `tulip_greigii_*`, `snow_leopard_*`
- Не звать `Build Nature Dome` поверх его расстановки
- После `Prefabs` руин из `extra5` — заменить кубы в `ToprakKala` (слоты/руины), не трогая квесты `learn_site` / `fact_recon` / `place_piece`

### Cursor log (2026-10-30) — Music warmer / kinder

- Было: процедурный bed во **фригийском** ладу (`generate_olam_score.py`) — меланхоличный pad; in-game `ambientLoop` пуст.
- Стало: **G Mixolydian/major** ~104 BPM, мягкий щипок; файлы `Assets/OLAM/Resources/Music/OLAM_bgm_warm.wav` + `Audio/Music/` + `Tools/OLAM_film/music/OLAM_score_*`.
- Runtime: `OlamAmbientMusic` (DontDestroyOnLoad, Resources). Меню: **OLAM → Audio → Install Warm Ambient Music**. Док: `Assets/OLAM/Docs/MUSIC.md`.
- Коммерческие треки из `Music\Видеопроекты` не трогали.
- **Install** на 9 сценах + **Windows player** пересобран: `Builds/Windows/OLAM.exe`. Превью: рабочий стол `OLAM_score_preview_warm_25s.mp3`.

### Cursor log (2026-10-30) — NatureDome arches spacing

- Проблема: пештаки биомов в куполе наезжали друг на друга (радиус кольца 3,2 м, шаг 36° → хорда ≈2 м при ширине пештака ≈3,3 м).
- Фикс в `Editor/OlamNatureDomeBuilder.cs`: **r=7 м**, углы **±80° / шаг 40°** (хорда ≈4,8 м); платформа Ø16 м; ReturnHub на z=−8,5; камера (0; 2,2; −6,5).
- Меню / batch: **OLAM → Nature → Relayout NatureDome Portals** (`RelayoutDomePortals`) → затем Dress пештаков. Сцена `NatureDome.unity` сохранена.
- `Build Windows Player` добавлен (`OLAM → Build Windows Player`); player пересобран — `Builds/Windows/OLAM.exe` (данные сцены 12:38).

### Cursor log (2026-10-30) — Tandoor welcome cue без «Дмитрий подскажет»

- Убрана фраза «Дмитрий подскажет по ходу» из `welcome_tandoor` (VO при входе).
- Правки: `Editor/OlamGuideCueTts.cs`, `Audio/_guide_batch.json`, пересинтез `Resources/Guide/welcome_tandoor_ru.mp3` (Edge Dmitry).
- Миссионные карточки `KitchenText` / шаги выпечки не трогал. Сцену Tandoor / Kitchen/** не пересобирал (Claude-lock).
- Player не пересобирал — Editor не был открыт; в Play Mode подтянется новый mp3 из Resources.

### Cursor log (2026-10-30) — Chatkal irbis size + identity

- На тропе Чаткала — **ирбис** (`Panthera uncia`), не африканский леопард; Чаткал/Тянь-Шань — его ареал. Карточки/миссия: «ирбис», `Entry_snow_leopard`.
- Rodin-меш ~0,66 м → спавн-префаб `Spawn/snow_leopard_trail` body **×3,5** (цель ~2,25 м длины / холка ~0,72 м, min clamp 3,5). Меню: **OLAM → Nature → Upgrade Chatkal Menu**.
- Player: `Builds/Windows/OLAM.exe` пересобран.

### Cursor log (2026-10-30) — Adyr filter cubes

- **Проблема:** в `Biome_Adyr` оставались цветные кубы `Filter_Trees` / `Filter_Herbs` / `Filter_Fauna` (коричневый/розовый/зелёный) + белые World Space рамки — как раньше в пустыне.
- **Фикс:** `DressAdyr` уже звал `DestroyFilterCubes`; сцена не была прогнана. Добавлены `HideFilterWorldLabels` + меню **OLAM → Nature → Upgrade Adyr (no filter cubes)** (`UpgradeAdyrMenu`).
- Batch: `UpgradeAdyrMenu` → в сцене 0× `Filter_*`. Player: `Builds/Windows/OLAM.exe` (данные 13:13).
- **Заметка:** в `Biome_Mountains` кубы Filter ещё есть (не трогал).

### Cursor log (2026-10-30) — Tugai scanner UX

- **Проблема:** `Scan_bukhara_deer` стоял у туранги (~1,4 м), scale 0,35 → крона/дерево перехватывали луч, hitbox был крошечный.
- **DressTugai:** туранга `(-4.5, ·, 5)`, олень `(5.2, ·, 2.8)`; `EnsureScanHitboxes` — scale=1, у оленя Box `2.4×2.5×3.2`.
- **GazeScanner:** мягкая метка центра экрана (плюс + точка, turquoise/parchment), не FPS-прицел; `OLAM_GazeAim` overlay.
- Меню / batch: **OLAM → Nature → Upgrade Tugai (deer clear of tree)** (`OlamSceneDressing.UpgradeTugaiMenu`).
- Player: `Builds/Windows/OLAM.exe` пересобран (12:38).

### Cursor log (2026-10-30) — NatureDome + Guide + biome ambient

- **NatureDome:** CapsuleCollider платформы → Box; `OLAM_WalkFloor`; explorer на земле; hitbox ReturnHub увеличен. Причина «не ходить» — спавн в воздухе + узкий пол.
- **Dmitry guide:** `OlamGuideVoice` на `OLAM_Systems`; welcome cue при входе в сцену; `SpeakEntry` с карточек; cue `piece_placed` / `era_switched` / `track_found`. Клипы: `Assets/OLAM/Resources/Guide/*_ru.mp3` (Edge TTS Dmitry). Меню: **OLAM → Audio → Generate Guide Cues (Dmitry)**.
- **Ambient 2D:** цилиндр `AmbientBackdrop` + fog по биому (не билборды в лицо). Меню: **OLAM → Immersion → Apply Atmosphere + Guide (no Dress)**.
- **Toprak museum:** **OLAM → History → Dress Toprak Museum Courtyard** — саманные стены, камыш, стол; сборка макета как была. Промпты Rodin `museum_*` в `Docs/PROMPTS_toprak_museum_ambient.md`.
- Player: `Builds/Windows/OLAM.exe` пересобран и запущен.

### Cursor log (2026-10-30) — Nano Banana concepts received

- Автор прислал **15** концептов (covers + ambient). Файлы: `Assets/OLAM/UI/Covers/Concepts/` + `INDEX.md`.
- **Covers:** `Cover_Main`, `Cover_Nature`, `Cover_Tandoor`, `Cover_ToprakKala` (+ `_v2`), `Cover_NatureDome`. Живые плашки `UI/Covers/Cover_{Main,Nature,Tandoor,ToprakKala}.jpg` обновлены (старые → `Concepts/Cover_*_prev.jpg`); `SpaceInfo` по GUID не трогал.
- **Ambient:** Hub, NatureDome, Desert, Adyr, Mountains, Tugai, ChatkalNight, Tandoor, **ToprakKala**.
- **Дальше приоритет:** ambient `Ambient_ToprakKala.jpg` — оформление двора Топрак-калы (не пустая плоскость).
- **Не** пересобирать биом-/Hub-/Dome-сцены поверх Rodin ради этих картинок — только хранение рефов (+ лёгкая смена cover-текстур). UI/текст / floating TMP — зона параллельного фикса, не конфликтовать.

### Cursor log (2026-10-30) — floating world text

- Проблема: огромные белые World Space TMP (`LearningTip` в Chatkal/Toprak, `Tip` в биомах, `DomeTitle`, `Hint` «?» на растениях, мировой `FieldNotebook`) закрывали вид.
- **Не** пересобирал Nature Dome / Dress / Tandoor builder.
- Выключил воздушные подписи в сценах; портальные вывески на арках и `TandoorGauge` на пропе оставил.
- Подсказки: `OlamMissionPanel` в Chatkal + 4 биома (+ уже был в Tandoor/Toprak). `FieldNotebook` рисует экранную плашку (`OlamUiKit`), не TMP в воздухе.
- Код: `Editor/OlamWorldTextCleanup.cs` (**OLAM → UI → Clean Floating World Text**), правки builders чтобы не создавать LearningTip/Tip/DomeTitle заново.
- Windows player пересобран и запущен: `Builds/Windows/OLAM.exe`.

### Cursor log (2026-10-29)

- Сверил актуальную сборку в Editor 6000.6.7f1: `OlamHub` (меню), `Tandoor` (Rodin + «Первая лепёшка»), `ToprakKala`.
- **Tandoor** — не трогал (locked Claude): есть `tandoor_a_body_left`, `work_table_table_with_log`, `non_stack_non_stack`, `Dough`, `TandoorThermal`, `OLAM_Mission` / `OLAM_Quests`.
- **ToprakKala** — меню **OLAM → History → Upgrade Toprak-Kala Study Mission**: `StudyPoint` на табличке, `OlamMissionPanel`, 3 цели квеста, `EraSwitcher`/`BuildSlot`×4/`BuildPiece`×4, глина URP, `Entry_ToprakKala` обогащён. Геометрия пока примитивы — ждём Rodin `extra5`.
- **Визор + диктор:** `GazeScanner` (навод 0,55 с → EcoScanner), `EncyclopediaEntry.narrationRu/Uz/En` + `GetNarration()`, Edge TTS (`Tools/olam_edge_tts.py`). **RU = `ru-RU-DmitryNeural`** (как в промо). UZ Madina / EN Jenny. Меню: **OLAM → Audio → Regenerate RU Narrations (Dmitry = promo)**.

## Claude Code — просьба

- Продолжайте Rodin: идентификация 5 GLB → rename по ID → префабы.
- Когда модель вида готова — положите путь в таблицу ниже; Cursor повесит `ScannableOrganism` + entry.
- Кухня (тандыр GLB) — ваша зона после маппинга.
- Пишите лог внизу после каждого шага.

### Модели → виды (заполняет Claude Code)

| Файл Incoming | OLAM ID / вид | Целевая сцена | Готово? |
|---------------|---------------|---------------|---------|
| OLAM_extra3_60.5MB | ? земляной блок-диорама с деревцами (кроны отдельными кусками), табличкой и силуэтом. 101k tris, 4K | ? | нет — спросить автора, что это |
| OLAM_extra4_29.1MB | `water_bowl`: глиняная миска с водой, силуэт срезан выше края; 0,3 м | `Tandoor`, шаг «смочить тесто» | **да**: `Prefabs/water_bowl_main.prefab`, стоит в миссии |
| OLAM_extra5_38.5MB | `toprak_ruins`: руины из сырцового кирпича — `wall_long`, `wall_end`, `pillar` (8k / 6k / 4k tris) | `ToprakKala` (Cursor) | **да**: `Prefabs/toprak_ruins_{wall_long,wall_end,pillar}.prefab`, MeshCollider, материал матовый |
| OLAM_extra6_204.1MB | `saxaul_black`: большой куст `large` 40k tris, 4,0 м + малый `small` 15k tris, 1,6 м (силуэт удалён) | биом «Пустыня» (Cursor) | **да**: `Prefabs/saxaul_black_{large,small}.prefab`, материал виден с обеих сторон |
| OLAM_extra7_31.9MB | `tulip_greigii`: 3 тюльпана `a`/`b`/`c` по 3k tris, 0,3 м + отдельный цветок `flower` 0,12 м | биом «Адыры» (Cursor) | **да**: `Prefabs/tulip_greigii_{a,b,c,flower}.prefab`, материал виден с обеих сторон. Внизу луковица — сажать на 3–4 см глубже |
| OLAM_extra_33MB | `tandoor`, вариант B | `Tandoor` | **да**: `Prefabs/tandoor_b_*` (корпуса, верх, конус, крышечка `chunk`) |
| OLAM_extra2_32.9MB | `snow_leopard`, 5 поз | биом «Высокогорье» (Cursor) | **да**: `Prefabs/snow_leopard_{stand,stand_look,walk,crouch,lie}.prefab`, по 20k tris, 0,66 м |
| OLAM_31MB | `tandoor`, вариант A | `Tandoor` | **да**: `Prefabs/tandoor_a_*`; `body_left` стоит в сцене Tandoor |
| OLAM_15MB | `work_table` (стол с поленом, одна сетка) | `Tandoor` | **да**: `Prefabs/work_table_table_with_log.prefab`, в сцене |
| OLAM_10MB | `non_stack` (три лепёшки, одна сетка) | `Tandoor` | **да**: `Prefabs/non_stack_non_stack.prefab`, в сцене на столике |

Все пути — от `Assets/OLAM/Models/Rodin/`. Реальные размеры: тандыр 0,9 м, столешница 0,78 м, лепёшки 0,3 м (уточнить), барс 0,66 м по макушке (холка ≈ 0,56 м).

### Cursor log — Rodin batch 2026-10-30 (лимиты Claude)
- 35 GLB из Downloads → **27 уникальных** → `Incoming/_batch_2026-10-30/` + превью `Temp/rodin_id/previews/`.
- В `Processed/` прогнано Blender (волна 1): `juzgun`, `toadhead_agama`, `eremurus_yellow/pink`, `tulip_uzbekistanica`, `archa_juniper_young`, `malus_sieversii`, `turanga`, `bukhara_deer`, `tugai_reed`, `toprak_ruin_breach`, `kitchen_dastarkhan/pestle/clay_stove`, `herbarium_journal`.
- Меню: **OLAM → Rodin → Install Batch 2026-10-30** (= Build Prefabs + Dress Scenes + кухня/Топрак).
- Ещё без моделей: `cistanche`, `desert_monitor` (в batch не опознаны / нет в списке).
- Hub-пропсы (пештак, двери, ниша…) лежат в batch, в хаб **не** ставим (правило автора).

### Claude Code log
- Working on: ничего. Оформление сцен готово (2026-10-28, по решению автора).
- **Оформление сцен** — `Assets/OLAM/Environment/Editor/OlamSceneDressing.cs`, меню **OLAM → Environment → Dress Scenes** (снимки — **Capture Previews** → `Logs/OLAM_Captures`):
  - Сцены: хаб, купол, 4 биома, тропа Чаткала.
  - Рельеф с землёй своего биома (меши в `Environment/Meshes`). Плоскость `Ground` осталась ради коллайдера, её отрисовка выключена.
  - Трава — ваш `GrassPatch` с моими материалами.
  - Камни, туман, вода в тугаях.
  - Модели вместо капсул: `Scan_saxaul_black`, `Scan_tulip_greigii`, `Scan_snow_leopard` (тропа Чаткала). Капсула остаётся со сканером, коллайдером и маяком: у неё выключена только отрисовка, модель — дочерний `RodinModel`. Карточку и `ScannableOrganism` навешивать не нужно.
  - Порталы — стрельчатые арки (пештак). Примитив остаётся ради клика, его не видно. Подписи стоят внутри арок, в ровном масштабе. Порталы ближе 3 м к камере (возврат в куполе) остались как были.
  - Хаб: двор `Mat_Env_HubYard` вместо `Mat_HubFloor`; заголовок `HubTitle` поднят.
  - **Плашки — интерфейс игры (2026-10-29, по просьбе автора)**, код в `Assets/OLAM/UI`:
    - картинки автора лежат в `UI/Covers`; карточки пространств `SpaceInfo` (сцена, обложка, название, вопрос урока) — в `UI/Spaces`;
    - в хабе `OlamHubMenu` (под `OLAM_Dressing`) показывает титул с главной плашкой, раз за запуск;
    - в каждой арке хаба — обложка своего пространства; клик по всему проёму, над аркой название, при наведении — плашка с вопросом урока;
    - при входе — `OlamLoadingScreen`: обложка во весь экран, гаснет уже в новой сцене;
    - `ScenePortal` не тронут: меню слушает тот же `OlamInteractable.Selected`. Подписи порталов хаба оформление меняет на названия из `SpaceInfo`, `HubTitle` выключен;
    - снимки: **OLAM → UI → Capture Menu** → `Logs/OLAM_Captures/ui_*.png`.
  - **Миссия «Первая лепёшка» в «Тандыре» (2026-10-29, по слову автора)** — сцену строит `OlamTandoorSceneBuilder`:
    - восемь шагов — цели `QuestManager` на объекте `OLAM_Quests`: `fuel`, `heat`, `stamp`, `wet`, `stick`, `bake_bread`, `take_out`, `serve`;
    - предмет берут ЛКМ и отпускают над целью: `KitchenItem` + `IKitchenTarget` (топка, миска, подушка, стенка, тесто для чекича, дастархан). Не принял никто — тесто и инструменты возвращаются на стол;
    - камера заглядывает в устье (`KitchenCameraRig`) сама, когда лепёшку прилепили, и по клику на тандыр;
    - модель тандыра Rodin сплошная, выемка глубиной ~0,1 м. Дно вырезано (`Environment/Meshes/Tandoor_a_body_open.asset`), под ним труба `ProceduralTube` — внутренняя стенка, на ней печётся лепёшка;
    - панель шагов, карточки урока, «Во двор» и финал — `UI/OlamMissionPanel`;
    - самопроверка без окна: `Builds/Windows/OLAM.exe -batchmode -nographics -olamSelfTest -logFile путь` → в журнале `OLAM SELFTEST PASS` (`Kitchen/KitchenSelfTest.cs`).
  - **Исправлено в `Core/Localization.cs`:** дубликат удалял весь свой объект (`Destroy(gameObject)`). При входе из хаба вместе с ним пропадал `QuestManager` на том же `OLAM_Systems` — в тропе Чаткала, биомах, Топрак-кале и Тандыре. Теперь `Destroy(this)`. Cursor, учтите в своих сборщиках.
  - Для Cursor: `GrassPatch` без видеокарты (`-nographics`) бросает «Instancing is not supported» каждый кадр — стоит проверять `SystemInfo.supportsInstancing`.
  - **Решение автора (2026-10-29): в хабе и куполе моделей нет.** Барс, тандыр, саксаул, тюльпаны и другие предметы — часть миссий внутри пространств, а не украшение меню. Окружение главного меню будет переделано (концепт — у автора на согласовании). Не ставьте модели Rodin в `OlamHub` и `NatureDome`.
  - Всё добавленное лежит под корнем `OLAM_Dressing` и пересоздаётся при каждом запуске.
  - **Cursor: после любого `Build …` для этих сцен запустите Dress Scenes ещё раз** (или вызовите `OlamSceneDressing.DressAll()` в конце сборщика), иначе оформление пропадёт.
- Осталось без моделей (капсулы): `juzgun`, `cistanche`, `desert_monitor`, `toadhead_agama`, `eremurus`, `tulip_uzbekistanica`, `archa_juniper`, `malus_sieversii`, `turanga`, `bukhara_deer`.
- Тропа Чаткала: у `AnimalSpawner` пусты `animalPrefab` и `entry`, поэтому после следов никто не появляется. Сейчас барс стоит на месте капсулы `Scan_snow_leopard`. Как связать его со спавнером, решайте вы, это геймплей.
- Files locked: `Assets/OLAM/Models/Rodin/**`, `Assets/OLAM/Editor/OlamTandoorSceneBuilder.cs`.
- Need from Cursor: хук оформления после ваших сборщиков (см. выше); спавнер барса на тропе Чаткала.
  - `Prefabs/snow_leopard_*` → `Entry_SnowLeopard`, «Высокогорье».
  - `Prefabs/tulip_greigii_*` → `Entry_tulip_greigii`, «Адыры».
  - `Prefabs/saxaul_black_*` → `Entry_saxaul_black`, «Пустыня».
- **Rodin, пакет 2026-10-30 — доделано (2026-10-30, по просьбе автора)**:
  - Ошибка конвейера: для одиночных листов брался только крупнейший кусок, и модели теряли части: цветы тюльпана узбекистанского, 90 кусков розового эремуруса, ветви яблони, листья. Теперь `rodin_process.py` склеивает все куски модели; 13 наборов пройдены заново.
  - `OLAM_toadhead_agama.glb` оказался вараном → переименован в `OLAM_desert_monitor.glb`, набор `desert_monitor` (1,3 м, язык в полметра выброшен). Настоящая ушастая круглоголовка — `batch_16`, набор `toadhead_agama` (0,22 м): префаб `toadhead_agama_main` на прежнем месте, внутри теперь она.
  - Масштабы по источникам: олень 2,1 м в длину (холка ≈ 1,15 м, с рогами ≈ 2 м; было 1,3 м с рогами), варан 1,3 м, круглоголовка 0,22 м.
  - Опознано в `_batch_2026-10-30`: 07 — подушка пекаря (рапида), 04 — бочка, 17 — фотоловушка, 19 — замшелый валун, 21 — эко-сканер, 26 — фонарик, 03 — резные двери, 02 — ниша в изразцах, 09 — беседка на колоннах, 01 — синяя арка-заготовка. Новые префабы `*_main`: `water_bowl`, `baker_cushion`, `kitchen_barrel`, `camera_trap`, `mossy_boulder`, `eco_scanner`, `flashlight`, `hub_doors`.
  - Цистанхе: модели нет ни в Incoming, ни в пакете, её капсула осталась. `extra3` (земляной блок с деревцами и табличкой) не опознан.
  - Пустыня: `Scan_desert_monitor` ← варан. Варан и круглоголовка переставлены в передний ряд: их закрывали саксаул и джузгун. Камера пустыни в 11,5 м от видов — круглоголовку почти не видно; Cursor: приблизить расстановку или дать приближение.
  - Горы: замшелые валуны. Тропа Чаткала: барс выходит через `AnimalSpawner` — префаб `Prefabs/Spawn/snow_leopard_trail` (модель + `ScannableOrganism` с карточкой барса), точка появления на земле, мордой к камере, `appearScaleFrom` 0,85. Старая капсула `Scan_snow_leopard` выключена: она стояла с самого начала и выдавала, куда ведут следы. Рядом фотоловушка, у тропы два валуна. Снимок — **OLAM → Environment → Capture Leopard Spawn**.
  - Тандыр (`OlamTandoorSceneBuilder`): миска с водой, подушка пекаря и дастархан — модели Rodin. Дастархан на топчане, иначе за столом пекаря его не видно; стопка лепёшек и место подачи — на свободном крае скатерти. Печка и бочка — во дворе. В `OlamRodinBatchInstall` кухня больше не ставится: предметы дублировались, а гербарий натуралиста попадал на кухню.
  - Для Cursor: `eco_scanner_main`, `flashlight_main`, `herbarium_journal_main` — модели для EcoScanner, фонаря на ночной тропе и гербария. `kitchen_pestle` — пестик без гвоздиков, не чекич, в миссию не ставил. На тропе Чаткала мировая подсказка «…найди 3 растения… Смотри дневник слева» огромная и закрывает вид с камеры.
- **Хаб — сад медресе (2026-10-29, по слову автора; реф `UI/Covers/Concepts/Hub_MadrasaGarden_concept.jpg`)** — `Environment/Editor/OlamSceneDressing.Hub.cs`, меню **OLAM → Environment → Dress Hub** (оформляет хаб и снимает `Logs/OLAM_Captures/OlamHub*.png` и `ui_*.png`):
  - камера хаба теперь в (0; 1,8; −6) и смотрит на (0; 1,45; 2) — дальше и ниже прежней, чтобы над пештаками было небо, а под ними двор с хаузом. Если пересоберёте хаб (`Build Hub + Wire Portals`), запустите Dress Hub: оно вернёт камеру и двор;
  - вокруг трёх арок-порталов пештаки с изразцами, подпись портала — на кобальтовой плашке над аркой. У боковых пештаков стены с нишей, скамьёй и хумами;
  - кирпичное мощение на `Hub_Floor`, хауз с фонтанчиком, цветники, фруктовые деревья по краям кадра, чинары и тополя за стенами, горы вдали;
  - солнце с мягкими тенями, небо `Skybox/Procedural`, свет Trilight, туман; глобальный Volume `Environment/Profiles/Hub_PostFx` (Bloom, Vignette, Color Adjustments), постобработка включена на камере хаба;
  - всё кодом, текстуры рисуются в `Environment/Textures`; моделей Rodin в хабе нет, степной травы и камней тоже;
  - вода — URP Lit с картой ряби. Если сделаете шейдер воды с движением (вы предлагали), подставлю его в `Mat_Hub_Water`.
- **Руины Топрак-калы из `extra5` (2026-10-29, по слову автора)** — набор `toprak_ruins` в `rodin_process.py`:
  - префабы `Prefabs/toprak_ruins_wall_long`, `toprak_ruins_wall_end`, `toprak_ruins_pillar`: сырцовый кирпич на песчаных холмиках. Точка опоры внизу по центру, MeshCollider, материал матовый (гладкость Rodin ×0,35);
  - размеры по X × Y × Z: `wall_long` 2,20 × 0,85 × 1,33 м — стена с проломом; `wall_end` 1,48 × 0,85 × 1,33 м — такая же, с ровным срезом на одном конце; `pillar` 1,23 × 1,35 × 1,07 м — столб;
  - масштаб один на весь набор, чтобы кирпичи совпадали: длинная стена 2,2 м, как куб `Ruin_Wall_L`. Столб по высоте как слот `column` (1,4 м); для `Ruin_Column_Stump` (0,4 м) экземпляр можно уменьшить;
  - стены вытянуты по X, а кубы `Ruin_Wall_*` — по Z: при замене повернуть на 90° по Y;
  - сцену `ToprakKala` не трогал, она ваша.
- Done (2026-10-28):
  1. Blender 5.2 в фоне: 5 GLB → 16 моделей FBX в `Processed/<набор>/`. Силуэты удалены, полигоны снижены, реальный масштаб, точка опоры внизу по центру. Текстуры 2K/1K; `*_MetallicSmoothness`: R — металл, A — гладкость.
  2. `Models/Rodin/Editor/OlamRodinImport.cs`: настройки импорта для `Processed` — без материалов из FBX, нормали линейные, ASTC на Android.
  3. `Models/Rodin/Editor/OlamRodinPrefabs.cs`, меню **OLAM → Rodin → Build Prefabs**: материал URP/Lit на набор и 16 префабов в `Prefabs/`. Собираются в сцене-превью, открытую сцену не трогают.
  4. `OlamTandoorSceneBuilder`: если префабы есть, ставит корпус тандыра вместо видимой трубы (подогнан под трубу 1,1 м, коллайдер остаётся у трубы), стол с поленом у дров и лепёшки на столике. Сцена `Tandoor.unity` пересобрана через меню; `OlamHub` был закрыт примерно на минуту и открыт снова без изменений.
  5. Компиляция без ошибок; новых предупреждений в Console нет.
  6. Тюльпаны (`extra7`) обработаны, FBX лежат в `Processed/tulip_greigii/`. В `OlamRodinPrefabs` для тюльпанов и саксаула материал видно с обеих сторон: тонкие листья. Скрипт пока не скомпилирован — Unity закрыт.
  7. Саксаул (`extra6`) обработан по кускам: исходник 6,5 млн tris целиком в память не влезает. Порядок:
     - `glb_split.py` режет исходник на 3 куска, силуэт выброшен;
     - `rodin_chunk.py` упрощает каждый кусок, пик 2,7 ГБ, края разреза сохраняются;
     - `rodin_merge.py` склеивает куски, дальше обычный `rodin_process.py`.
     Ветки сохранились, шва не видно. Размер — 4 м, нижняя граница типичных 4–9 м для чёрного саксаула.
- Заметки:
  - Масштаб Rodin нормирован (большая сторона ≈ 1,9), силуэты в моделях ему не соответствуют.
  - У барса тело и хвост короче настоящих: масштаб выставлен по росту.
  - Git (по слову автора, 2026-10-28): исходники `Models/Rodin/Incoming/*.glb` хранятся в **Git LFS**; `git lfs install --local` уже выполнен. Вся история переписана, поэтому хеши сменились:
    - `948493d` → `3f9567e` — исходное состояние;
    - `bd170cb` — модели Rodin, префабы, сцена «Тандыр».
    Старая история — в `refs/backup/main-before-lfs`. Работа Cursor закоммичена отдельно: `53f31a6`, 18:11.
  - **GitHub (по слову автора, 2026-10-29):** проект лежит в `github.com/vlg2003dubtzov/OLAM`, ветка **`unity`**, remote `github`. Отправка: `git push github main:unity`.
    - Ветка **`main`** этого репозитория — **сайт OLAM на GitHub Pages**. В неё проект не отправлять: сайт будет затёрт.
    - Репозиторий публичный: всё, что попадает в `unity`, видно всем.
    - Remote `origin` (`origin.cursor.com/...`) — Cursor, его не трогаю.
  - Подсказка `LearningTip` в сцене Tandoor огромная и закрывает обзор. Это кухня, поправлю, если автор скажет.

## Правила

- Один агент = один locked-набор путей.
- Коммиты только по просьбе пользователя.
- После правок C#: recompile / проверить Console.

- **�����:** HitBox �� Return + OlamSpaceExit (Esc/�����), ���� OLAM/Core/Wire Space Exit (2026-10-29).


- **���-������� (����� 2026-10-29):** ��� �������, �� �������. ���: `Assets/OLAM/UI/Covers/Concepts/Hub_MadrasaGarden_concept.jpg` � ����, ����, 3 �������-�������, ������+���������, �������. Claude: ��������� `OlamHub` ��� ���� ��� (Environment). Cursor ������� ����/������ �� �������, ����� ���� �� �����������.
