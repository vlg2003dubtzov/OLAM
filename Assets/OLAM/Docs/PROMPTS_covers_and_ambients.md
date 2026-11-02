# OLAM — промпты концептов: плашки-заставки и ambient пространств

Стиль общий для всех: **образовательный VR Узбекистана**, кинематографичный кадр для школы и госаудитории, без киберпанка и без «нейросетевой каши».  
Формат: **16:9**, горизонтально. Текст на картинке **не писать** (титры наложим в Unity).  
Палитра: тёплый песок, лазурит/бирюза, пергамент, мягкий вечерний свет.  
Ссылка на тон: двор медресе в `UI/Covers/Concepts/Hub_MadrasaGarden_concept.jpg`.

---

## A. Плашки-заставки (covers / loading)

Нужны крупные «постеры» пространства — как нынешние `Cover_Nature`, `Cover_Tandoor`, `Cover_ToprakKala`, `Cover_Main`.  
Композиция: **один сильный герой-объект** + атмосфера края; воздух для текста снизу-слева.

### A1 — Главная / хаб (`Cover_Main`)
```
Cinematic key art for educational VR project OLAM, Uzbekistan. View through three pointed Persian arches (peshtak) of a madrasa courtyard into three worlds at once: left — golden desert with saxaul and a distant snow leopard silhouette in mountains; center — glowing clay tandoor courtyard at dusk; right — ancient mudbrick fortress Toprak-kala under Khorezm sun. Cobalt tile frames, turquoise water of a small hauz in foreground, warm late-afternoon light, soft volumetric haze, no text, no logos, photoreal concept painting, 16:9
```

### A2 — Природа / экспедиция (`Cover_Nature`)
```
Cover art for OLAM nature expedition space: teenage explorer’s POV in Chatkal foothills at blue hour, eco-scanner HUD glow faintly on a snow leopard track in snow, black saxaul and Greig’s tulips in midground, Tien Shan ridges behind, field notebook and flashlight nearby, awe and discovery mood for school VR, cinematic shallow depth of field, no text, 16:9
```

### A3 — Кухня / тандыр (`Cover_Tandoor`)
```
Cover art for OLAM tandoor kitchen lesson: open Uzbek courtyard, massive clay tandoor mouth glowing amber, baker’s cushion and non-stack flatbreads on a low dastarkhan, copper water bowl, soft smoke and warm lantern light, fruit trees beyond a mud wall, inviting hands-on learning atmosphere, photoreal cinematic, no people faces close-up (optional distant silhouette), no text, 16:9
```

### A4 — История / Топрак-кала (`Cover_ToprakKala`)
```
Cover art for OLAM Toprak-kala history space: monumental Khorezm mudbrick fortress ruins at golden hour, long fortress wall with breach, broken column, archaeological study plaque in stone niche, semi-transparent holographic reconstruction of palace halls faintly overlaid on ruins (subtle, educational not sci-fi neon), desert oasis edge and turquoise canal far away, epic but clear for schoolchildren, no text, 16:9
```

### A5 — (опционально) Купол биомов / NatureDome
```
Cover art: interior of a luminous nature dome portal hall, five pointed arches leading to Uzbekistan biomes — desert, adyrs with tulips, high mountains with juniper, tugai gallery forest with Bukhara deer, night Chatkal trail — soft godrays, botanical fresco fragments, calm museum-school mood, no text, 16:9
```

---

## B. Ambient / окружение сцен (концепты «куда ставить модели»)

Это **референсы окружения**, не UI. По ним Claude/Cursor соберут двор, пол, стены, свет; ваши Rodin-модели (барс, варан, тюльпаны, тандыр, руины) встанут **героями внутри**.

### B1 — Хаб (уже есть концепт медресе — уточнение)
```
Orthographic-friendly environment concept: Uzbek madrasa garden courtyard for VR hub, three large peshtak portals facing camera, brick paving, central hauz fountain, flower beds, fruit trees at frame edges, distant mountains, soft sun, cobalt tile accents, empty interactive arches ready for cover panels, no characters, clean readable layout for gameplay, 16:9
```

### B2 — NatureDome (вестибюль природы)
```
Environment concept: circular nature observation dome in soft daylight, sand-colored floor with subtle biome map mosaic, five portal arches arranged in a gentle arc, hanging botanical labels without readable letters, glass roof with sky, calm school museum lighting, empty center for player, no text glyphs, 16:9
```

### B3 — Biome Desert (Кызылкум)
```
Environment concept: Kyzylkum desert learning clearing, pale dunes and cracked earth, black saxaul bushes forming a semicircle stage for specimens (space left for lizard and monitor lizard models), distant heat haze and turquoise sky, soft morning light, sparse stones, clear walking ring for VR student, educational diorama feel not empty void, no text, 16:9
```

### B4 — Biome Adyr (адыры / тюльпаны)
```
Environment concept: spring adyrs of Uzbekistan, rolling foothills carpeted with Greig’s and Uzbekistan tulips and pink/yellow eremurus spikes, rocky outcrops, soft green and terracotta soil, bright but gentle sun, clear foreground patch for close-up flower models, mountains haze, lyrical school-expedition mood, no text, 16:9
```

### B5 — Biome Mountains (арча / яблоня Сиверса)
```
Environment concept: Western Tien Shan juniper belt, rocky terrace with young archa juniper and Malus sieversii apple tree spaces, mossy boulders, cool crisp air, distant snow peaks, alpine meadow edge, morning side light, readable plateau for VR interaction, no text, 16:9
```

### B6 — Biome Tugai (тугай / олень)
```
Environment concept: Amudarya tugai gallery forest clearing, turanga poplars and reeds, dappled river light, shallow water mirror, sandy bank stage for Bukhara deer model, humid atmosphere, soft fog ribbons, rich greens and silver bark, sanctuary mood for school VR, no text, 16:9
```

### B7 — ChatkalNightTrail (ночная тропа / барс)
```
Environment concept: Chatkal night trail in moonlight and cool blue hour, narrow mountain path with snow patches, animal tracks in snow leading toward a ledge, space for camera trap and snow leopard reveal, pine/juniper silhouettes, subtle flashlight pool of warm light in foreground, mysterious but safe for kids, no text, 16:9
```

### B8 — Tandoor courtyard (кухня) — ambient
```
Environment concept: traditional Uzbek tandyr courtyard for hands-on lesson, clay tandoor as center hero with working mouth, baker table with log, dastarkhan on low platform, water bowl station, firewood pile, mudbrick walls with niches, grapevine shade, late afternoon warm light, clear circulation paths around stations, lived-in not empty, no text, 16:9
```

### B9 — Toprak-kala study yard (**главный приоритет — сейчас пусто**)
```
Environment concept: Toprak-kala open-air archaeological study yard in Khorezm, NOT empty desert plane. Semi-enclosed mudbrick courtyard: long ruined wall with breach, pillar stump, reconstruction table with clay fragments, stone information stele in a tiled niche (plate for UI text later), sand-colored ground with excavation grid faintly marked, low shade canopy / reed awning, pottery sherds crates, distant fortress silhouette and oasis green line, golden hour side light, educational dig camp atmosphere, places reserved for 3D ruin pieces the student builds, readable and cozy for school VR, no floating text, no modern tents, no logos, 16:9
```

Вариант B9b (если нужен «до / после»):
```
Split environment concept for Toprak-kala: left side — weathered mudbrick ruins and dig yard; right side — soft translucent reconstruction of palace corridor and painted hall suggested in light geometry; same ground plane continuity; educational fact-vs-reconstruction mood, golden hour, no neon HUD, no text, 16:9
```

---

## C. Как присылать

Имена файлов (удобно для вставки):
- `Cover_Main_v2.jpg`, `Cover_Nature_v2.jpg`, `Cover_Tandoor_v2.jpg`, `Cover_ToprakKala_v2.jpg`
- `Ambient_Hub.jpg`, `Ambient_NatureDome.jpg`, `Ambient_Desert.jpg`, `Ambient_Adyr.jpg`, `Ambient_Mountains.jpg`, `Ambient_Tugai.jpg`, `Ambient_ChatkalNight.jpg`, `Ambient_Tandoor.jpg`, `Ambient_ToprakKala.jpg`

Складывайте в: `Assets/OLAM/UI/Covers/Concepts/`  
После присылки: Cursor повесит covers на `SpaceInfo`, ambient отдадим Claude на Dress / окружение Топрак-калы.

---

## D. Быстрый приоритет генерации

1. **Ambient_ToprakKala** (больнее всего сейчас)  
2. Cover_ToprakKala + Cover_Nature + Cover_Tandoor  
3. Ambient биомов (Desert → Adyr → Chatkal → Tugai → Mountains)  
4. Cover_Main / Ambient_Hub — если захотите обновить медресе  
