#!/usr/bin/env python3
"""Convert Poly Haven 4K packs → Unity 2K JPG/PNG (albedo, normal, rough)."""
from __future__ import annotations

from pathlib import Path

import Imath
import numpy as np
import OpenEXR
from PIL import Image

ROOT = Path(r"C:\Users\akopy\Projects\UnityGame")
SRC = ROOT / "Incoming" / "Textures"
DST = ROOT / "Assets" / "OLAM" / "Environment" / "Textures" / "PolyHaven"
DST.mkdir(parents=True, exist_ok=True)

SETS = {
    "sand_02": "sand_02",
    "rocks_ground_02": "rocks_ground_02",
    "dry_ground_rocks": "dry_ground_rocks",
    "forest_ground_05": "forest_ground_05",
    "grass_ground": "grass_ground",
    "bark_brown_02": "bark_brown_02",
    "forest_leaves_03": "forest_leaves_03",
    "plaster_brick_01": "plaster_brick_01",
    "patterned_clay_plaster": "patterned_clay_plaster",
}

SIZE = 2048


def find_tex(folder: Path, *needles: str) -> Path | None:
    tex = folder / "textures"
    if not tex.is_dir():
        return None
    files = list(tex.iterdir())
    for n in needles:
        for f in files:
            if n in f.name.lower():
                return f
    return None


def resize_rgb_jpg(src: Path, dst: Path) -> None:
    im = Image.open(src).convert("RGB")
    im = im.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    im.save(dst, "JPEG", quality=90, optimize=True)
    print(f"  albedo {dst.name} {dst.stat().st_size // 1024}KB")


def resize_gray_jpg(src: Path, dst: Path) -> None:
    im = Image.open(src).convert("L")
    im = im.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    im.save(dst, "JPEG", quality=90, optimize=True)
    print(f"  rough  {dst.name} {dst.stat().st_size // 1024}KB")


def exr_to_normal_png(src: Path, dst: Path) -> None:
    exr = OpenEXR.InputFile(str(src))
    dw = exr.header()["dataWindow"]
    w = dw.max.x - dw.min.x + 1
    h = dw.max.y - dw.min.y + 1
    pt = Imath.PixelType(Imath.PixelType.FLOAT)
    channels = exr.header()["channels"].keys()
    names = []
    for cand in (("R", "G", "B"), ("X", "Y", "Z"), ("r", "g", "b")):
        if all(c in channels for c in cand):
            names = list(cand)
            break
    if not names:
        names = list(channels)[:3]
    planes = [
        np.frombuffer(exr.channel(c, pt), dtype=np.float32).reshape(h, w) for c in names
    ]
    while len(planes) < 3:
        planes.append(planes[-1])
    rgb = np.stack(planes[:3], axis=-1)
    if rgb.min() < -0.05:
        rgb = rgb * 0.5 + 0.5
    rgb = np.clip(rgb, 0, 1)
    im = Image.fromarray((rgb * 255).astype(np.uint8), "RGB")
    im = im.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    im.save(dst, "PNG", optimize=True)
    print(f"  normal {dst.name} {dst.stat().st_size // 1024}KB")


def exr_to_rough_jpg(src: Path, dst: Path) -> None:
    exr = OpenEXR.InputFile(str(src))
    dw = exr.header()["dataWindow"]
    w = dw.max.x - dw.min.x + 1
    h = dw.max.y - dw.min.y + 1
    pt = Imath.PixelType(Imath.PixelType.FLOAT)
    chans = list(exr.header()["channels"].keys())
    name = "Y" if "Y" in chans else ("R" if "R" in chans else chans[0])
    arr = np.frombuffer(exr.channel(name, pt), dtype=np.float32).reshape(h, w)
    arr = np.clip(arr, 0, 1)
    im = Image.fromarray((arr * 255).astype(np.uint8), "L")
    im = im.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    im.save(dst, "JPEG", quality=88, optimize=True)
    print(f"  rough  {dst.name} {dst.stat().st_size // 1024}KB")


def main() -> None:
    for folder, aid in SETS.items():
        src_dir = SRC / folder
        if not src_dir.is_dir():
            print("SKIP missing", folder)
            continue
        out = DST / aid
        out.mkdir(parents=True, exist_ok=True)
        print("==", aid)
        albedo = find_tex(src_dir, "_diff_", "_col_", "diff", "col")
        normal = find_tex(src_dir, "_nor_gl_", "nor_gl", "nor_dx")
        rough = find_tex(src_dir, "_rough_")
        if albedo:
            resize_rgb_jpg(albedo, out / f"{aid}_albedo_2k.jpg")
        if normal and normal.suffix.lower() == ".exr":
            try:
                exr_to_normal_png(normal, out / f"{aid}_normal_2k.png")
            except Exception as e:
                print("  normal FAIL", e)
        if rough:
            dst_r = out / f"{aid}_rough_2k.jpg"
            try:
                if rough.suffix.lower() == ".exr":
                    exr_to_rough_jpg(rough, dst_r)
                else:
                    resize_gray_jpg(rough, dst_r)
            except Exception as e:
                print("  rough FAIL", e)
    print("DONE", DST)


if __name__ == "__main__":
    main()
