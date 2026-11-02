# OLAM — музыка

## Что было «грустным»

Процедурный bed `Tools/OLAM_film/generate_olam_score.py` раньше строился в **D-фригийском** ладу (маком-окраска + густой pad). В промо и на слух это звучало меланхолично.

В самих VR-сценах `BiomeDefinition.ambientLoop` был пуст — фоновой музыки почти не было; слышны были диктор (Dmitry) и, если открывали промо, — этот bed.

## Что сейчас

| Путь | Назначение |
|------|------------|
| `Tools/OLAM_film/music/OLAM_score_generated.wav` | полный bed ~160 с для промо |
| `Tools/OLAM_film/music/OLAM_score_preview_25s.mp3` | короткий превью |
| `Assets/OLAM/Audio/Music/OLAM_bgm_warm.wav` | копия для проекта |
| `Assets/OLAM/Resources/Music/OLAM_bgm_warm.wav` | runtime `Resources.Load` |

Лад: **G Mixolydian / major** (~104 BPM), мягкие щипки + светлый pad — «добрее», не party EDM.

Компонент: `Olam.Core.OlamAmbientMusic` на `OLAM_Systems` (хаб, купол, биомы, тандыр, Чаткал, Топрак).

## Пересобрать bed

```bat
python Tools\OLAM_film\generate_olam_score.py
```

В Unity: **OLAM → Audio → Install Warm Ambient Music**, затем **OLAM → Build Windows Player**.

Промо-ремикс (если нужен): `python Tools/OLAM_film/remix_vo_music_balance.py` после новой генерации.

Не подключать коммерческие треки из `Music\Видеопроекты` (OST и т.п.) — только оригинальный pipeline.
