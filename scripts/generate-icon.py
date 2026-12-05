#!/usr/bin/env python3
"""Optional developer utility: regenerates the VoxSelect icon and logo.

Requires Pillow:  python -m pip install pillow
The committed .ico/.png files are the source of truth for normal builds.
"""
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "src" / "VoxSelect" / "Assets"
SIZE = 1024


def lerp(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def make_icon():
    image = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)

    # Fluent-style rounded square with a diagonal blue gradient.
    top = (0x0F, 0x6C, 0xBD)
    bottom = (0x00, 0x4E, 0x8C)
    mask = Image.new("L", (SIZE, SIZE), 0)
    ImageDraw.Draw(mask).rounded_rectangle((48, 48, SIZE - 48, SIZE - 48), radius=220, fill=255)
    gradient = Image.new("RGBA", (SIZE, SIZE))
    pixels = gradient.load()
    for y in range(SIZE):
        color = lerp(top, bottom, y / (SIZE - 1))
        for x in range(SIZE):
            pixels[x, y] = (*color, 255)
    image.paste(gradient, (0, 0), mask)

    # Soft top highlight.
    highlight = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    hd = ImageDraw.Draw(highlight)
    hd.rounded_rectangle((90, 76, SIZE - 90, 330), radius=160, fill=(255, 255, 255, 24))
    highlight.putalpha(highlight.getchannel("A").point(lambda v: int(v * 0.55)))
    image.alpha_composite(highlight)

    # Five rounded waveform bars.
    heights = [250, 410, 580, 410, 250]
    alphas = [205, 235, 255, 235, 205]
    bar_w = 82
    gap = 46
    total = len(heights) * bar_w + (len(heights) - 1) * gap
    x = (SIZE - total) // 2
    for height, alpha in zip(heights, alphas):
        y0 = (SIZE - height) // 2
        draw.rounded_rectangle(
            (x, y0, x + bar_w, y0 + height),
            radius=bar_w // 2,
            fill=(255, 255, 255, alpha),
        )
        x += bar_w + gap

    return image


def main():
    ASSETS.mkdir(parents=True, exist_ok=True)
    image = make_icon()
    image.save(ASSETS / "VoxSelect.png")
    sizes = [(s, s) for s in (16, 20, 24, 32, 40, 48, 64, 128, 256)]
    image.save(ASSETS / "VoxSelect.ico", sizes=sizes)
    print("Wrote", ASSETS / "VoxSelect.ico")
    print("Wrote", ASSETS / "VoxSelect.png")


if __name__ == "__main__":
    main()
