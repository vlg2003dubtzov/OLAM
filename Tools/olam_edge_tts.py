#!/usr/bin/env python3
"""OLAM Edge TTS — синтез диктора для EncyclopediaEntry.

Примеры:
  python Tools/olam_edge_tts.py --list-voices
  python Tools/olam_edge_tts.py --text "Саксаул держит пески." --lang ru --out Assets/OLAM/Audio/Narration/test_ru.wav
  python Tools/olam_edge_tts.py --batch Assets/OLAM/Audio/Narration/_batch.json
"""
from __future__ import annotations

import argparse
import asyncio
import json
import sys
from pathlib import Path

try:
    import edge_tts
except ImportError:
    print("ERROR: pip install edge-tts", file=sys.stderr)
    sys.exit(2)

# Как в промо-ролике: русский диктор — Dmitry (тот же мужской голос)
VOICES = {
    "ru": "ru-RU-DmitryNeural",
    "en": "en-US-JennyNeural",
    "uz": "uz-UZ-MadinaNeural",
}


async def list_voices(filter_prefix: str | None = None) -> None:
    voices = await edge_tts.list_voices()
    for v in sorted(voices, key=lambda x: x["ShortName"]):
        loc = v.get("Locale", "")
        if filter_prefix and not loc.lower().startswith(filter_prefix.lower()):
            if filter_prefix.lower() not in v.get("FriendlyName", "").lower():
                continue
        print(f"{v['ShortName']}\t{loc}\t{v.get('Gender')}")


async def synth(text: str, lang: str, out: Path, voice: str | None = None, retries: int = 3) -> bool:
    text = (text or "").strip()
    # Edge спотыкается на эмодзи и слишком длинных строках
    text = "".join(ch for ch in text if ord(ch) < 0x1F000)
    for ch in ("🔴", "🟢", "🌍", "⚡"):
        text = text.replace(ch, "")
    text = " ".join(text.split())
    if len(text) > 450:
        text = text[:447].rsplit(" ", 1)[0] + "…"
    if not text:
        print(f"SKIP empty text → {out}", file=sys.stderr)
        return False
    voice = voice or VOICES.get(lang)
    if not voice:
        print(f"ERROR: unknown lang {lang}", file=sys.stderr)
        return False
    out.parent.mkdir(parents=True, exist_ok=True)
    target = out
    if target.suffix.lower() == ".wav":
        target = target.with_suffix(".mp3")
    last_err: Exception | None = None
    for attempt in range(1, retries + 1):
        try:
            communicate = edge_tts.Communicate(text, voice)
            await communicate.save(str(target))
            print(f"OK {lang} {voice} → {target}")
            return True
        except Exception as e:  # noqa: BLE001 — сеть Edge нестабильна
            last_err = e
            print(f"RETRY {attempt}/{retries} {lang} {out.name}: {e}", file=sys.stderr)
            await asyncio.sleep(1.5 * attempt)
    print(f"FAIL {lang} → {out}: {last_err}", file=sys.stderr)
    return False


async def batch(path: Path, skip_uz: bool, force: bool = False, only_lang: str | None = None) -> None:
    data = json.loads(path.read_text(encoding="utf-8"))
    items = data if isinstance(data, list) else data.get("items", [])
    ok = fail = 0
    for item in items:
        lang = item["lang"]
        if skip_uz and lang == "uz":
            print(f"SKIP uz {item.get('id')}")
            continue
        if only_lang and lang != only_lang:
            continue
        target = Path(item["out"])
        if target.suffix.lower() == ".wav":
            target = target.with_suffix(".mp3")
        if not force and target.exists() and target.stat().st_size > 500:
            print(f"EXISTS {lang} → {target}")
            ok += 1
            continue
        if force and target.exists():
            try:
                target.unlink()
            except OSError:
                pass
        if await synth(item["text"], lang, Path(item["out"]), item.get("voice")):
            ok += 1
        else:
            fail += 1
        await asyncio.sleep(0.35)
    print(f"BATCH done ok={ok} fail={fail}")
    if fail and ok == 0:
        sys.exit(1)


def main() -> None:
    p = argparse.ArgumentParser(description="OLAM Edge TTS")
    p.add_argument("--list-voices", action="store_true")
    p.add_argument("--filter", default=None, help="Locale prefix for --list-voices")
    p.add_argument("--text")
    p.add_argument("--lang", choices=("ru", "uz", "en"), default="ru")
    p.add_argument("--out", type=Path)
    p.add_argument("--voice")
    p.add_argument("--batch", type=Path)
    p.add_argument("--skip-uz", action="store_true")
    p.add_argument("--force", action="store_true", help="Перезаписать существующие файлы")
    p.add_argument("--only-lang", choices=("ru", "uz", "en"), default=None)
    args = p.parse_args()

    if args.list_voices:
        asyncio.run(list_voices(args.filter))
        return
    if args.batch:
        asyncio.run(batch(args.batch, args.skip_uz, force=args.force, only_lang=args.only_lang))
        return
    if args.text and args.out:
        asyncio.run(synth(args.text, args.lang, args.out, args.voice))
        return
    p.print_help()
    sys.exit(1)


if __name__ == "__main__":
    main()
