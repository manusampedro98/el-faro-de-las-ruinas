from pathlib import Path
from random import Random

from PIL import Image, ImageDraw


ART = Path(__file__).resolve().parents[1] / "Assets/Faro/Art"

for index, cap in enumerate((7, 11, 6)):
    rng = Random(437 + index)
    column = Image.new("RGBA", (30, 66))
    d = ImageDraw.Draw(column)
    d.polygon([(2,65),(2,59),(5,56),(5,cap+7),(8,cap+6),(8,cap+2),
               (11,cap+2),(11,cap),(19,cap),(19,cap+3),(23,cap+3),
               (23,cap+8),(25,cap+8),(25,56),(28,59),(28,65)], fill="#322b45")
    d.polygon([(7,58),(8,cap+9),(11,cap+5),(19,cap+5),(20,cap+8),(20,59)], fill="#4a3b54")
    d.polygon([(20,cap+8),(24,cap+9),(24,57),(21,59)], fill="#382f47")
    d.line((8,cap+7,18,cap+7),fill="#8d646a")
    d.line((7,cap+8,7,56),fill="#6e5265")
    for y in range(cap+10,58,8):
        d.line((8,y,23,y), fill="#302b45")
        d.line((8,y+1,19,y+1),fill="#655062")
        notch = rng.randrange(11,19)
        d.line((notch,y+2,notch,y+5), fill="#3b304a")
        for i in range(3):
            x = rng.randrange(8,20)
            d.point((x, y+rng.randrange(2,7)), fill=rng.choice(("#785a6b","#665168","#43364e")))
    d.polygon([(5,56),(23,56),(27,60),(2,60)], fill="#634d61")
    d.line((4,59,25,59), fill="#88646b")
    d.rectangle((3,62,27,64),fill="#3e314b")
    d.line((3,65,27,65),fill="#241f35")
    column.save(ART / f"Columna{index}.png")
