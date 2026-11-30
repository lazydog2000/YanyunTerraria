"""Original 18×18 tuning stones. Run with Pillow from any working directory."""

from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ITEMS = ROOT / "src/DrunkenTwinForms/Content/Items"

STONES = {
    "Pressure": ("#a74737", "#572d38", "#ffe2a6",
                 [(6, 5, 10, 5, 8, 8, 11, 8, 7, 12, 8, 9, 5, 9, 6, 5)]),
    "Recovery": ("#4c9572", "#245249", "#e0ffd0",
                 [(8, 5, 10, 5, 10, 7, 12, 7, 12, 9, 10, 9, 10, 11,
                   8, 11, 8, 9, 6, 9, 6, 7, 8, 7)]),
    "Edge": ("#547da9", "#343d66", "#d9f5ff",
             [(12, 5, 11, 8, 8, 11, 7, 10, 10, 6, 12, 5),
              (6, 9, 9, 12), (6, 12, 8, 10)]),
    "Focus": ("#8f679b", "#533963", "#ffedc1",
              [(9, 5, 12, 8, 9, 11, 6, 8, 9, 5),
               (9, 7, 9, 9), (8, 8, 10, 8)]),
}


def sprite(face, shadow, inlay, strokes):
    image = Image.new("RGBA", (18, 18))
    draw = ImageDraw.Draw(image)
    draw.polygon([(3, 4), (7, 1), (12, 1), (15, 4), (16, 11),
                  (13, 15), (7, 16), (3, 13), (2, 7)], fill="#211b2b")
    draw.polygon([(4, 5), (8, 2), (12, 2), (14, 5), (15, 11),
                  (12, 14), (7, 15), (4, 12), (3, 7)], fill=shadow)
    draw.polygon([(4, 5), (8, 2), (12, 2), (14, 5), (13, 11),
                  (9, 13), (5, 11), (4, 8)], fill=face)
    draw.line([(4, 6), (8, 3), (11, 3)], fill="#e8be77")
    draw.line([(13, 4), (14, 6)], fill="#f3d589")
    draw.point((11, 13), fill="#a78961")
    for stroke in strokes:
        draw.line(stroke, fill=inlay)
    return image


if __name__ == "__main__":
    for name, (face, shadow, inlay, strokes) in STONES.items():
        sprite(face, shadow, inlay, strokes).save(ITEMS / f"{name}TuningStone.png")
