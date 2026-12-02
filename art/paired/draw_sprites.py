"""Draw the 1× editable sprites and export nearest-neighbor 2× game textures."""
from math import cos, radians, sin
from pathlib import Path

from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parent
GAME = ART.parents[1] / "src" / "DrunkenTwinForms"
ASSETS = GAME / "Assets" / "Paired"
CELL = 64

# Outline, dark steel, middle steel, light steel, wrap, dark wrap, sparks.
PALETTES = {
    "Ying": ("231c32", "574258", "a58fa5", "eee0df", "c04865", "661f50", "fff0ae"),
    "Ting": ("172537", "365377", "6f9eb6", "d4eeed", "f6ce65", "655136", "ffffc7"),
    "Wei": ("2a2925", "686251", "a79d79", "f6e3ac", "bf714d", "733c2d", "ffddb2"),
    "Jun": ("222b3b", "4c647d", "8aabd1", "e6f5ff", "89d1c4", "376b76", "ffffff"),
    "Feng": ("321e25", "6e4344", "bc8170", "ffe6cc", "f6774d", "8e3437", "fff4a0"),
    "Yuan": ("182f30", "42655b", "6ca490", "d7f0cc", "e9bd68", "685045", "fff8bf"),
}

WEAPONS = {
    "YingSword": ("Ying", "sword"),
    "YingSpear": ("Ying", "winged spear"),
    "TingSpear": ("Ting", "crescent spear"),
    "WeiGreatblade": ("Wei", "ring sabre"),
    "WeiSpear": ("Wei", "barbed spear"),
    "JunSabre": ("Jun", "snow sabre"),
    "JunGreatblade": ("Jun", "square cleaver"),
    "FengBlades": ("Feng", "hook knives"),
    "FengDart": ("Feng", "flame dart"),
    "YuanGauntlets": ("Yuan", "gauntlet"),
    "YuanDart": ("Yuan", "feather dart"),
}


def palette(school):
    return [tuple(bytes.fromhex(color)) for color in PALETTES[school]]


def poly(draw, colors, points, fill=2, outline=0):
    draw.polygon(points, fill=colors[fill], outline=None if outline is None else colors[outline])


def line(draw, colors, points, fill=3, width=1):
    draw.line(points, fill=colors[fill], width=width)


def weapon(school, form):
    colors = palette(school)
    height = 21 if form == "gauntlet" else 17
    y = height // 2
    # Coordinates below are relative to the grip centerline.
    length = {
        "sword": 41, "winged spear": 60, "crescent spear": 62, "barbed spear": 57,
        "ring sabre": 47, "snow sabre": 40, "square cleaver": 50, "hook knives": 29,
        "flame dart": 24, "feather dart": 26, "gauntlet": 24,
    }[form]
    sprite = Image.new("RGBA", (length, height))
    draw = ImageDraw.Draw(sprite)

    def p(points, fill=2, outline=0):
        poly(draw, colors, [(x, y + dy) for x, dy in points], fill, outline)

    def l(points, fill=3, width=1):
        line(draw, colors, [(x, y + dy) for x, dy in points], fill, width)

    if "spear" in form:
        shoulder = length - 20
        p([(2, -2), (shoulder + 5, -2), (shoulder + 5, 2), (1, 2), (0, 0)], 5)
        l([(3, -1), (shoulder + 1, -1)], 2)
        for x in [5, 8, 11, 14, shoulder - 3, shoulder]:
            l([(x, -1), (x - 1, 1)], 4)
        if school == "Ying":
            p([(shoulder - 4, -4), (shoulder + 4, -6), (length - 2, 0),
               (shoulder + 4, 5), (shoulder - 4, 4), (shoulder, 0)])
            l([(shoulder, 0), (length - 4, 0)], 3)
            l([(shoulder + 3, -5), (shoulder + 9, -3)], 4)
        elif school == "Ting":
            p([(shoulder - 5, -1), (shoulder - 1, -7), (length - 7, -6), (length - 2, 0),
               (length - 7, 5), (shoulder + 2, 5), (shoulder - 2, 7), (shoulder - 5, 4),
               (shoulder, 0)], 2)
            p([(shoulder + 1, -5), (length - 8, -5), (length - 4, -2), (shoulder, -2)], 3, None)
            l([(shoulder - 3, 3), (shoulder + 4, 1), (length - 6, 1)], 4)
        else:
            p([(shoulder - 4, -1), (shoulder - 5, -6), (shoulder + 2, -4),
               (shoulder + 9, -5), (length - 2, 0), (shoulder + 9, 5),
               (shoulder + 1, 4), (shoulder - 5, 6), (shoulder - 3, 1)])
            l([(shoulder + 1, 0), (length - 4, 0)])
            l([(shoulder + 3, -3), (shoulder + 7, -2)], 4)
        p([(shoulder - 3, 1), (shoulder + 1, 4), (shoulder - 2, 7), (shoulder - 7, 6)], 4)
    elif "dart" in form:
        draw.ellipse((2, y - 3, 10, y + 3), fill=colors[0], outline=colors[1])
        draw.rectangle((4, y - 1, 7, y + 1), fill=colors[5])
        if school == "Yuan":
            p([(7, -2), (11, -3), (14, -7), (19, -7), (18, -4), (22, -4),
               (24, 0), (20, 3), (17, 3), (16, 6), (12, 5), (13, 2), (7, 2)], 2)
            l([(14, -5), (17, -6), (16, -3), (20, -3)], 4)
            l([(19, -1), (23, 0), (20, 1)], 3)
            l([(11, 2), (14, 3), (13, 5)], 1)
        else:
            p([(7, -2), (12, -2), (14, -5), (17, -4), (22, 0),
               (17, 4), (14, 5), (12, 2), (7, 2)], 4)
            p([(13, -1), (16, -3), (21, 0), (16, 3), (14, 1)], 2, None)
            l([(17, -1), (21, 0), (18, 1)], 3)
            l([(8, 2), (6, 5), (9, 7)], 4)
        draw.rectangle((4, y - 1, 6, y + 1), fill=colors[0])
        draw.point((5, y - 2), fill=colors[4])
    elif form == "gauntlet":
        p([(2, -5), (7, -6), (12, -5), (15, -8), (21, -8), (23, -4),
           (23, 4), (19, 8), (12, 8), (9, 6), (3, 6)], 1)
        p([(11, -3), (15, -7), (20, -7), (22, -4), (20, -1), (22, 0),
           (21, 4), (17, 6), (13, 4)], 2)
        l([(14, -5), (19, -6), (21, -4)])
        l([(3, -4), (4, 4)], 4, 2)
        p([(9, -2), (12, -3), (15, 0), (12, 3), (9, 2)], 4)
        l([(18, 1), (19, 1), (19, 4)], 1)
        l([(21, -3), (20, -1)], 0)
        l([(21, 1), (20, 3)], 3)
        l([(6, -4), (8, -3), (8, 3)], 2)
    else:
        p([(1, -1), (4, -3), (14, -2), (16, 2), (4, 3), (1, 2)], 5)
        for x in [4, 7, 10]:
            l([(x, -1), (x + 1, 1)], 4)
        p([(12, -4), (16, -6), (18, -5), (17, 2), (19, 5), (15, 6), (13, 4)], 4)
        if form == "ring sabre":
            p([(17, -3), (24, -5), (32, -6), (44, -6), (46, -8),
               (45, 0), (40, 5), (29, 7), (17, 4)])
            l([(21, 4), (29, 6), (40, 4), (44, 0)])
            for x in [25, 31, 37]:
                draw.rectangle((x, y - 4, x + 2, y - 2), fill=colors[4], outline=colors[1])
        elif form == "square cleaver":
            p([(17, -3), (23, -6), (43, -8), (48, -6), (48, 4),
               (43, 6), (21, 6), (17, 3)])
            p([(21, 2), (43, 2), (47, 0), (47, 4), (43, 5), (22, 5)], 3, None)
            l([(23, -3), (31, -3), (35, -5), (43, -5)], 4)
        elif form == "hook knives":
            p([(15, -2), (18, -5), (26, -7), (28, -6), (25, -4), (25, 0),
               (22, 4), (17, 4), (16, 2)])
            l([(17, 2), (21, 2), (24, 0), (24, -3)])
            l([(19, -4), (24, -5)], 4)
        elif form == "snow sabre":
            p([(17, -2), (26, -3), (37, -5), (39, -7), (38, 0), (35, 3),
               (27, 5), (17, 3)])
            l([(18, 2), (27, 4), (35, 2), (38, -2)])
            l([(19, 0), (32, -1)], 4)
        else:
            p([(16, -2), (23, -4), (34, -4), (39, -3), (40, -1), (35, 3),
               (24, 3), (17, 2)])
            l([(20, 1), (35, 1), (38, -2)])
            l([(20, -1), (28, -2), (32, -2)], 4)
    return sprite


def inventory(sprite, school, form):
    if form in ("flame dart", "feather dart"):
        base = Image.new("RGBA", (48, 48))
        draw = ImageDraw.Draw(base)
        c = palette(school)
        for inset in (0, 3, 6):
            box = (3 + inset, 23 + inset, 33 - inset, 42 - inset)
            draw.ellipse(box, outline=c[0], width=3)
            draw.arc(box, 190, 484, fill=c[5], width=2)
            draw.arc(box, 200, 301, fill=c[4], width=1)
        line(draw, c, [(25, 35), (29, 26), (32, 22)], 4, 2)
        base.alpha_composite(sprite.rotate(46, expand=True), (22, 4))
        return centered(base, 32)

    if form in ("gauntlet", "hook knives"):
        base = Image.new("RGBA", (60, 55))
        front = sprite.rotate(44, expand=True)
        base.alpha_composite(front.transpose(Image.Transpose.FLIP_LEFT_RIGHT), (23, 14))
        base.alpha_composite(front, (9, 3))
        return centered(base, 32)

    return centered(sprite.rotate(44, expand=True), 34 if "spear" in form or "cleaver" in form else 30)


def centered(sprite, size):
    sprite = sprite.crop(sprite.getbbox())
    sprite.thumbnail((size - 4, size - 4), Image.Resampling.NEAREST)
    result = Image.new("RGBA", (size, size))
    result.alpha_composite(sprite, ((size - sprite.width) // 2, (size - sprite.height) // 2))
    return result


def arc_point(center, radius, angle, squash=1):
    rad = radians(angle)
    return round(center[0] + radius * cos(rad)), round(center[1] + radius * sin(rad) * squash)


def ribbon(draw, ink, center, radius, begin, end, width, squash=1):
    angles = list(range(begin, end + 1, 3))
    outer = [arc_point(center, radius, a, squash) for a in angles]
    inner = [arc_point(center, radius - width * max(.22, sin(radians(180 * i / (len(angles) - 1)))),
                       a, squash) for i, a in enumerate(angles)]
    draw.polygon(outer + inner[::-1], fill=ink)


def effects(school):
    colors = palette(school)
    _, dark, mid, pale, accent, wrap, spark = colors
    shapes = SHAPES + {
        "Feng": ("rope signal", "dart contact"),
        "Ting": ("light spear", "heavy spear"),
    }.get(school, ())
    atlas = Image.new("RGBA", (4 * CELL, len(shapes) * CELL))
    for row, shape in enumerate(shapes):
        for frame in range(4):
            sprite = Image.new("RGBA", (CELL, CELL))
            d = ImageDraw.Draw(sprite)
            strength = [102, 177, 247, 148][frame]
            glow = (*accent, strength)
            shade = (*wrap, strength - 25)
            core = (*(pale if school in ("Ting", "Jun", "Yuan") else spark), strength)
            if shape == "sweep":
                low, high = [(-40, -13), (-41, 10), (-36, 37), (-8, 37)][frame]
                radius = 54 - (2 if frame == 0 else 0)
                ribbon(d, shade, (4, 32), radius, low, high, 15)
                ribbon(d, glow, (4, 32), radius, low, high, 9)
                ribbon(d, core, (4, 32), radius - 1, low + 5, high - 1, 3)
                ribbon(d, (*mid, strength - 30), (4, 32), radius - 8, low + 3, high - 3, 2)
                for i in range(frame + 2):
                    x, y = arc_point((4, 32), radius - 13 - i % 2 * 7, high - i * 12)
                    d.polygon([(x, y), (x + 4, y - 2), (x + 2, y + 1)], fill=glow)
            elif shape == "thrust":
                end = [30, 44, 59, 58][frame]
                width = [3, 6, 10, 6][frame]
                d.polygon([(4, 32), (end - 14, 32 - width), (end, 31), (end - 7, 35),
                           (end - 25, 32 + width)], fill=shade)
                d.polygon([(6, 32), (end - 14, 32 - width + 2), (end, 31),
                           (end - 12, 32 + width - 1)], fill=glow)
                d.polygon([(end // 3, 32), (end - 9, 29), (end, 31), (end - 15, 33)], fill=core)
                d.line((end - 16, 28 - width, end - 3, 29), fill=(*mid, strength), width=2)
                d.line((end - 27, 37 + width, end - 8, 34), fill=glow, width=2)
            elif shape == "burst":
                radius = [13, 20, 28, 29][frame]
                for i in range(8):
                    angle = i * 45 + (11 if school in ("Ying", "Feng") else 0)
                    ribbon(d, shade, (32, 32), radius, angle - 17, angle + 22, 7)
                    ribbon(d, glow, (32, 32), radius, angle - 13, angle + 15, 4)
                    if frame == 2:
                        ribbon(d, core, (32, 32), radius - 1, angle - 9, angle + 9, 2)
                    x, y = arc_point((32, 32), radius - 7, angle)
                    xe, ye = arc_point((32, 32), radius - 1, angle + 4)
                    d.line((x, y, xe, ye), fill=core, width=1 + frame % 2)
                x = [3, 6, 10, 5][frame]
                d.polygon([(32, 32 - x), (35, 29), (32 + x, 32), (35, 35),
                           (32, 32 + x), (29, 35), (32 - x, 32), (29, 29)], fill=core)
            elif shape == "guard":
                spread = [29, 45, 65, 57][frame]
                for offset, width, ink in [(0, 5, shade), (5, 3, glow), (8, 2, core)]:
                    ribbon(d, ink, (28, 32), 24 - offset, -spread, spread, width)
                for y in (23, 32, 41):
                    d.polygon([(40, y), (45, y - 3), (49, y), (45, y + 3)], fill=glow)
            elif shape == "rope":
                radius = [5, 11, 18, 22][frame]
                for i in range(6):
                    angle = 30 + i * 60
                    x, y = arc_point((32, 32), radius // 3, angle)
                    xe, ye = arc_point((32, 32), radius, angle)
                    d.line((x, y, xe, ye), fill=glow, width=3)
                    d.point((xe, ye), fill=core)
                d.polygon([(21, 32), (32, 27), (43, 32), (32, 36)], fill=core)
                if frame == 0:
                    d.rectangle((0, 60, 15, 63), fill=(*dark, 220))
                    for x in range(0, 16, 4):
                        d.line((x, 63, x + 3, 60), fill=accent, width=1)
                        d.point((x + 1, 60), fill=pale)
            elif shape in ("rope signal", "dart contact"):
                feng_dart_effect(d, colors, frame, shape, strength)
            elif shape in ("light spear", "heavy spear"):
                ting_spear_effect(d, colors, frame, shape, strength)
            elif school == "Feng":
                dy = [3, 0, -3, 1][frame]
                d.line([(7, 39), (14, 35), (23, 39), (30, 35 + dy)], fill=glow, width=3)
                d.polygon([(20, 39), (24, 29 + dy), (31, 25 + dy), (46, 26 + dy),
                           (47, 24 + dy), (57, 33 + dy), (50, 38 + dy), (36, 36 + dy),
                           (31, 43 + dy), (23, 44 + dy)], fill=glow)
                d.polygon([(39, 29 + dy), (38, 21 + dy), (44, 22 + dy), (46, 29 + dy)], fill=core)
                d.rectangle((49, 29 + dy, 51, 31 + dy), fill=pale)
                d.line((26, 29 + dy, 35, 27 + dy), fill=core, width=2)
            else:
                wing = [13, 7, 24, 17][frame]
                d.polygon([(11, 40), (21, 33), (29, 30), (23, wing), (37, 13),
                           (43, 26), (51, 25), (58, 31), (52, 34),
                           (45, 33), (37, 41), (29, 48), (24, 48), (26, 42)], fill=glow)
                d.polygon([(24, 34), (30, 31), (31, 18), (36, 22), (38, 29),
                           (48, 28), (54, 31), (44, 32), (34, 39)], fill=core)
                d.line((16, 39, 28, 36), fill=(*mid, strength), width=2)
                d.rectangle((49, 28, 50, 29), fill=(*dark, 255))
            atlas.alpha_composite(sprite, (frame * CELL, row * CELL))
    return atlas


def feng_dart_effect(d, colors, frame, shape, strength):
    _, _, _, _, accent, wrap, spark = colors
    start_color = (*wrap, strength)
    glow = (*accent, strength)
    core = (*spark, min(255, strength + 11))
    # The moving patch has transparent gaps between its three layers.
    if shape == "rope signal":
        lean = (0, 1, 2, 1)[frame]
        d.polygon([(23, 32), (33, 27 - lean), (39, 28), (35, 30),
                   (39, 33), (34, 36 + lean), (27, 34)], fill=start_color)
        d.polygon([(26, 32), (34, 28 - lean), (37, 29), (33, 32),
                   (37, 33), (34, 35 + lean), (30, 33)], fill=glow)
        d.line([(31, 32), (35, 30), (37, 30)], fill=core)
        d.point((25, 29), fill=glow)
        d.point((28, 36), fill=glow)
    else:
        span = (4, 7, 12, 14)[frame]
        for side in (-1, 1):
            d.polygon([(29, 32), (33, 32 - side * 2), (32 + span, 32 - side * span),
                       (35, 32 - side * span), (35, 32 - side * 6)], fill=glow)
            d.line([(33, 32), (36, 32 - side * span * 2 // 3)], fill=core, width=2)
            d.point((32 + span, 32 - side * (span + 1)), fill=core)
            d.point((34, 32 - side * (span + 3)), fill=glow)
        d.polygon([(28, 32), (33, 29), (39, 32), (33, 35)], fill=core)


def ting_spear_effect(d, colors, frame, shape, strength):
    _, dark, mid, pale, accent, _, spark = colors
    # Light stance carries a thin edge from the physical point into its longer reach.
    if shape == "light spear":
        far = (38, 48, 60, 57)[frame]
        flare = (2, 4, 6, 3)[frame]
        d.polygon([(6, 34), (21, 30 - flare), (36, 31 - flare // 2), (far, 32),
                   (37, 34 + flare), (22, 34 + flare // 2)], fill=(*dark, strength - 20))
        d.polygon([(13, 33), (22, 31 - flare), (33, 31), (far, 32),
                   (32, 34), (21, 36)], fill=(*accent, strength))
        d.line([(20, 32), (31, 32), (far, 32)], fill=(*spark, strength), width=2 if frame == 2 else 1)
        d.line([(23, 37), (35, 36), (far - 9, 34)], fill=(*pale, strength - 17))
        d.point((18, 28 - flare), fill=(*accent, strength))
    else:
        # A compact face with broken vertical plates, followed by separated fragments.
        seam = (10, 14, 20, 21)[frame]
        for side in (-1, 1):
            def xy(x, span):
                return x, 32 + span * side

            d.polygon([xy(29, 2), xy(37, seam - 3), xy(47, seam), xy(56, seam - 6),
                       xy(56, 3), xy(49, 1), xy(39, 4)], fill=(*dark, strength))
            d.polygon([xy(36, 3), xy(43, seam - 2), xy(52, seam - 5), xy(55, 4),
                       xy(50, 3), xy(44, 7)], fill=(*mid, strength))
            d.line([xy(43, seam - 4), xy(50, seam - 4), xy(54, 6)], fill=(*pale, strength), width=2)
            d.line([xy(47, 7), xy(52, 5), xy(55, 3)], fill=(*accent, strength), width=2)
            if frame >= 2:
                d.polygon([xy(32, seam), xy(37, seam + 4), xy(41, seam + 2), xy(36, seam - 1)],
                          fill=(*mid, strength - 18))
        d.polygon([(44, 32), (51, 29), (56, 32), (51, 35)], fill=(*spark, strength))


SHAPES = ("sweep", "thrust", "burst", "guard", "rope", "companion")


def save(image, source, destination):
    source.parent.mkdir(parents=True, exist_ok=True)
    image.save(source, optimize=True)
    export_texture(image, destination)


def export_texture(image, destination):
    destination.parent.mkdir(parents=True, exist_ok=True)
    image.resize((image.width * 2, image.height * 2), Image.Resampling.NEAREST).save(destination, optimize=True)


def main():
    for name, (school, form) in WEAPONS.items():
        if name in {"JunSabre", "WeiGreatblade", "JunGreatblade", "YuanGauntlets"}:
            # Export the two reviewed masters on their original pixel grids.
            for suffix, destination in [("", GAME / "Content" / "Items"), ("Held", ASSETS)]:
                filename = name + suffix + ".png"
                with Image.open(ART / school.lower() / filename) as source:
                    export_texture(source, destination / filename)
            continue
        held = weapon(school, form)
        save(held, ART / school.lower() / (name + "Held.png"), ASSETS / (name + "Held.png"))
        save(inventory(held, school, form), ART / school.lower() / (name + ".png"),
             GAME / "Content" / "Items" / (name + ".png"))
    for school in PALETTES:
        name = school + "TechniqueFrames.png"
        save(effects(school), ART / school.lower() / name, ASSETS / name)


if __name__ == "__main__":
    main()
