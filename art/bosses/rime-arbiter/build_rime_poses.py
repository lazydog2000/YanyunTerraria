from __future__ import annotations

import json
import hashlib
import math
import re
import zipfile
from dataclasses import dataclass
from pathlib import Path
from xml.etree import ElementTree as ET

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[3]
ART = Path(__file__).resolve().parent
ASSETS = ROOT / "src/DrunkenTwinForms/Assets/Bosses"
LOCAL_PREVIEWS = Path(r"D:/Project/YanyunTerraria/.local/yanyun-boss-art-20261201/previews")
CONCEPT = ART / "rime-arbiter-concept.png"
CELL_W, CELL_H = 144, 160
COLS, ROWS = 4, 7
ATLAS_W, ATLAS_H = CELL_W * COLS, CELL_H * ROWS
SCALE = 4
FOOT_Y = 128
FOOT_X = {"veil": 84, "rime": 88}
WEAPON_GRIP = (88, 64)
WEAPON_MOTION = {
    # Orient the double-hook pole from the actual hand grip into each live box.
    # Angles use the same screen-space convention as transform_layer().
    2: (-70, .90), 4: (-70, .90), 5: (-70, .90), 8: (-70, .90), 9: (-70, .90),
    6: (-10, .90), 7: (-55, .90), 10: (-10, .90), 11: (-55, .90),
}

INK = (22, 32, 47, 255)
NAVY = (34, 47, 67, 255)
MID = (53, 76, 101, 255)
SLATE = (79, 108, 130, 255)
BLUE = (106, 146, 164, 255)
ICE = (164, 216, 226, 255)
PALE = (224, 240, 238, 255)
GLOW = (117, 225, 237, 255)
GOLD_DARK = (99, 74, 59, 255)
GOLD = (192, 153, 91, 255)
GOLD_LIT = (231, 201, 137, 255)
WOOD = (70, 42, 55, 255)
TRANSPARENT = (0, 0, 0, 0)


@dataclass(frozen=True)
class Pose:
    index: int
    name: str
    aspect: str
    angle: float = 0.0
    sx: float = 1.0
    sy: float = 1.0

    @property
    def col(self) -> int:
        return self.index % COLS

    @property
    def row(self) -> int:
        return self.index // COLS


# 4×7 frame responsibilities follow RimeArbiterBoss.Drawing.cs Pose(). Cell 22 is a
# storyboard-only Gold/cancel pose and is not currently selected by the live PreDraw path.
POSES = [
    Pose(0, "Veil idle", "veil"),
    Pose(1, "Plain draw / Veil gold warning", "veil", 3, 1.00, .98),
    Pose(2, "Plain hook / Veil plain impact", "veil", -2, .88, .98),
    Pose(3, "Veil settle / exhausted", "veil", -3, 1.00, .98),
    Pose(4, "Veil low hook warning", "veil", 5, 1.00, .97),
    Pose(5, "Veil low hook impact", "veil", 12, 1.04, .94),
    Pose(6, "Veil high hook warning", "veil", 18, .99, 1.00),
    Pose(7, "Veil high hook impact", "veil", 24, 1.02, .97),
    Pose(8, "Rime low hook warning", "rime", 5, 1.00, .97),
    Pose(9, "Rime low hook impact", "rime", 12, 1.04, .94),
    Pose(10, "Rime high hook warning", "rime", 18, .99, 1.00),
    Pose(11, "Rime high hook impact", "rime", 24, 1.02, .97),
    Pose(12, "Frost seed", "rime", 4, 1.00, .86),
    Pose(13, "Frost spread", "rime", 4, 1.03, .82),
    Pose(14, "Frost hold", "rime", 0, 1.00, 1.00),
    Pose(15, "Frost clear", "rime", 4, .99, .98),
    Pose(16, "Aspect fold", "veil", 0, .84, .82),
    Pose(17, "Aspect cocoon", "veil", 0, .70, .70),
    Pose(18, "Aspect open", "rime", 4, 1.02, 1.06),
    Pose(19, "Rime idle", "rime"),
    Pose(20, "Rime gold warning", "rime", 3, 1.00, .98),
    Pose(21, "Rime gold impact", "rime", 4, 1.04, .91),
    Pose(22, "Rime gold cancel", "rime", 4, 1.00, .97),
    Pose(23, "Rime gold recover", "rime", 4, .99, .98),
    Pose(24, "Veil red cancel", "veil", 10, 1.00, .96),
    Pose(25, "Rime red cancel", "rime", 10, 1.00, .96),
    Pose(26, "Rime red recover", "rime", -2, 1.00, .98),
    Pose(27, "Rime stagger", "rime", 22, .97, .88),
]


def quantize_pixel_art(image: Image.Image, colors: int = 64) -> Image.Image:
    rgba = image.convert("RGBA")
    alpha = rgba.getchannel("A").point(lambda v: 255 if v >= 64 else 0)
    rgb = rgba.convert("RGB").quantize(colors=colors, method=Image.Quantize.MEDIANCUT,
                                       dither=Image.Dither.NONE).convert("RGB")
    result = rgb.convert("RGBA")
    result.putalpha(alpha)
    return result


def extract_master(source: Image.Image, aspect: str) -> Image.Image:
    half_w = source.width // 2
    x0, x1 = (0, half_w) if aspect == "veil" else (half_w, source.width)
    half = source.crop((x0, 0, x1, source.height))
    opaque_bounds = half.getchannel("A").point(lambda v: 255 if v >= 220 else 0).getbbox()
    if opaque_bounds is None:
        raise RuntimeError(f"No opaque character found in {aspect} half")
    crop = half.crop(opaque_bounds)
    w = round(crop.width * 112 / crop.height)
    crop = crop.resize((w, 112), Image.Resampling.LANCZOS)
    # The alpha mask has real transparency outside the painted silhouette. A binary
    # threshold drops the generator's faint fringe while preserving the thin veil edge.
    crop = quantize_pixel_art(crop)
    cell = Image.new("RGBA", (CELL_W, CELL_H), TRANSPARENT)
    source_foot_x = 41 if aspect == "veil" else 42
    target_x = FOOT_X[aspect]
    cell.alpha_composite(crop, (target_x - source_foot_x, FOOT_Y - 111))
    return cell


def erase_staff_from_body(body: Image.Image) -> Image.Image:
    """Remove the concept staff from attack bodies while retaining the hand."""
    result = body.copy()
    mask = Image.new("L", body.size, 0)
    m = ImageDraw.Draw(mask)
    shaft = [(46, 99), (57, 87), (72, 75), (88, 64), (103, 51), (116, 40)]
    m.line(shaft, fill=255, width=5, joint="curve")
    # Keep the drawn fingers and ferrule at the grip; the replacement shaft passes
    # through this small hand patch in the attack layer.
    m.ellipse((83, 59, 93, 69), fill=0)
    mask_data = mask.load()
    source = body.load()
    out = result.load()
    # The underlying fabric is continuous across the narrow pole. Sample along
    # both sides of its diagonal and reconstruct one native pixel at a time.
    nx, ny = .64, .77
    for y in range(body.height):
        for x in range(body.width):
            if not mask_data[x, y]:
                continue
            for distance in (6, 7, 8):
                ax, ay = round(x + nx * distance), round(y + ny * distance)
                bx, by = round(x - nx * distance), round(y - ny * distance)
                if not (0 <= ax < body.width and 0 <= ay < body.height
                        and 0 <= bx < body.width and 0 <= by < body.height):
                    continue
                if mask_data[ax, ay] or mask_data[bx, by]:
                    continue
                ca, cb = source[ax, ay], source[bx, by]
                if ca[3] and cb[3]:
                    out[x, y] = tuple((ca[i] + cb[i] + 1) // 2 for i in range(4))
                elif ca[3] or cb[3]:
                    out[x, y] = ca if ca[3] else cb
                else:
                    out[x, y] = TRANSPARENT
                break
    # On the moving pose the old diagonal pole projects into empty space above
    # the retained grip. Clear this exterior fringe without touching the sleeve.
    ImageDraw.Draw(result).polygon(
        [(106, 35), (129, 35), (129, 60), (103, 61), (99, 58), (96, 55), (97, 51), (103, 43)],
        fill=TRANSPARENT,
    )
    return result


def prepare_weapon_layers(master: Image.Image, aspect: str) -> tuple[Image.Image, Image.Image, Image.Image, Image.Image]:
    body = master.copy()
    # Remove the small disconnected top blade from the generated concept; redraw a
    # compact continuous fork-and-crescent in a separate editable layer below.
    clear = ImageDraw.Draw(body)
    clear.rectangle((111, 14, 141, 43), fill=TRANSPARENT)
    overlay = Image.new("RGBA", (CELL_W, CELL_H), TRANSPARENT)
    d = ImageDraw.Draw(overlay)

    # Long-pole terminal meets the upper shoulder at a closed socket. The parallel
    # edge pixels make the line continuous after in-game scaling and mirroring.
    start_x = 111 if aspect == "veil" else 114
    shaft = [(start_x, 40), (115, 36), (119, 31), (121, 28)]
    d.line(shaft, fill=INK, width=5, joint="curve")
    d.line(shaft, fill=WOOD, width=3, joint="curve")
    d.line([(start_x + 1, 39), (116, 35), (120, 30)], fill=GOLD_LIT, width=1)
    # Two angled shoulders and a ferrule retain the weapon's folded profile.
    d.line([(116, 34), (120, 37), (124, 30)], fill=INK, width=4, joint="curve")
    d.line([(116, 34), (120, 37), (124, 30)], fill=SLATE, width=2, joint="curve")
    d.line([(118, 33), (120, 34), (123, 29)], fill=ICE, width=1)
    d.line([(119, 31), (121, 28)], fill=GOLD_DARK, width=5)
    d.line([(119, 31), (121, 28)], fill=GOLD_LIT, width=2)

    # Broken crescent: one continuous outer C, a separate inset edge and a small
    # deliberate gap at the throat. The exposed end at (134, 25) is the upper cue tip.
    outer = [(120, 29), (118, 26), (119, 22), (122, 19), (126, 18),
             (130, 20), (133, 23), (134, 26)]
    d.line(outer, fill=INK, width=5, joint="curve")
    d.line(outer, fill=SLATE, width=3, joint="curve")
    inner = [(120, 29), (123, 27), (125, 24), (128, 22), (131, 23)]
    d.line(inner, fill=INK, width=3, joint="curve")
    d.line(inner, fill=PALE, width=1, joint="curve")
    d.point((134, 26), fill=PALE)
    d.point((130, 20), fill=GLOW)

    # The short opposing hook is brought forward of the long veil so low beats have
    # an actual, visible endpoint instead of a cue attached to empty cloth.
    butt = [(57, 86), (52, 90), (47, 94), (44, 98)]
    d.line(butt, fill=INK, width=4, joint="curve")
    d.line(butt, fill=WOOD, width=2, joint="curve")
    d.line([(57, 85), (52, 89), (47, 93)], fill=GOLD_LIT, width=1)
    small_outer = [(44, 98), (40, 96), (37, 98), (36, 101), (38, 104), (42, 104), (45, 101)]
    d.line(small_outer, fill=INK, width=4, joint="curve")
    d.line(small_outer, fill=SLATE, width=2, joint="curve")
    d.line([(40, 98), (38, 100), (39, 102), (42, 102)], fill=PALE, width=1, joint="curve")
    d.point((36, 101), fill=PALE)
    d.line([(48, 93), (51, 95)], fill=GOLD_DARK, width=4)
    d.line([(48, 93), (51, 95)], fill=GOLD_LIT, width=2)

    # Attack frames carry the whole staff on its own layer so the same weapon can
    # turn from the high guard into a forward low sweep without leaving a duplicate
    # concept shaft behind. The hand and its grip wrap stay in the body.
    full_weapon = overlay.copy()
    fd = ImageDraw.Draw(full_weapon)
    shaft = [(56, 87), (72, 75), (88, 64), (103, 51), (117, 37), (121, 28)]
    fd.line(shaft, fill=INK, width=5, joint="curve")
    fd.line(shaft, fill=WOOD, width=3, joint="curve")
    fd.line([(59, 85), (73, 74), (88, 63), (104, 50), (117, 37)],
            fill=GOLD_DARK, width=2, joint="curve")
    fd.line([(60, 84), (74, 73), (89, 62), (104, 49), (116, 37)],
            fill=GOLD_LIT, width=1, joint="curve")
    moving_body = erase_staff_from_body(body)
    return body, overlay, moving_body, full_weapon


def transform_layer(layer: Image.Image, pose: Pose) -> Image.Image:
    big = layer.resize((CELL_W * SCALE, CELL_H * SCALE), Image.Resampling.NEAREST)
    cx, cy = FOOT_X[pose.aspect] * SCALE, FOOT_Y * SCALE
    sx, sy = pose.sx, pose.sy
    affine = (1 / sx, 0, cx * (1 - 1 / sx), 0, 1 / sy, cy * (1 - 1 / sy))
    big = big.transform(big.size, Image.Transform.AFFINE, affine, Image.Resampling.NEAREST,
                        fillcolor=TRANSPARENT)
    big = big.rotate(pose.angle, resample=Image.Resampling.NEAREST, center=(cx, cy),
                     expand=False, fillcolor=TRANSPARENT)
    small = big.resize((CELL_W, CELL_H), Image.Resampling.NEAREST)
    return small


def transform_point(point: tuple[int, int], pose: Pose) -> tuple[int, int]:
    px, py = FOOT_X[pose.aspect], FOOT_Y
    x = px + (point[0] - px) * pose.sx
    y = py + (point[1] - py) * pose.sy
    rad = math.radians(pose.angle)
    dx, dy = x - px, y - py
    return round(px + dx * math.cos(rad) + dy * math.sin(rad)), \
        round(py - dx * math.sin(rad) + dy * math.cos(rad))


def rotate_point_about(point: tuple[int, int], center: tuple[int, int], degrees: float,
                       scale: float = 1.0) -> tuple[int, int]:
    dx, dy = point[0] - center[0], point[1] - center[1]
    rad = math.radians(degrees)
    return (round(center[0] + (dx * math.cos(rad) + dy * math.sin(rad)) * scale),
            round(center[1] + (-dx * math.sin(rad) + dy * math.cos(rad)) * scale))


def transform_weapon_point(point: tuple[int, int], pose: Pose) -> tuple[int, int]:
    transformed = transform_point(point, pose)
    if pose.index not in WEAPON_MOTION:
        return transformed
    grip = transform_point(WEAPON_GRIP, pose)
    target_angle, scale = WEAPON_MOTION[pose.index]
    return rotate_point_about(transformed, grip, target_angle - pose.angle, scale)


def rotate_layer_about(layer: Image.Image, center: tuple[int, int], degrees: float,
                       scale: float) -> Image.Image:
    big = layer.resize((CELL_W * SCALE, CELL_H * SCALE), Image.Resampling.NEAREST)
    cx, cy = center[0] * SCALE, center[1] * SCALE
    if scale != 1.0:
        affine = (1 / scale, 0, cx * (1 - 1 / scale), 0, 1 / scale, cy * (1 - 1 / scale))
        big = big.transform(big.size, Image.Transform.AFFINE, affine, Image.Resampling.NEAREST,
                            fillcolor=TRANSPARENT)
    big = big.rotate(degrees, resample=Image.Resampling.NEAREST, center=(cx, cy),
                     expand=False, fillcolor=TRANSPARENT)
    return big.resize((CELL_W, CELL_H), Image.Resampling.NEAREST)


def cell_image(path: Path, tile: tuple[int, int]) -> Image.Image:
    atlas = Image.open(path).convert("RGBA")
    x, y = tile
    return atlas.crop((x * CELL_W, y * CELL_H, (x + 1) * CELL_W, (y + 1) * CELL_H))


def write_ora(path: Path, pose_layers: list[tuple[Pose, Image.Image, Image.Image]], merged: Image.Image):
    root = ET.Element("image", {"w": str(ATLAS_W), "h": str(ATLAS_H),
                                "name": "Rime Arbiter Pose Atlas", "version": "0.0.3"})
    stack = ET.SubElement(root, "stack")
    files: list[tuple[str, Image.Image]] = []
    for pose, base, weapon in pose_layers:
        group = ET.Element("stack", {"name": f"{pose.index:02d} {pose.name}",
                                      "composite-op": "svg:src-over", "isolation": "isolate",
                                      "opacity": "1.0", "visibility": "visible"})
        for layer_name, layer_image in (("Weapon continuity / cue anchors", weapon),
                                        ("Pixelized concept pose", base)):
            src = f"data/frame-{pose.index:02d}-{len(files):03d}.png"
            files.append((src, layer_image))
            ET.SubElement(group, "layer", {"name": layer_name, "src": src,
                                             "x": str(pose.col * CELL_W), "y": str(pose.row * CELL_H),
                                             "opacity": "1.0", "visibility": "visible",
                                             "composite-op": "svg:src-over"})
        stack.append(group)
    xml = ET.tostring(root, encoding="utf-8", xml_declaration=True)
    thumbnail = merged.copy()
    thumbnail.thumbnail((256, 256), Image.Resampling.NEAREST)
    with zipfile.ZipFile(path, "w") as archive:
        archive.writestr("mimetype", "image/openraster", compress_type=zipfile.ZIP_STORED)
        archive.writestr("stack.xml", xml, compress_type=zipfile.ZIP_DEFLATED)
        archive.writestr("mergedimage.png", image_bytes(merged), compress_type=zipfile.ZIP_STORED)
        archive.writestr("Thumbnails/thumbnail.png", image_bytes(thumbnail), compress_type=zipfile.ZIP_STORED)
        for name, image in files:
            archive.writestr(name, image_bytes(image), compress_type=zipfile.ZIP_STORED)


def image_bytes(image: Image.Image) -> bytes:
    import io
    buffer = io.BytesIO()
    image.save(buffer, format="PNG", optimize=True)
    return buffer.getvalue()


def make_preview(atlas: Image.Image, path: Path, scale: int = 2):
    panel = Image.new("RGBA", atlas.size, (37, 51, 69, 255))
    panel.alpha_composite(atlas)
    light = Image.new("RGBA", atlas.size, (232, 239, 235, 255))
    light.alpha_composite(atlas)
    paired = Image.new("RGBA", (atlas.width * 2, atlas.height), (0, 0, 0, 255))
    paired.alpha_composite(panel, (0, 0))
    paired.alpha_composite(light, (atlas.width, 0))
    if scale > 1:
        paired = paired.resize((paired.width * scale, paired.height * scale), Image.Resampling.NEAREST)
    paired.save(path)


def validate_outputs(atlas: Image.Image, head: Image.Image,
                     pose_layers: list[tuple[Pose, Image.Image, Image.Image]]) -> dict:
    checks = []
    if atlas.size != (576, 1120) or len(pose_layers) != 28:
        raise AssertionError(f"Unexpected pose atlas {atlas.size} / {len(pose_layers)} frames")
    checks.append({"name": "4x7 pose atlas is 576x1120", "passed": True})
    if head.size != (30, 30):
        raise AssertionError(f"Unexpected head texture size {head.size}")
    checks.append({"name": "Head texture is 30x30", "passed": True})

    for pose, base, weapon in pose_layers:
        frame = base.copy()
        frame.alpha_composite(weapon)
        alpha_values = set(frame.getchannel("A").tobytes())
        if not alpha_values.issubset({0, 255}):
            raise AssertionError(f"Frame {pose.index} has non-binary alpha")
        bbox = frame.getchannel("A").getbbox()
        if bbox is None or bbox[0] < 0 or bbox[1] < 0 or bbox[2] > CELL_W or bbox[3] > CELL_H:
            raise AssertionError(f"Frame {pose.index} is empty or clipped: {bbox}")
        mirrored = frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        mb = mirrored.getchannel("A").getbbox()
        expected = (CELL_W - bbox[2], bbox[1], CELL_W - bbox[0], bbox[3])
        if mb != expected:
            raise AssertionError(f"Frame {pose.index} mirror bounds {mb} != {expected}")
        for name, point in (("upper", transform_weapon_point((134, 26), pose)),
                            ("lower", transform_weapon_point((36, 101), pose))):
            x, y = point
            if not (0 <= x < CELL_W and 0 <= y < CELL_H):
                raise AssertionError(f"Frame {pose.index} {name} endpoint outside cell: {point}")
            visible = any(weapon.getchannel("A").getpixel((xx, yy)) > 0
                          for yy in range(max(0, y - 2), min(CELL_H, y + 3))
                          for xx in range(max(0, x - 2), min(CELL_W, x + 3)))
            if not visible:
                raise AssertionError(f"Frame {pose.index} {name} weapon endpoint is not visible: {point}")
    checks.append({"name": "28 frames have binary alpha, bounded mirrors, and visible hook endpoints", "passed": True})

    for index in (2, 4, 5, 8, 9):
        pose = POSES[index]
        x, y = transform_weapon_point((134, 26), pose)
        dx, dy = x - FOOT_X[pose.aspect], y - FOOT_Y
        if not (24 <= dx <= 116 and -49 <= dy <= -3):
            raise AssertionError(f"Low-hook/plain pose {index} endpoint outside HookBounds: {(dx, dy)}")
    for index in (7, 11):
        pose = POSES[index]
        x, y = transform_weapon_point((134, 26), pose)
        dx, dy = x - FOOT_X[pose.aspect], y - FOOT_Y
        if not (24 <= dx <= 116 and -84 <= dy <= -28):
            raise AssertionError(f"High-hook impact {index} endpoint outside HookBounds: {(dx, dy)}")
    for index in (6, 10):
        pose = POSES[index]
        x, y = transform_weapon_point((134, 26), pose)
        dx, dy = x - FOOT_X[pose.aspect], y - FOOT_Y
        if not (24 <= dx <= 116 and dy < -84):
            raise AssertionError(f"High-hook prep {index} should remain forward and high: {(dx, dy)}")
    checks.append({"name": "Low/high blade endpoints fit the live warning and impact bounds", "passed": True})

    drawing_path = ROOT / "src/DrunkenTwinForms/Content/NPCs/Bosses/RimeArbiterBoss.Drawing.cs"
    drawing = drawing_path.read_text(encoding="utf-8")
    for index in (2, 4, 5, 6, 7, 8, 9, 10, 11):
        pose = POSES[index]
        x, y = transform_weapon_point((134, 26), pose)
        low = index in (4, 5, 8, 9)
        is_low = low
        expected = rf"\({index}, {'true' if is_low else 'false'}\)\s*=>\s*new\({x},\s*{y}\)"
        if re.search(expected, drawing) is None:
            raise AssertionError(f"Drawing.cs HookTip for pose {index} does not match {(x, y)}")
    if "CueCellWidth = 96" not in drawing or "CueCellHeight = 80" not in drawing \
            or "new Rectangle(cell % 4 * CueCellWidth, cell / 4 * CueCellHeight" not in drawing:
        raise AssertionError("DrawCueCell no longer samples independent 96x80 cue cells")
    if "SpriteEffects.FlipHorizontally" not in drawing:
        raise AssertionError("Pose/cue mirroring was removed")
    checks.append({"name": "Drawing.cs blade anchors, 96x80 cue sampling, and mirror path match", "passed": True})

    cues_path = ASSETS / "RimeArbiterCues.png"
    cues = Image.open(cues_path).convert("RGBA")
    if cues.size != (384, 240):
        raise AssertionError(f"Cue atlas must remain 384x240, got {cues.size}")
    cues_hash = hashlib.sha256(cues_path.read_bytes()).hexdigest()
    checks.append({"name": "Existing 96x80 cue atlas remains 384x240", "passed": True,
                   "sha256": cues_hash})

    with zipfile.ZipFile(ART / "rime-arbiter.ora") as archive:
        xml = ET.fromstring(archive.read("stack.xml"))
        groups = xml.find("stack").findall("stack")
        layer_count = sum(len(group.findall("layer")) for group in groups)
        if len(groups) != 28 or layer_count != 56:
            raise AssertionError(f"ORA has {len(groups)} pose groups and {layer_count} layers")
    checks.append({"name": "Layered OpenRaster contains 28 pose groups and 56 component layers", "passed": True})
    return {"poseAtlas": list(atlas.size), "frames": len(pose_layers), "head": list(head.size),
            "cueAtlas": list(cues.size), "cueSha256": cues_hash,
            "oraGroups": 28, "oraLayers": 56, "checks": checks}


def main():
    LOCAL_PREVIEWS.mkdir(parents=True, exist_ok=True)
    source = Image.open(CONCEPT).convert("RGBA")
    masters = {aspect: extract_master(source, aspect) for aspect in ("veil", "rime")}
    parts = {aspect: prepare_weapon_layers(master, aspect) for aspect, master in masters.items()}
    pose_layers = []
    atlas = Image.new("RGBA", (ATLAS_W, ATLAS_H), TRANSPARENT)
    anchor_report = {
        "schemaVersion": 2,
        "cellSize": [CELL_W, CELL_H],
        "nativeScale": 1,
        "footOrigin": {
            "veil": {"right": [FOOT_X["veil"], FOOT_Y], "left": [CELL_W - 1 - FOOT_X["veil"], FOOT_Y]},
            "rime": {"right": [FOOT_X["rime"], FOOT_Y], "left": [CELL_W - 1 - FOOT_X["rime"], FOOT_Y]},
        },
        "weaponTips": {},
        "poseMap": [],
        "cueContract": {"cellSize": [96, 80], "atlasSize": [384, 240],
                        "bodyCueOriginsUnchanged": True},
    }
    for pose in POSES:
        master_body, master_weapon, moving_body, full_weapon = parts[pose.aspect]
        is_moving = pose.index in WEAPON_MOTION
        body = transform_layer(moving_body if is_moving else master_body, pose)
        weapon = transform_layer(full_weapon if is_moving else master_weapon, pose)
        if is_moving:
            grip = transform_point(WEAPON_GRIP, pose)
            target_angle, weapon_scale = WEAPON_MOTION[pose.index]
            weapon = rotate_layer_about(weapon, grip, target_angle - pose.angle, weapon_scale)
        composite = body.copy()
        composite.alpha_composite(weapon)
        x, y = pose.col * CELL_W, pose.row * CELL_H
        atlas.alpha_composite(composite, (x, y))
        pose_layers.append((pose, body, weapon))
        upper = transform_weapon_point((134, 26), pose)
        lower = transform_weapon_point((36, 101), pose)
        anchor_report["weaponTips"][str(pose.index)] = {
            "name": pose.name,
            "aspect": pose.aspect,
            "upper": list(upper),
            "lower": list(lower),
            "rightFoot": [FOOT_X[pose.aspect], FOOT_Y],
            "leftFoot": [CELL_W - 1 - FOOT_X[pose.aspect], FOOT_Y],
            "angle": pose.angle,
            "scale": [pose.sx, pose.sy],
        }
        anchor_report["poseMap"].append({"cell": pose.index, "grid": [pose.col, pose.row],
                                         "name": pose.name, "aspect": pose.aspect})

    art_png = ART / "rime-arbiter-poses.png"
    game_png = ASSETS / "RimeArbiterPoses.png"
    atlas.save(art_png)
    atlas.save(game_png)
    # Head is taken from the same pixelized Veil source frame as the game sprite.
    head = masters["veil"].crop((69, 8, 99, 38))
    head.save(ASSETS / "RimeArbiterHead.png")
    (ART / "anchors.json").write_text(json.dumps(anchor_report, ensure_ascii=False, indent=2) + "\n",
                                      encoding="utf-8")
    write_ora(ART / "rime-arbiter.ora", pose_layers, atlas)
    validation = validate_outputs(atlas, head, pose_layers)
    (LOCAL_PREVIEWS / "rime-arbiter-pixel-validation.json").write_text(
        json.dumps(validation, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    make_preview(atlas, ART / "rime-arbiter-1x.png", scale=1)
    make_preview(atlas, LOCAL_PREVIEWS / "rime-arbiter-after-4x.png", scale=4)
    make_preview(atlas, LOCAL_PREVIEWS / "rime-arbiter-after-1x.png", scale=1)
    masters["veil"].save(LOCAL_PREVIEWS / "rime-arbiter-veil-master.png")
    masters["rime"].save(LOCAL_PREVIEWS / "rime-arbiter-rime-master.png")
    print(f"pose-atlas={atlas.size} head={head.size} frames={len(POSES)}; checks={len(validation['checks'])}")
    print(f"art={art_png}\ngame={game_png}\nora={ART / 'rime-arbiter.ora'}")
    for key in (4, 5, 6, 7, 8, 9, 10, 11, 24, 25):
        print(f"tip[{key}] upper={anchor_report['weaponTips'][str(key)]['upper']} lower={anchor_report['weaponTips'][str(key)]['lower']}")


if __name__ == "__main__":
    main()
