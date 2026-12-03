from pathlib import Path

from PIL import Image, ImageChops, ImageFilter


ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / "Tools"
ART = ROOT / "Assets/Faro/Art"


def frame(atlas, rect, anchor, canvas_size, baseline, resize_to, target, soft_edge):
    cell = atlas.crop(rect)
    alpha = cell.getchannel("A")
    core = alpha.point(lambda a: 255 if a > 140 else 0)
    box = core.getbbox()
    if not box:
        raise ValueError(f"No se encontró la pose {target}")
    cell.putalpha(ImageChops.multiply(alpha, core.filter(ImageFilter.MaxFilter(soft_edge))))
    canvas = Image.new("RGBA", canvas_size)
    canvas.paste(cell, (canvas.width // 2 - anchor, baseline - box[3]))
    canvas.resize(resize_to, Image.Resampling.NEAREST).save(ART / (target + ".png"))


vigia = Image.open(TOOLS / "Vigia-Movimiento.png").convert("RGBA")
for row, (prefix, anchors) in enumerate((
    ("VigiaPaso", (258, 251, 230)),
    ("VigiaCaida", (262, 255, 242)),
)):
    for column, anchor in enumerate(anchors):
        x, y = column * 512, row * 512
        frame(vigia, (x, y, x + 512, y + 512), anchor, (812, 467), 448,
              (200, 115), prefix + str(column), 23)

centinelas = Image.open(TOOLS / "Centinelas-Atlas.png").convert("RGBA")
edges = (0, 434, 838, 1320, 1774)
for row, (prefix, anchors) in enumerate((
    ("CentinelaAzul", (249, 669, 1150, 1529)),
    ("CentinelaRojo", (250, 660, 1132, 1550)),
)):
    top, bottom = ((0, 449), (449, 887))[row]
    for column, (anchor, action) in enumerate(zip(anchors, ("Idle", "Paso", "Ataque", "Caida"))):
        x = edges[column]
        frame(centinelas, (x, top, edges[column + 1], bottom), anchor - x, (638, 426), 407,
              (102, 68), prefix + action, 15)

npcs = Image.open(TOOLS / "NPC-Atlas.png").convert("RGBA")
for row, (name, anchors) in enumerate((("Iria", (331, 840)), ("Nuno", (331, 846)))):
    for column, anchor in enumerate(anchors):
        x, y = column * 608, row * 646
        frame(npcs, (x, y, x + 608, y + 646), anchor - x, (806, 700), 674,
              (75, 65), name + ("Idle" if column == 0 else "Habla"), 13)
