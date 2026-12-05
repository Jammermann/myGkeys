#!/usr/bin/env python3
"""Generates assets/myGkeys.ico: a blue circle with a white "G" (the same blue as the M1 tray icon).

Requires Python 3 and Pillow (pip install pillow). The "G" is drawn with DejaVu Sans Bold,
a free font (Bitstream Vera license). Pass the path to a bold TrueType font as the first argument
if the default location is not found.
"""
import glob, struct, sys, io
from PIL import Image, ImageDraw, ImageFont

BLUE = (0, 150, 200, 255)
SIZES = [16, 24, 32, 48, 256]

def find_font():
    if len(sys.argv) > 1:
        return sys.argv[1]
    for pattern in ("/usr/share/fonts/**/DejaVuSans-Bold.ttf", "C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf"):
        found = glob.glob(pattern, recursive=True)
        if found:
            return found[0]
    raise SystemExit("No bold TrueType font found; pass one as the first argument.")

FONT = find_font()

def render(size):
    s = size * 8                                    # draw large, then shrink for smooth edges
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pad = s * (0.03 if size >= 32 else 0.02)
    d.ellipse([pad, pad, s - pad, s - pad], fill=BLUE)
    ratio = 0.66 if size <= 24 else 0.62            # a slightly larger G keeps the small sizes readable
    font = ImageFont.truetype(FONT, int(s * ratio))
    d.text((s / 2, s * 0.53), "G", font=font, fill="white", anchor="mm")
    return im.resize((size, size), Image.LANCZOS)

def dib(im):
    """32-bit BMP image data as used inside .ico files (bottom-up BGRA + empty AND mask)."""
    w, h = im.size
    header = struct.pack("<IiiHHIIiiII", 40, w, h * 2, 1, 32, 0, 0, 0, 0, 0, 0)
    px = im.load()
    rows = []
    for y in range(h - 1, -1, -1):
        rows.append(b"".join(struct.pack("BBBB", px[x, y][2], px[x, y][1], px[x, y][0], px[x, y][3]) for x in range(w)))
    mask = b"\x00" * (((w + 31) // 32) * 4 * h)
    return header + b"".join(rows) + mask

images = []
for size in SIZES:
    im = render(size)
    if size >= 256:
        buf = io.BytesIO(); im.save(buf, "PNG"); data = buf.getvalue()   # 256 px entries are stored as PNG
    else:
        data = dib(im)
    images.append((size, data))

out = struct.pack("<HHH", 0, 1, len(images))
offset = 6 + 16 * len(images)
entries = b""
blob = b""
for size, data in images:
    entries += struct.pack("<BBBBHHII", 0 if size >= 256 else size, 0 if size >= 256 else size, 0, 0, 1, 32, len(data), offset + len(blob))
    blob += data
open("assets/myGkeys.ico", "wb").write(out + entries + blob)
print("wrote assets/myGkeys.ico with sizes", SIZES)
