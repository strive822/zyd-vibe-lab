"""Check exact recognition and selection geometry in the published Windows OCR worker."""
import argparse
import json
import math
import struct
import subprocess
from pathlib import Path

from PIL import Image


def main():
    flags = argparse.ArgumentParser(description=__doc__)
    flags.add_argument("executable", type=Path)
    flags.add_argument("--no-glyph-verification", action="store_true")
    args = flags.parse_args()

    with Image.open(Path(__file__).with_name("fixtures") / "mixed.png") as fixture:
        bitmap = fixture.convert("RGB")
        payload = struct.pack("<ii?", *bitmap.size, not args.no_glyph_verification)
        payload += bitmap.tobytes("raw", "BGR")
    child = subprocess.run(
        [str(args.executable.resolve(strict=True)), "--ocr-worker"],
        input=payload, capture_output=True, timeout=45,
    )
    if child.returncode:
        raise SystemExit(child.stderr.decode("utf-8-sig", errors="replace"))

    result = json.loads(child.stdout)
    lines = ["".join(glyph["Text"] for glyph in line["Glyphs"]) for line in result]
    for expected, row in (("O0O0", (115, 170)), ("I1l", (185, 244)), ("AB-0O105", (265, 320))):
        if expected not in lines:
            raise SystemExit(f"Missing exact OCR text {expected}: {lines!r}")
        glyphs = result[lines.index(expected)]["Glyphs"]
        centers = [(sum(glyph["Quad"][::2]) / 4, sum(glyph["Quad"][1::2]) / 4) for glyph in glyphs]
        if not all(a[0] < b[0] for a, b in zip(centers, centers[1:])) or not all(
            250 <= x <= 470 and row[0] <= y <= row[1] for x, y in centers
        ):
            raise SystemExit(f"OCR character boxes do not follow the pictured code {expected}: {centers!r}")
    if not all(expected in "\n".join(lines) for expected in ("仓库设备检查", "Asset inspection")):
        raise SystemExit(f"Missing mixed Chinese and English text: {lines!r}")
    for line in result:
        for glyph in line["Glyphs"]:
            quad = glyph["Quad"]
            if not glyph["Text"] or len(quad) != 8 or not all(math.isfinite(axis) for axis in quad):
                raise SystemExit("A recognized token has no usable quadrilateral")
            points = list(zip(quad[::2], quad[1::2], strict=True))
            area = abs(sum(a[0] * b[1] - a[1] * b[0] for a, b in zip(points, points[1:] + points[:1]))) / 2
            if area <= 1 or not all(0 <= x <= bitmap.width and 0 <= y <= bitmap.height for x, y in points):
                raise SystemExit(f"OCR box has no area or lies outside the source image: {quad!r}")
    print("PASS OCR: O0O0, I1l, AB-0O105, bilingual text and character geometry")


if __name__ == "__main__":
    main()
