from __future__ import annotations

from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZIP_DEFLATED, ZIP_STORED, ZipFile

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
REPO = ROOT.parents[2]
SOURCE = ROOT / "BreakwaterOriginalConcept.png"
TEXTURE = REPO / "src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterPoses.png"
HEAD_TEXTURE = REPO / "src/DrunkenTwinForms/Assets/Bosses/breakwater-helmsmith/BreakwaterHead.png"
STORYBOARD = ROOT / "BreakwaterStoryboard.png"
POSE_SOURCE = ROOT / "poses.ora"
HEAD_SOURCE = ROOT / "head.ora"
CELL_W, CELL_H = 144, 112
GRID_W, GRID_H = 4, 3
SHEET_W, SHEET_H = CELL_W * GRID_W, CELL_H * GRID_H
WHEEL_ANCHOR = (65, 89)
RAM_MOUTH = (138, 63)
TILLER_HAND = (64, 47)
BOILER_VENT = (76, 55)
RAM_TIPS = [138, 130, 141, 134, 132, 137, 141, 132, 130, 130, 132, 134]
RAM_CENTERS = [63, 63, 63, 63, 63, 63, 58, 63, 63, 63, 63, 63]
TILLER_HAND_SEALED = (64, 47)
TILLER_HAND_OPEN = (66, 44)

POSE_NAMES = [
    ["Patrol", "Cock ram", "Drive", "Retract"],
    ["Open hood", "Brace at tiller", "Hot drive", "Vent"],
    ["Brake", "Interrupted", "Cooldown", "Ready hot"],
]


def font(path: str, size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(path, size=size)


def make_binary_alpha(image: Image.Image, threshold: int = 128) -> Image.Image:
    image = image.convert("RGBA")
    alpha = Image.eval(image.getchannel("A"), lambda value: 255 if value >= threshold else 0)
    rgb = Image.merge("RGB", image.split()[:3])
    rgb = Image.composite(rgb, Image.new("RGB", image.size, (0, 0, 0)), alpha)
    return Image.merge("RGBA", (*rgb.split(), alpha))


def remove_single_pixel_specks(image: Image.Image) -> Image.Image:
    """Drop detached one-pixel artifacts after reduction; keep real connected highlights."""
    image = image.convert("RGBA")
    width, height = image.size
    data = bytearray(image.getchannel("A").tobytes())
    seen = bytearray(width * height)
    for start, value in enumerate(data):
        if not value or seen[start]:
            continue
        stack = [start]
        seen[start] = 1
        component = [start]
        while stack:
            index = stack.pop()
            x, y = index % width, index // width
            for ny in range(max(0, y - 1), min(height, y + 2)):
                row = ny * width
                for nx in range(max(0, x - 1), min(width, x + 2)):
                    neighbour = row + nx
                    if data[neighbour] and not seen[neighbour]:
                        seen[neighbour] = 1
                        stack.append(neighbour)
                        component.append(neighbour)
        if len(component) == 1:
            data[start] = 0
    alpha = Image.frombytes("L", (width, height), bytes(data))
    rgb = Image.merge("RGB", image.split()[:3])
    rgb = Image.composite(rgb, Image.new("RGB", image.size, (0, 0, 0)), alpha)
    return Image.merge("RGBA", (*rgb.split(), alpha))


def reduce_to_pixel_palette(image: Image.Image, colors: int = 64) -> Image.Image:
    image = make_binary_alpha(image, 128)
    alpha = image.getchannel("A")
    rgb = image.convert("RGB").quantize(
        colors=colors,
        method=Image.Quantize.MEDIANCUT,
        dither=Image.Dither.NONE,
    ).convert("RGB")
    rgb = Image.composite(rgb, Image.new("RGB", image.size, (0, 0, 0)), alpha)
    result = Image.merge("RGBA", (*rgb.split(), alpha))
    return remove_single_pixel_specks(result)


def add_ram_extension(cell: Image.Image, tip_x: int, center_y: int) -> Image.Image:
    """Rebuild the small forked chisel so cock/retract and drive frames read distinctly."""
    image = cell.copy().convert("RGBA")
    draw = ImageDraw.Draw(image)
    # The original cast head ends in a transparent bay beyond the front paddle wheel.
    # Clear only that bay; the original hull and wheel remain untouched.
    draw.rectangle((116, 51, 143, 70), fill=(0, 0, 0, 0))
    outline = (37, 29, 36, 255)
    bronze_dark = (92, 70, 43, 255)
    bronze = (183, 136, 69, 255)
    bronze_light = (231, 193, 109, 255)
    steel = (166, 176, 142, 255)
    steel_light = (221, 216, 162, 255)

    head_base = tip_x - 11
    draw.line((111, center_y, head_base - 2, center_y), fill=outline, width=6)
    draw.line((112, center_y - 1, head_base - 3, center_y - 1), fill=bronze, width=2)
    draw.line((112, center_y + 1, head_base - 3, center_y + 1), fill=bronze_dark, width=1)
    # Sliding sleeve, with a bright top lip and two visible locking rivets.
    draw.polygon([(109, center_y - 4), (114, center_y - 4), (117, center_y - 2), (117, center_y + 2), (114, center_y + 4), (109, center_y + 4)], fill=outline)
    draw.polygon([(110, center_y - 3), (114, center_y - 3), (116, center_y - 1), (116, center_y + 1), (114, center_y + 3), (110, center_y + 3)], fill=bronze)
    draw.line((111, center_y - 3, 114, center_y - 3), fill=bronze_light, width=1)
    draw.point((112, center_y), fill=steel_light)
    draw.point((115, center_y), fill=bronze_dark)

    # Two blunt wedge tines leave a clean notch through their center.
    upper = [(head_base, center_y - 5), (tip_x - 3, center_y - 6), (tip_x, center_y - 4), (tip_x - 3, center_y - 1), (head_base, center_y - 2)]
    lower = [(head_base, center_y + 2), (tip_x - 3, center_y + 1), (tip_x, center_y + 4), (tip_x - 3, center_y + 6), (head_base, center_y + 5)]
    draw.polygon(upper, fill=outline)
    draw.polygon(lower, fill=outline)
    draw.polygon([(head_base + 1, center_y - 4), (tip_x - 4, center_y - 5), (tip_x - 1, center_y - 4), (head_base + 1, center_y - 3)], fill=steel)
    draw.line((head_base + 1, center_y - 3, tip_x - 3, center_y - 3), fill=steel_light, width=1)
    draw.polygon([(head_base + 1, center_y + 3), (tip_x - 4, center_y + 2), (tip_x - 1, center_y + 4), (head_base + 1, center_y + 4)], fill=steel)
    draw.line((head_base + 1, center_y + 3, tip_x - 3, center_y + 3), fill=steel_light, width=1)
    draw.rectangle((head_base - 2, center_y - 4, head_base, center_y + 4), fill=bronze_dark, outline=outline)
    draw.point((head_base - 1, center_y - 3), fill=bronze_light)
    draw.point((head_base - 1, center_y + 3), fill=bronze_light)
    return image


def extract_form(source: Image.Image, box: tuple[int, int, int, int], wheel_mid_x: float) -> Image.Image:
    view = make_binary_alpha(source.crop(box), 128)
    bbox = view.getchannel("A").getbbox()
    if bbox is None:
        raise RuntimeError(f"No opaque art in source region {box}")
    view = view.crop(bbox)
    source_w, source_h = view.size
    target_w = 129
    scale = target_w / source_w
    target_h = max(1, round(source_h * scale))
    view = view.resize((target_w, target_h), Image.Resampling.LANCZOS)
    view = reduce_to_pixel_palette(view)

    # Anchor the midpoint between the two paddle-wheel axes at (65, 89).
    wheel_mid_in_crop = wheel_mid_x - bbox[0]
    x = round(WHEEL_ANCHOR[0] - wheel_mid_in_crop * scale)
    y = WHEEL_ANCHOR[1] - (target_h - 1)
    cell = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
    cell.alpha_composite(view, (x, y))
    return cell


def layer_name(row: int, column: int) -> str:
    english = POSE_NAMES[row][column]
    return f"P{row}[{column}] · {english}"


def write_ora(path: Path, merged: Image.Image, layers: list[tuple[str, Image.Image]], group_names: list[str]) -> None:
    image_node = ET.Element("image", {"version": "0.0.3", "w": str(merged.width), "h": str(merged.height), "name": path.stem})
    root_stack = ET.SubElement(image_node, "stack", {"name": path.stem})
    layer_index = 0
    data: dict[str, bytes] = {}
    for row, group_name in enumerate(group_names):
        group = ET.SubElement(root_stack, "stack", {
            "name": group_name,
            "opacity": "1.0",
            "visibility": "visible",
            "isolation": "isolate",
            "composite-op": "svg:src-over",
        })
        for name, layer_image in layers[row * 4:(row + 1) * 4]:
            key = f"data/layer{layer_index:02d}.png"
            layer_index += 1
            ET.SubElement(group, "layer", {
                "name": name,
                "src": key,
                "x": "0",
                "y": "0",
                "opacity": "1.0",
                "visibility": "visible",
                "composite-op": "svg:src-over",
            })
            from io import BytesIO
            buffer = BytesIO()
            layer_image.save(buffer, format="PNG", optimize=True)
            data[key] = buffer.getvalue()
    from io import BytesIO
    xml = ET.tostring(image_node, encoding="utf-8", xml_declaration=True)
    merged_buffer = BytesIO()
    merged.save(merged_buffer, format="PNG", optimize=True)
    thumb = merged.copy()
    thumb.thumbnail((256, 256), Image.Resampling.NEAREST)
    thumb_buffer = BytesIO()
    thumb.save(thumb_buffer, format="PNG", optimize=True)
    with ZipFile(path, "w") as archive:
        archive.writestr("mimetype", "image/openraster", compress_type=ZIP_STORED)
        archive.writestr("stack.xml", xml, compress_type=ZIP_DEFLATED)
        archive.writestr("mergedimage.png", merged_buffer.getvalue(), compress_type=ZIP_DEFLATED)
        archive.writestr("Thumbnails/thumbnail.png", thumb_buffer.getvalue(), compress_type=ZIP_DEFLATED)
        for key, content in data.items():
            archive.writestr(key, content, compress_type=ZIP_DEFLATED)


def export_assets() -> tuple[Image.Image, Image.Image]:
    concept = Image.open(SOURCE).convert("RGBA")
    sealed = extract_form(concept, (0, 0, 1080, concept.height), 427.0)
    opened = extract_form(concept, (1080, 0, concept.width, concept.height), 438.0)
    bases = [sealed] * 4 + [opened] * 4 + [sealed, sealed, opened, opened]
    selected = [add_ram_extension(base, RAM_TIPS[index], RAM_CENTERS[index]) for index, base in enumerate(bases)]
    atlas = Image.new("RGBA", (SHEET_W, SHEET_H), (0, 0, 0, 0))
    layers: list[tuple[str, Image.Image]] = []
    for index, cell in enumerate(selected):
        row, column = divmod(index, 4)
        x, y = column * CELL_W, row * CELL_H
        atlas.alpha_composite(cell, (x, y))
        layer = Image.new("RGBA", (SHEET_W, SHEET_H), (0, 0, 0, 0))
        layer.alpha_composite(cell, (x, y))
        layers.append((layer_name(row, column), layer))
    atlas.save(TEXTURE, optimize=True)
    write_ora(POSE_SOURCE, atlas, layers, ["I · Sealed boiler", "II · Open boiler", "III · Transition and branches"])

    # Map portrait: a close crop of the original helmsmith, reduced and palette-cleaned to 28×26.
    portrait_src = make_binary_alpha(concept.crop((265, 195, 355, 296)), 128)
    portrait_src = portrait_src.crop(portrait_src.getchannel("A").getbbox())
    portrait_src.thumbnail((28, 26), Image.Resampling.LANCZOS)
    portrait = reduce_to_pixel_palette(portrait_src, 40)
    icon = Image.new("RGBA", (28, 26), (0, 0, 0, 0))
    icon.alpha_composite(portrait, ((28 - portrait.width) // 2, (26 - portrait.height) // 2))
    icon.save(HEAD_TEXTURE, optimize=True)
    head_layer = Image.new("RGBA", (28, 26), (0, 0, 0, 0))
    head_layer.alpha_composite(icon)
    write_ora(HEAD_SOURCE, icon, [("Helmsmith portrait", head_layer)], ["Portrait"])
    return atlas, icon


def fit_with_alpha(image: Image.Image, bounds: tuple[int, int], *, upscale: bool = True) -> Image.Image:
    image = image.convert("RGBA")
    bbox = image.getchannel("A").getbbox()
    if bbox:
        image = image.crop(bbox)
    target_w, target_h = bounds
    scale = min(target_w / image.width, target_h / image.height)
    if not upscale:
        scale = min(scale, 1.0)
    size = (max(1, round(image.width * scale)), max(1, round(image.height * scale)))
    return image.resize(size, Image.Resampling.LANCZOS)


def make_storyboard(atlas: Image.Image, icon: Image.Image) -> None:
    concept = Image.open(SOURCE).convert("RGBA")
    sealed = make_binary_alpha(concept.crop((0, 0, 1080, concept.height)), 128)
    opened = make_binary_alpha(concept.crop((1080, 0, concept.width, concept.height)), 128)
    sealed = sealed.crop(sealed.getchannel("A").getbbox())
    opened = opened.crop(opened.getchannel("A").getbbox())

    width, height = 1240, 1300
    board = Image.new("RGB", (width, height), (18, 25, 32))
    draw = ImageDraw.Draw(board)
    cn = font("C:/Windows/Fonts/msyh.ttc", 24)
    cn_small = font("C:/Windows/Fonts/msyh.ttc", 16)
    en = font("C:/Windows/Fonts/segoeui.ttf", 14)
    title = font("C:/Windows/Fonts/msyh.ttc", 32)
    draw.rectangle((30, 28, 260, 34), fill=(105, 205, 177))
    draw.text((30, 48), "断潮舵匠", font=title, fill=(241, 233, 206))
    draw.text((30, 90), "BREAKWATER HELMSMITH · NATIVE PIXEL REVIEW", font=en, fill=(148, 193, 183))
    draw.text((894, 54), "576 × 336  |  4 × 3  |  144 × 112 / cell", font=en, fill=(183, 194, 197))

    draw.text((30, 133), "原创透明源图 · 两态母型", font=cn, fill=(235, 224, 197))
    draw.text((30, 164), "Original transparent concept · sealed / open boiler", font=en, fill=(145, 174, 177))
    panels = [(30, 193, 600, 382), (640, 193, 1210, 382)]
    for idx, (panel, source, label) in enumerate(zip(panels, (sealed, opened), ("合炉 / seated", "开炉 / braced"))):
        left, top, right, bottom = panel
        draw.rounded_rectangle(panel, radius=8, fill=(31, 44, 51), outline=(60, 83, 86), width=1)
        thumb = fit_with_alpha(source, (right - left - 28, bottom - top - 34))
        board_rgba = board.convert("RGBA")
        board_rgba.alpha_composite(thumb, (left + (right - left - thumb.width) // 2, top + 30 + (bottom - top - 30 - thumb.height) // 2))
        board = board_rgba.convert("RGB")
        draw = ImageDraw.Draw(board)
        draw.text((left + 12, top + 7), label, font=cn_small, fill=(226, 213, 178))

    row_tops = [408, 672, 936]
    row_labels = ["I · 合炉 / SEALED", "II · 开炉 / OPEN", "III · 刹车与撤销 / TRANSITION"]
    backgrounds = [(34, 45, 53), (156, 203, 192), (117, 118, 118)]
    labels = [["Patrol", "Cock ram", "Drive", "Retract"], ["Open", "Brace", "Hot drive", "Vent"], ["Brake", "Interrupted", "Cool", "Ready"]]
    scale = 2
    for row in range(3):
        top = row_tops[row]
        draw.text((30, top), row_labels[row], font=cn_small, fill=(230, 220, 196))
        for column in range(4):
            left = 16 + column * (CELL_W * scale + 12)
            cell_y = top + 30
            cell = atlas.crop((column * CELL_W, row * CELL_H, (column + 1) * CELL_W, (row + 1) * CELL_H))
            display = Image.new("RGBA", (CELL_W * scale, CELL_H * scale), (*backgrounds[row], 255))
            sprite = cell.resize((CELL_W * scale, CELL_H * scale), Image.Resampling.NEAREST)
            display.alpha_composite(sprite)
            board.paste(display.convert("RGB"), (left, cell_y))
            draw = ImageDraw.Draw(board)
            draw.rectangle((left, cell_y, left + CELL_W * scale - 1, cell_y + CELL_H * scale - 1), outline=(65, 79, 82), width=1)
            draw.text((left + 4, top + 9), labels[row][column], font=en, fill=(183, 196, 193))
            if column == 0:
                hand = TILLER_HAND_OPEN if row == 1 else TILLER_HAND_SEALED
                ram_tip = (RAM_TIPS[row * 4 + column], RAM_CENTERS[row * 4 + column])
                points = [(WHEEL_ANCHOR, (87, 231, 184)), (ram_tip, (249, 106, 110)), (hand, (254, 216, 104))]
                if row == 1:
                    points.append((BOILER_VENT, (138, 201, 250)))
                for (px, py), color in points:
                    cx, cy = left + px * scale, cell_y + py * scale
                    draw.ellipse((cx - 3, cy - 3, cx + 3, cy + 3), fill=color, outline=(13, 20, 23))
            if row == 1 and column == 2:
                px, py = RAM_TIPS[row * 4 + column], RAM_CENTERS[row * 4 + column]
                cx, cy = left + px * scale, cell_y + py * scale
                draw.ellipse((cx - 4, cy - 4, cx + 4, cy + 4), fill=(249, 106, 110), outline=(13, 20, 23))

    footer_y = 1200
    draw.line((30, footer_y - 10, 1210, footer_y - 10), fill=(54, 76, 79), width=1)
    draw.text((30, footer_y), "锚点检查", font=cn_small, fill=(230, 220, 196))
    draw.text((30, footer_y + 31), f"双轮底线 {WHEEL_ANCHOR}   ·   叉凿口 {RAM_MOUTH}–{(141, 63)}   ·   合炉握点 {TILLER_HAND_SEALED}   ·   开炉握点 {TILLER_HAND_OPEN}   ·   开炉排气 {BOILER_VENT}", font=cn_small, fill=(173, 193, 190))
    draw.text((30, footer_y + 61), "硬边透明 RGBA；低透明边污染经阈值清理，孤立单像素噪点已去除。", font=cn_small, fill=(145, 174, 177))
    icon_zoom = icon.resize((112, 104), Image.Resampling.NEAREST)
    board.paste(icon_zoom, (1090, footer_y - 4), icon_zoom)
    board.save(STORYBOARD, optimize=True)


def main() -> None:
    atlas, icon = export_assets()
    make_storyboard(atlas, icon)
    print(f"Wrote {TEXTURE.relative_to(REPO)} ({TEXTURE.stat().st_size} bytes)")
    print(f"Wrote {POSE_SOURCE.relative_to(REPO)} ({POSE_SOURCE.stat().st_size} bytes)")
    print(f"Wrote {HEAD_TEXTURE.relative_to(REPO)} ({HEAD_TEXTURE.stat().st_size} bytes)")
    print(f"Wrote {HEAD_SOURCE.relative_to(REPO)} ({HEAD_SOURCE.stat().st_size} bytes)")
    print(f"Wrote {STORYBOARD.relative_to(REPO)} ({STORYBOARD.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
