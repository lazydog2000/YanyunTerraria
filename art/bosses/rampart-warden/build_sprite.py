from __future__ import annotations

import json
import math
import zipfile
from io import BytesIO
from pathlib import Path
from xml.etree import ElementTree as ET

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont


ROOT = Path(__file__).resolve().parents[3]
ART = Path(__file__).resolve().parent
POSES = ROOT / "src/DrunkenTwinForms/Assets/Bosses/RampartWardenPoses.png"
CUES = ROOT / "src/DrunkenTwinForms/Assets/Bosses/RampartWardenCues.png"
HEAD = ROOT / "src/DrunkenTwinForms/Content/NPCs/Bosses/RampartWardenBoss_Head_Boss.png"
ANCHORS_PATH = ART / "anchors.json"
SOURCE = ART / "rampart-warden-body-concept-v2.png"
ORA = ART / "rampart-warden.ora"
# Optional task-local copy of the pre-redraw atlas; absent in normal project checkouts.
BEFORE_POSES = ROOT / ".local/rampart-art-preview/rampart-poses-before.png"
CELL_W, CELL_H = 96, 80
ATLAS_W, ATLAS_H = 384, 480

POSE_NAMES = [
    "Idle I", "Plain draw", "Plain cut", "Plain settle",
    "Red I / cue", "Red I / cut", "Red II / cue", "Red II / cut",
    "Red III / cue", "Red III / cut", "Red / cancel", "Red / settle",
    "Charge / cue", "Charge / run", "Charge / skid", "Charge / cancel",
    "Gold / cue", "Gold / impact", "Gold / cancel", "Gold / recover",
    "Phase / brace", "Phase / vents", "Idle II", "Stagger",
]

OUTLINE = (20, 20, 27, 255)
IRON_DARK = (48, 50, 57, 255)
IRON_MID = (117, 126, 135, 255)
IRON_LIGHT = (181, 189, 194, 255)
STEEL_EDGE = (246, 240, 222, 255)
BRONZE = (165, 105, 65, 255)
BRONZE_LIGHT = (229, 171, 112, 255)
LEATHER = (101, 45, 44, 255)
LEATHER_LIGHT = (168, 73, 62, 255)
VENT_DARK = (51, 38, 39, 255)
VENT_HOT = (232, 127, 58, 255)
VENT_CORE = (255, 219, 126, 255)


def png_bytes(image: Image.Image) -> bytes:
    stream = BytesIO()
    image.save(stream, format="PNG", optimize=True)
    return stream.getvalue()


def load_body() -> Image.Image:
    image = Image.open(SOURCE).convert("RGBA")
    alpha = image.getchannel("A").point(lambda value: 255 if value >= 64 else 0)
    image.putalpha(alpha)
    bounds = alpha.getbbox()
    if bounds is None:
        raise RuntimeError(f"No opaque body pixels found in {SOURCE}")
    # LANCZOS folds the generated microtexture into readable native-size armor planes.
    cropped = image.crop(bounds).resize((67, 59), Image.Resampling.LANCZOS)
    cropped.putalpha(cropped.getchannel("A").point(lambda value: 255 if value >= 64 else 0))

    body = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
    body.alpha_composite(cropped, (12, 5))
    alpha = body.getchannel("A").point(lambda value: 255 if value >= 64 else 0)
    body.putalpha(alpha)

    # Keep the generated material work, but settle it into a clean native-pixel palette.
    quantized = body.convert("RGB").quantize(
        colors=36,
        method=Image.Quantize.MEDIANCUT,
        dither=Image.Dither.NONE,
    )
    body = quantized.convert("RGB").convert("RGBA")
    body.putalpha(alpha)

    # Add a single dark edge pixel so the iron silhouette reads on both light and dark ground.
    expanded = alpha.filter(ImageFilter.MaxFilter(3))
    outline = ImageChops.subtract(expanded, alpha)
    edge = Image.new("RGBA", body.size, OUTLINE)
    edge.putalpha(outline)
    result = Image.new("RGBA", body.size, (0, 0, 0, 0))
    result.alpha_composite(edge)
    result.alpha_composite(body)
    return result


def add_rampart_mark(base: Image.Image) -> Image.Image:
    body = base.copy()
    draw = ImageDraw.Draw(body)
    crest = [(48, 31), (48, 28), (50, 28), (50, 30), (52, 30),
             (52, 27), (54, 27), (54, 30), (56, 30), (56, 28),
             (58, 28), (58, 31), (56, 33), (50, 33)]
    draw.polygon(crest, fill=BRONZE, outline=OUTLINE)
    draw.line([(49, 29), (49, 31), (51, 31), (51, 29), (53, 29),
               (53, 28), (54, 28), (54, 31), (57, 31), (57, 29)],
              fill=BRONZE_LIGHT, width=1)
    return body


def phase_two_body(base: Image.Image) -> Image.Image:
    body = base.copy()
    draw = ImageDraw.Draw(body)

    # Armor vents open and the side plates lift away from the chest in the second phase.
    draw.polygon([(28, 24), (26, 20), (30, 18), (34, 22), (35, 28), (32, 30)],
                 fill=IRON_DARK, outline=OUTLINE)
    draw.line([(28, 23), (31, 24), (33, 27)], fill=BRONZE_LIGHT, width=1)
    draw.polygon([(65, 22), (69, 19), (72, 22), (71, 29), (67, 31), (64, 27)],
                 fill=IRON_DARK, outline=OUTLINE)
    draw.line([(67, 23), (69, 25), (69, 28)], fill=BRONZE_LIGHT, width=1)

    def vent(x: int, y: int, height: int = 6) -> None:
        draw.line([(x, y), (x, y + height)], fill=OUTLINE, width=3)
        draw.line([(x, y + 1), (x, y + height - 1)], fill=VENT_DARK, width=2)
        draw.line([(x, y + 1), (x, y + height - 2)], fill=VENT_HOT, width=1)
        draw.point((x, y + 1), fill=VENT_CORE)

    vent(36, 20, 5)
    vent(44, 29, 6)
    vent(61, 30, 6)
    vent(67, 24, 4)

    return body


def similar_transform(image: Image.Image, source_pivot: tuple[float, float],
                      source_face: tuple[float, float], target_pivot: tuple[float, float],
                      target_face: tuple[float, float]) -> Image.Image:
    sx, sy = source_face[0] - source_pivot[0], source_face[1] - source_pivot[1]
    tx, ty = target_face[0] - target_pivot[0], target_face[1] - target_pivot[1]
    denominator = sx * sx + sy * sy
    if denominator < 1:
        raise RuntimeError("Body landmarks are too close to transform safely")
    a = (tx * sx + ty * sy) / denominator
    b = (ty * sx - tx * sy) / denominator
    scale_sq = a * a + b * b
    ia, ib = a / scale_sq, b / scale_sq
    c = source_pivot[0] - ia * target_pivot[0] - ib * target_pivot[1]
    f = source_pivot[1] + ib * target_pivot[0] - ia * target_pivot[1]
    return image.transform(
        image.size,
        Image.Transform.AFFINE,
        (ia, ib, c, -ib, ia, f),
        resample=Image.Resampling.NEAREST,
        fillcolor=(0, 0, 0, 0),
    )


def local_point(origin: tuple[float, float], along: tuple[float, float], across: tuple[float, float],
                distance: float, offset: float = 0.0) -> tuple[float, float]:
    return (origin[0] + along[0] * distance + across[0] * offset,
            origin[1] + along[1] * distance + across[1] * offset)


def draw_cleaver(grip: tuple[float, float], tip: tuple[float, float], energized: bool) -> Image.Image:
    layer = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    dx, dy = tip[0] - grip[0], tip[1] - grip[1]
    length = max(1.0, math.hypot(dx, dy))
    along = (dx / length, dy / length)
    across = (-along[1], along[0])

    pommel_start, head_start = -11.0, max(5.0, length - min(21.0, length * 0.61))
    shaft_end = min(length - 4.0, head_start + 2.0)
    handle = [local_point(grip, along, across, pommel_start, -2.1),
              local_point(grip, along, across, shaft_end, -2.1),
              local_point(grip, along, across, shaft_end, 2.1),
              local_point(grip, along, across, pommel_start, 2.1)]
    draw.polygon(handle, fill=LEATHER, outline=OUTLINE)
    draw.line([local_point(grip, along, across, pommel_start + 2, -0.4),
               local_point(grip, along, across, shaft_end - 1, -0.4)],
              fill=LEATHER_LIGHT, width=1)
    for s in (-8, -5, -2, 2, 5):
        draw.line([local_point(grip, along, across, s, -2),
                   local_point(grip, along, across, s + 1, 2)], fill=BRONZE, width=1)
    pommel = [local_point(grip, along, across, -12, -3),
              local_point(grip, along, across, -9, -3),
              local_point(grip, along, across, -8, 0),
              local_point(grip, along, across, -9, 3),
              local_point(grip, along, across, -12, 3)]
    draw.polygon(pommel, fill=BRONZE, outline=OUTLINE)
    draw.point(local_point(grip, along, across, -10, -1), fill=BRONZE_LIGHT)

    blade_len = max(8.0, length - head_start)
    s0 = head_start

    def blade_point(t: float, side: float) -> tuple[float, float]:
        return local_point(grip, along, across, s0 + blade_len * t, side)

    # The stepped spine makes a wall-like wedge; the opposite edge narrows to the anchored tip.
    silhouette = [blade_point(0.00, -4.8), blade_point(0.12, -5.8),
                  blade_point(0.23, -3.2), blade_point(0.39, -6.0),
                  blade_point(0.51, -3.2), blade_point(0.69, -5.2),
                  blade_point(0.75, -1.2), tip,
                  blade_point(0.80, 5.4), blade_point(0.56, 6.4),
                  blade_point(0.22, 5.2), blade_point(0.00, 2.3)]
    draw.polygon(silhouette, fill=IRON_DARK, outline=OUTLINE)

    face = [blade_point(0.04, -2.7), blade_point(0.15, -3.8),
            blade_point(0.24, -1.8), blade_point(0.40, -4.0),
            blade_point(0.52, -1.8), blade_point(0.68, -3.4),
            blade_point(0.73, -0.8), blade_point(0.96, 0.2),
            blade_point(0.78, 3.8), blade_point(0.54, 4.8),
            blade_point(0.23, 3.8), blade_point(0.05, 1.5)]
    draw.polygon(face, fill=IRON_MID)
    draw.line([blade_point(0.16, 3.6), blade_point(0.42, 4.4),
               blade_point(0.66, 3.9), blade_point(0.98, 0.4)],
              fill=IRON_LIGHT, width=1)
    draw.line([blade_point(0.49, 5.2), blade_point(0.70, 4.5), tip],
              fill=STEEL_EDGE if energized else IRON_LIGHT, width=1)
    draw.line([blade_point(0.20, -0.5), blade_point(0.35, 0.7)], fill=BRONZE, width=1)
    draw.point(tip, fill=STEEL_EDGE)
    if energized:
        draw.line([blade_point(0.78, 3.1), tip], fill=(255, 244, 210, 255), width=1)
    return layer


def draw_grips(grip: tuple[float, float], tip: tuple[float, float]) -> Image.Image:
    layer = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    dx, dy = tip[0] - grip[0], tip[1] - grip[1]
    length = max(1.0, math.hypot(dx, dy))
    along = (dx / length, dy / length)
    across = (-along[1], along[0])

    def glove(center: tuple[float, float], scale: float) -> None:
        outline = [local_point(center, along, across, -3.7 * scale, -2.8 * scale),
                   local_point(center, along, across, 1.8 * scale, -3.4 * scale),
                   local_point(center, along, across, 4.0 * scale, -1.1 * scale),
                   local_point(center, along, across, 3.3 * scale, 2.6 * scale),
                   local_point(center, along, across, 0.4 * scale, 3.4 * scale),
                   local_point(center, along, across, -3.6 * scale, 2.2 * scale)]
        draw.polygon(outline, fill=IRON_DARK, outline=OUTLINE)
        plate = [local_point(center, along, across, -2.1 * scale, -1.9 * scale),
                 local_point(center, along, across, 1.2 * scale, -2.0 * scale),
                 local_point(center, along, across, 2.4 * scale, -0.4 * scale),
                 local_point(center, along, across, 0.8 * scale, 1.7 * scale),
                 local_point(center, along, across, -2.2 * scale, 1.3 * scale)]
        draw.polygon(plate, fill=BRONZE, outline=OUTLINE)
        draw.line([local_point(center, along, across, -1.7 * scale, -1.3 * scale),
                   local_point(center, along, across, 1.1 * scale, -1.4 * scale)],
                  fill=BRONZE_LIGHT, width=1)
        draw.line([local_point(center, along, across, 2.1 * scale, -1.4 * scale),
                   local_point(center, along, across, 2.5 * scale, 1.4 * scale)],
                  fill=IRON_LIGHT, width=1)

    glove(local_point(grip, along, across, -7.0), 1.0)
    glove(grip, 0.92)
    return layer


def split_body(body: Image.Image) -> dict[str, Image.Image]:
    names = ["Banner and back plate", "Greaves", "Armor and emblem", "Crenel helm"]
    layers = {name: Image.new("RGBA", body.size, (0, 0, 0, 0)) for name in names}
    pixels = body.load()
    targets = {name: layer.load() for name, layer in layers.items()}
    for y in range(CELL_H):
        for x in range(CELL_W):
            pixel = pixels[x, y]
            if pixel[3] == 0:
                continue
            if x < 39 and y >= 18:
                name = "Banner and back plate"
            elif y >= 47:
                name = "Greaves"
            elif y < 28 and x >= 34:
                name = "Crenel helm"
            else:
                name = "Armor and emblem"
            targets[name][x, y] = pixel
    return layers


def font(size: int) -> ImageFont.ImageFont:
    for path in (r"C:\Windows\Fonts\msyh.ttc", r"C:\Windows\Fonts\arial.ttf"):
        try:
            return ImageFont.truetype(path, size)
        except OSError:
            pass
    return ImageFont.load_default()


def make_preview(frames: list[Image.Image]) -> Image.Image:
    margin, panel_gap, row_gap, label_h = 18, 28, 7, 16
    panel_w = 4 * CELL_W
    panel_h = 6 * (CELL_H + label_h + row_gap)
    image = Image.new("RGBA", (margin * 2 + panel_w * 2 + panel_gap,
                                44 + panel_h + margin), (21, 23, 31, 255))
    draw = ImageDraw.Draw(image)
    draw.text((margin, 10), "DUNGEON · DARK · RIGHT", font=font(14), fill=(229, 210, 176, 255))
    right_x = margin + panel_w + panel_gap
    draw.text((right_x, 10), "BADLANDS · LIGHT · LEFT", font=font(14), fill=(229, 210, 176, 255))
    names = ["Idle I", "Draw", "Plain cut", "Settle", "Red I cue", "Red I cut",
             "Red II cue", "Red II cut", "Red III cue", "Red III cut", "Cancel", "Settle",
             "Charge", "Rush", "Skid", "Cancel", "Gold cue", "Impact", "Cancel", "Recover",
             "Brace", "Open vents", "Idle II", "Stagger"]
    dark_ground = (33, 37, 48, 255)
    light_ground = (203, 176, 143, 255)
    for index, frame in enumerate(frames):
        row, col = divmod(index, 4)
        y = 38 + row * (CELL_H + label_h + row_gap)
        left = margin + col * CELL_W
        right = right_x + col * CELL_W
        for x, ground, mirror in ((left, dark_ground, False), (right, light_ground, True)):
            cell_bg = Image.new("RGBA", (CELL_W, CELL_H), ground)
            bg_draw = ImageDraw.Draw(cell_bg)
            bg_draw.rectangle((0, 64, CELL_W - 1, CELL_H - 1), fill=dark_ground if x == left else (177, 145, 111, 255))
            bg_draw.line((0, 64, CELL_W - 1, 64), fill=(128, 137, 143, 255), width=1)
            if mirror:
                cell_bg.alpha_composite(frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT))
            else:
                cell_bg.alpha_composite(frame)
            image.alpha_composite(cell_bg, (x, y))
            draw.text((x + 3, y + CELL_H + 1), names[index], font=font(10), fill=(227, 225, 213, 255))
    return image


def make_before_after(old: Image.Image, new_frames: list[Image.Image]) -> Image.Image:
    chosen = [0, 2, 6, 9, 13, 17, 22, 23]
    captions = ["Idle I", "Plain hit", "Overhead cue", "Heavy cut", "Charge", "Ground impact", "Idle II", "Stagger"]
    margin, gap, panel_gap, top, label_h = 16, 8, 12, 28, 14
    cell_w, cell_h = CELL_W, CELL_H
    panel_width = 4 * cell_w + 3 * gap
    sheet = Image.new("RGBA", (margin * 2 + 2 * panel_width + panel_gap,
                                top + 2 * (cell_h + label_h + gap) + margin), (24, 26, 34, 255))
    draw = ImageDraw.Draw(sheet)
    draw.text((margin, 7), "BEFORE · existing", font=font(14), fill=(226, 209, 179, 255))
    right_start = margin + panel_width + panel_gap
    draw.text((right_start, 7), "AFTER · Rampart Warden", font=font(14), fill=(226, 209, 179, 255))
    for i, index in enumerate(chosen):
        row, col = divmod(i, 4)
        x_old = margin + col * (cell_w + gap)
        x_new = right_start + col * (cell_w + gap)
        y = top + row * (cell_h + label_h + gap)
        for x, frame in ((x_old, old.crop((index % 4 * CELL_W, index // 4 * CELL_H,
                                          (index % 4 + 1) * CELL_W, (index // 4 + 1) * CELL_H))),
                         (x_new, new_frames[index])):
            bg = Image.new("RGBA", (cell_w, cell_h), (35, 39, 50, 255))
            ImageDraw.Draw(bg).line((0, 64, CELL_W - 1, 64), fill=(127, 136, 145, 255), width=1)
            bg.alpha_composite(frame)
            sheet.alpha_composite(bg, (x, y))
            draw.text((x + 3, y + cell_h + 1), captions[i], font=font(10), fill=(225, 224, 215, 255))
    return sheet


def update_ora(frames: list[Image.Image], pose_layers: list[dict[str, Image.Image]], cue_sheet: Image.Image) -> None:
    with zipfile.ZipFile(ORA, "r") as source:
        old_entries = {item.filename: source.read(item.filename) for item in source.infolist()}
    xml = ET.fromstring(old_entries["stack.xml"])
    root_stack = next(child for child in xml if child.tag.endswith("stack"))
    old_pose_sources: set[str] = set()
    new_data: dict[str, bytes] = {}
    for group in root_stack:
        if not group.tag.endswith("stack"):
            continue
        name = group.attrib.get("name", "")
        if not name[:2].isdigit():
            continue
        index = int(name[:2])
        row, col = divmod(index, 4)
        parts = pose_layers[index]
        lookup = {
            "Banner and back plate": parts["Banner and back plate"],
            "Greaves": parts["Greaves"],
            "Armor and emblem": parts["Armor and emblem"],
            "Crenel helm": parts["Crenel helm"],
            "Breach Wedge": parts["Breach Wedge"],
            "Gauntlet and grip": parts["Gauntlet and grip"],
        }
        for layer in group:
            if not layer.tag.endswith("layer"):
                continue
            old_src = layer.attrib.get("src")
            if old_src:
                old_pose_sources.add(old_src)
            part_name = layer.attrib.get("name", "")
            image = lookup[part_name]
            new_src = f"data/rampart/{index:02d}-{part_name.lower().replace(' ', '-')}.png"
            layer.set("src", new_src)
            layer.set("x", str(col * CELL_W))
            layer.set("y", str(row * CELL_H))
            new_data[new_src] = png_bytes(image)

    merged = Image.new("RGBA", (384, 720), (0, 0, 0, 0))
    poses_sheet = Image.new("RGBA", (ATLAS_W, ATLAS_H), (0, 0, 0, 0))
    for index, frame in enumerate(frames):
        poses_sheet.alpha_composite(frame, ((index % 4) * CELL_W, (index // 4) * CELL_H))
    merged.alpha_composite(poses_sheet, (0, 0))
    merged.alpha_composite(cue_sheet.convert("RGBA"), (0, ATLAS_H))
    thumbnail = merged.copy()
    thumbnail.thumbnail((256, 480), Image.Resampling.NEAREST)

    xml_bytes = ET.tostring(xml, encoding="utf-8", xml_declaration=True)
    temp_path = ORA.with_suffix(".ora.tmp")
    with zipfile.ZipFile(temp_path, "w") as output:
        output.writestr("mimetype", old_entries["mimetype"], compress_type=zipfile.ZIP_STORED)
        skip = old_pose_sources | {"mimetype", "stack.xml", "mergedimage.png", "thumbnail.png"}
        for name, data in old_entries.items():
            if name in skip:
                continue
            output.writestr(name, data, compress_type=zipfile.ZIP_DEFLATED)
        output.writestr("stack.xml", xml_bytes, compress_type=zipfile.ZIP_DEFLATED)
        for name, data in new_data.items():
            output.writestr(name, data, compress_type=zipfile.ZIP_DEFLATED)
        output.writestr("mergedimage.png", png_bytes(merged), compress_type=zipfile.ZIP_DEFLATED)
        output.writestr("thumbnail.png", png_bytes(thumbnail), compress_type=zipfile.ZIP_DEFLATED)
    temp_path.replace(ORA)


def main() -> None:
    anchors = json.loads(ANCHORS_PATH.read_text(encoding="utf-8"))
    if anchors["cellSize"] != [CELL_W, CELL_H] or len(anchors["poses"]) != len(POSE_NAMES):
        raise RuntimeError("Pose anchor schema no longer matches the 96×80, 24-cell sprite")
    normalized_poses = {" ".join(key.split()): value for key, value in anchors["poses"].items()}

    base = add_rampart_mark(load_body())
    phase_two = phase_two_body(base)
    foot = anchors["footOrigin"]["right"]
    source_pivot = (foot[0] + 0.5, foot[1] + 0.5)
    source_face = (49.5, 17.5)
    target_pivot = source_pivot
    old_poses = Image.open(BEFORE_POSES).convert("RGBA") if BEFORE_POSES.exists() else None
    cue_sheet = Image.open(CUES).convert("RGBA")
    frames: list[Image.Image] = []
    pose_layers: list[dict[str, Image.Image]] = []

    for index, name in enumerate(POSE_NAMES):
        pose = normalized_poses[" ".join(name.split())]["right"]
        target_face = (pose["face"][0] + 0.5, pose["face"][1] + 0.5)
        body_source = phase_two if index >= 21 else base
        body = similar_transform(body_source, source_pivot, source_face, target_pivot, target_face)
        grip = (pose["grip"][0] + 0.5, pose["grip"][1] + 0.5)
        tip = (pose["bladeTip"][0] + 0.5, pose["bladeTip"][1] + 0.5)
        energized = index in {2, 5, 7, 9, 13, 17}
        weapon = draw_cleaver(grip, tip, energized)
        hands = draw_grips(grip, tip)
        frame = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
        frame.alpha_composite(body)
        frame.alpha_composite(weapon)
        frame.alpha_composite(hands)

        body_parts = split_body(body)
        pose_layers.append({
            **body_parts,
            "Breach Wedge": weapon,
            "Gauntlet and grip": hands,
        })
        frames.append(frame)

    sheet = Image.new("RGBA", (ATLAS_W, ATLAS_H), (0, 0, 0, 0))
    for index, frame in enumerate(frames):
        sheet.alpha_composite(frame, ((index % 4) * CELL_W, (index // 4) * CELL_H))
    sheet.save(POSES, optimize=True)
    make_preview(frames).save(ART / "rampart-warden-1x.png", optimize=True)
    if old_poses is not None:
        make_before_after(old_poses, frames).save(ART / "rampart-warden-before-after.png", optimize=True)

    helm = pose_layers[0]["Crenel helm"]
    helm_bounds = helm.getchannel("A").getbbox()
    if helm_bounds is None:
        raise RuntimeError("Idle I has no crown-helm pixels for the map icon")
    helm_crop = helm.crop(helm_bounds)
    head = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    head.alpha_composite(helm_crop, ((32 - helm_crop.width) // 2, (32 - helm_crop.height) // 2))
    head.save(HEAD, optimize=True)
    update_ora(frames, pose_layers, cue_sheet)

    print(f"Wrote {POSES} ({sheet.width}×{sheet.height})")
    print(f"Wrote {ORA} with 24 editable pose groups and preserved cue layers")
    print(f"Wrote {HEAD} ({head.width}×{head.height})")
    print(f"Wrote {ART / 'rampart-warden-1x.png'} and {ART / 'rampart-warden-before-after.png'}")


if __name__ == "__main__":
    main()
