from pathlib import Path
import random
import sys
from PIL import Image, ImageDraw

PROJECT = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent / "El Faro de las Ruinas"
OUT = PROJECT / "Assets/Faro/Art"
OUT.mkdir(parents=True, exist_ok=True)
W, H = 480, 270
rng = random.Random(735)


def save(image, name):
    image.save(OUT / (name + ".png"))


def color(hex_value):
    return tuple(bytes.fromhex(hex_value))


def gradient(stops):
    image = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(image)
    for y in range(H):
        i = next(i for i, stop in enumerate(stops[1:]) if y <= stop[0])
        a, b = stops[i:i+2]
        t = round((y-a[0])/(b[0]-a[0])*26)/26
        shade = tuple(round(v+(w-v)*t) for v, w in zip(color(a[1]), color(b[1])))
        d.line((0,y,W-1,y), fill=shade)
    return image


sky = gradient([(0,"222448"),(67,"483559"),(134,"9b586e"),(191,"d68476"),(230,"eba982"),(269,"f4c18d")])
d = ImageDraw.Draw(sky)
for _ in range(98):
    x, y = rng.randrange(W), rng.randrange(108)
    d.point((x, y), fill=rng.choice(["#655673","#877082","#a58a96"]))
for x,y in [(337,29),(416,56),(285,42),(108,34),(459,23),(230,15)]:
    d.line((x-2,y,x+2,y),fill="#a790a2")
    d.line((x,y-2,x,y+2),fill="#a790a2")
d.ellipse((355,79,425,149), fill="#ffc585")
for y in range(112,151,5):
    d.line((353,y,428,y), fill=["#db8e78","#e69c7b","#f4ad80"][y%3], width=1 + (y>133))
for _ in range(55):
    x,y=rng.randrange(-40,W),rng.randrange(65,178)
    length=rng.randrange(9,65)
    d.line((x,y,x+length,y), fill=rng.choice(["#996277","#a36c7d","#bc7f85","#c38386"]) if y>117 else rng.choice(["#65506c","#775971","#866073"]))
    d.line((x+4,y-1,x+length-3,y-1), fill=sky.getpixel((0,y-1)))
for x,y in [(314,115),(331,121),(304,127),(442,93),(434,99)]:
    d.line((x-4,y,x-1,y+1,x,y+2,x+1,y+1,x+4,y),fill="#563e5c")
save(sky,"Cielo")


def mountain_layer(name, ranges):
    image=Image.new("RGBA",(W,H))
    d=ImageDraw.Draw(image)
    for points, fill, face in ranges:
        d.polygon(points+[(W,H),(0,H)],fill=fill)
        for i in range(1,len(points)-1):
            x,y=points[i]
            if y+10 < points[i-1][1] and y+10 < points[i+1][1]:
                d.polygon([(x,y),(x-4,y+12),(x+1,y+24),(x-17,y+44),(points[i-1][0],points[i-1][1]+14),(x-18,y+28)],fill=face)
        for _ in range(165):
            x,y=rng.randrange(W),rng.randrange(131,263)
            if image.getpixel((x,y))[:3] == color(fill.lstrip("#")):
                d.line((x,y,min(W-1,x+rng.randrange(1,7)),y),fill=face)
    save(image,name)


mountain_layer("Montanas",[
    ([(0,176),(29,161),(46,168),(83,137),(108,154),(135,148),(170,121),(203,150),(221,161),(246,149),(282,170),(315,139),(359,169),(399,145),(428,161),(460,139),(480,157)],"#9a647b","#ac7584"),
    ([(0,183),(24,166),(66,185),(96,169),(120,166),(154,145),(186,168),(202,187),(246,177),(268,188),(294,172),(335,174),(364,158),(397,183),(445,175),(466,152),(480,160)],"#6f526f","#815d77"),
    ([(0,198),(47,184),(78,200),(123,188),(167,208),(213,180),(250,204),(291,191),(335,207),(378,183),(419,200),(453,188),(480,197)],"#574968","#65506d"),
])

ruins=Image.new("RGBA",(W,H)); d=ImageDraw.Draw(ruins)
d.polygon([(0,219),(29,209),(79,221),(109,233),(157,215),(199,221),(224,227),(255,216),(291,221),(325,207),(372,215),(419,203),(480,216),(480,H),(0,H)],fill="#413c5c")


def tower(x, y, width, end, lit):
    d.polygon([(x,y),(x+width,y),(x+width,end),(x-3,end)],fill="#36334f")
    d.polygon([(x+width-6,y),(x+width,y),(x+width,end),(x+width-7,end)],fill="#4e415e")
    for i in range(x-1,x+width+1,6):
        d.rectangle((i,y-4,i+2,y+2),fill="#36334f")
    for row in range(y+4,end,5):
        for col in range(x+2+(row%2)*2,x+width-4,9):
            d.line((col,row,col+3,row),fill=rng.choice(["#403952","#473b53","#3b354e"]))
    for row in range(y+10,end-7,16):
        d.rectangle((x+width//2-2,row,x+width//2+1,row+5), fill="#241f3a")
        if lit and row%3 != 0:
            d.point((x+width//2-1,row+4),fill="#b88473")


for item in [(20,194,13,235,0),(48,172,26,231,1),(82,202,17,243,0),
             (218,211,12,249,0),(276,189,20,245,0),(319,174,17,231,1),
             (380,190,20,233,1),(422,159,23,227,1),(454,195,12,238,0)]:
    tower(*item)
for x,y,width in [(48,214,58),(265,215,73),(380,212,80)]:
    d.rectangle((x,y,x+width,y+28),fill="#36334f")
    for i in range(x,x+width,7):
        d.rectangle((i,y-3,i+3,y),fill="#36334f")
    for i in range(x+7,x+width-2,14):
        d.rectangle((i,y+11,i+3,y+22),fill="#292740")
        d.rectangle((i+1,y+9,i+2,y+11),fill="#292740")
for _ in range(100):
    x=rng.randrange(W); y=rng.randrange(232,269)
    d.line((x,y-2,x,y+3),fill=rng.choice(["#423b57","#39364f","#36334c"]))
save(ruins,"Ruinas")

for kind, width in [("Piedra",64),("Plataforma",64)]:
    tile=Image.new("RGBA",(width,32),"#272640")
    d=ImageDraw.Draw(tile)
    for row in range(4,32,8):
        for x in range(-10+(row%3)*3,64,16):
            d.rectangle((x,row,x+14,min(31,row+6)),fill=rng.choice(["#3b3550","#443951","#39364e","#514057"]))
            d.line((x,row,x+13,row),fill="#665166")
            for _ in range(5):
                a=x+rng.randrange(2,13); b=row+rng.randrange(1,5)
                if 0 <= a < width and b < 32:
                    d.point((a,b), fill="#57455e")
    d.line((0,0,63,0),fill="#e1af85")
    d.line((0,1,63,1),fill="#a8807f")
    for x in range(0,64,5):
        d.line((x,2,x+rng.randrange(1,5),2),fill=rng.choice(["#b17f79","#6c536b","#cf9d81"]))
    if kind == "Plataforma":
        d.rectangle((0,24,63,31),fill=(0,0,0,0))
        for x in range(64):
            for y in range(20+rng.randrange(5),32):
                tile.putpixel((x,y),(0,0,0,0))
    save(tile,kind)

for name in ["Antorcha","Faro","Particula"]:
    size={"Antorcha":(13,36),"Faro":(80,124),"Particula":(3,3)}[name]
    art=Image.new("RGBA",size); d=ImageDraw.Draw(art)
    if name=="Particula":
        d.rectangle((0,0,2,2),fill="white")
    elif name=="Antorcha":
        d.rectangle((5,21,8,35),fill="#7f5561"); d.line((6,22,6,34),fill="#c3927c")
        d.polygon([(2,19),(3,12),(5,9),(6,2),(9,8),(9,13),(11,11),(12,17),(10,22),(5,23)],fill="#d27a64")
        d.polygon([(4,20),(6,15),(7,8),(9,15),(10,19),(8,21)],fill="#f3a671")
        d.polygon([(6,20),(7,14),(9,19),(8,21)],fill="#fff2b0")
    else:
        d.polygon([(3,123),(11,111),(17,108),(24,68),(23,62),(20,61),(19,53),(26,48),(26,39),(19,38),(22,32),(39,10),(41,2),(43,10),(61,32),(64,38),(55,40),(55,48),(62,52),(62,60),(56,62),(60,110),(70,111),(77,123)],fill="#2c2947")
        d.polygon([(28,66),(45,64),(48,111),(23,111)],fill="#574159")
        d.polygon([(47,64),(54,64),(58,112),(51,112)],fill="#6e5264")
        for y in range(71,112,5):
            d.line((27,y,43,y),fill="#6a5064")
            d.line((49,y,54,y),fill="#876271")
        d.rectangle((24,35,59,39),fill="#a77873")
        d.rectangle((27,40,54,49),fill="#ad755e")
        d.rectangle((32,40,49,49),fill="#ffc281")
        d.rectangle((37,40,45,48),fill="#fff0b0")
        d.line((41,38,41,50),fill="#573e54",width=2)
        d.line((29,37,29,53),fill="#583d57",width=2)
        d.line((53,37,53,53),fill="#583d57",width=2)
        d.rectangle((23,53,59,57),fill="#9a7172")
        d.rectangle((22,59,59,61),fill="#76576c")
        d.rectangle((34,97,46,123),fill="#231f39")
        d.rectangle((37,95,43,122),fill="#302940")
        d.line((38,96,44,96),fill="#ad776d")
        d.line((9,121,70,121),fill="#97707a")
    save(art,name)
    if name == "Faro":
        dim = art.copy()
        dp = ImageDraw.Draw(dim)
        dp.rectangle((27,40,54,49),fill="#554258")
        dp.rectangle((32,40,49,49),fill="#3d344e")
        dp.line((41,38,41,50),fill="#503e54",width=2)
        dp.line((29,37,29,53),fill="#583d57",width=2)
        dp.line((53,37,53,53),fill="#583d57",width=2)
        save(dim,"FaroApagado")

for i, accent in enumerate(["#67beed","#80da9b","#ed797c"]):
    gate=Image.new("RGBA",(42,151)); d=ImageDraw.Draw(gate)
    d.polygon([(3,150),(3,22),(8,13),(13,8),(20,4),(27,8),(34,13),
               (39,22),(39,150),(33,150),(33,25),(29,19),(21,12),(12,18),(9,25),(9,150)],fill="#3a3047")
    d.line([(4,150),(4,22),(9,14),(20,6),(32,13),(38,22),(38,150)],fill="#b48b82",width=2)
    for x in range(13,34,6):
        d.line((x,24,x,148),fill="#322b45",width=4)
        d.line((x,27,x,147),fill=accent,width=1)
    for y in range(35,150,18):
        d.line((10,y,33,y),fill="#563e58",width=3)
    d.polygon([(21,66),(28,77),(21,88),(14,77)],fill=accent)
    d.polygon([(21,70),(25,77),(21,84),(17,77)],fill="#261e37")
    d.line((21,74,21,80),fill=accent,width=2)
    save(gate,"Arco"+str(i))

banner=Image.new("RGBA",(24,44)); d=ImageDraw.Draw(banner)
d.line((0,3,23,3),fill="#d8ab8b",width=2)
d.polygon([(4,5),(20,5),(20,41),(12,35),(4,41)],fill="#8c4d64")
d.line((6,7,6,36),fill="#ad6879"); d.line((18,7,18,36),fill="#674155")
d.polygon([(12,13),(17,20),(12,27),(7,20)],outline="#f1bc8d")
d.line((12,17,12,23),fill="#f1bc8d")
save(banner,"Estandarte")

fire=Image.new("RGBA",(49,35)); d=ImageDraw.Draw(fire)
d.ellipse((2,29,46,34),fill="#342b46")
for x,y,c in [(4,29,"#6b586b"),(11,26,"#9d787e"),(18,30,"#594861"),
              (29,29,"#906f79"),(37,27,"#ba8b7f"),(43,30,"#6f5468")]:
    d.rectangle((x,y,x+5,y+3),fill=c)
d.line((12,28,34,19),fill="#7a5260",width=4)
d.line((15,18,37,29),fill="#986361",width=4)
d.polygon([(15,26),(12,20),(16,14),(21,10),(20,6),(26,0),(28,12),(32,7),
           (32,15),(37,19),(34,27)],fill="#dd7662")
d.polygon([(17,24),(20,17),(25,12),(25,20),(30,14),(34,24),(29,27),(21,27)],fill="#ffb772")
d.polygon([(23,26),(25,22),(28,18),(31,25),(28,27)],fill="#ffedab")
d.point((15,10),fill="#f3a570"); d.point((35,9),fill="#f3a570")
save(fire,"Fogata")

