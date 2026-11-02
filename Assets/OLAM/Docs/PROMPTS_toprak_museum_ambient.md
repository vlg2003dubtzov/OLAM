# Топрак-кала — ambient «музей / зал реконструкции»

Идея: не пустая пустыня, а **открытый музейный двор / павильон раскопок**, где ученик собирает макет крепости.

В Editor: **OLAM → History → Dress Toprak Museum Courtyard** — саманные стены, камышовый навес, стол сборки, Ambient_ToprakKala цилиндр (пока без Rodin `museum_*`).

## Промпты Nano Banana (16:9, без текста)

### Ambient_ToprakMuseum_hall.jpg
```
Open-air archaeological museum pavilion in Khorezm, Uzbekistan: sand-colored adobe walls with niches, reed shade roof, display tables with clay shards, long mudbrick ruin wall and pillar in courtyard, empty central table for assembling a fortress model, warm golden hour, educational school VR mood, no text, no logos, 16:9
```

### Ambient_ToprakMuseum_interior.jpg
```
Semi-enclosed museum room for Toprak-kala: glass case silhouettes, mudbrick sample wall, reconstruction table with wooden base for model pieces, soft museum lights, cobalt tile strip, desert light through arched window, no people, no text, 16:9
```

### Rodin (если шлёте GLB)
- `museum_wall_niche` — стена 3 м с нишей и полочкой  
- `museum_vitrine_table` — стол витрины  
- `reed_pavilion_roof` — камышовый навес  

Сборка макета: оставить текущие `BuildSlot` / `BuildPiece` / `toprak_ruins_*`.
