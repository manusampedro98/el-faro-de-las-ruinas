from pathlib import Path
from random import Random
from math import exp, sin, tau
import struct
import wave

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets/Faro/Art"
SOUND = ROOT / "Assets/Faro/Sonido"
SOUND.mkdir(exist_ok=True)


def flame_glow(size, anchors):
    image = Image.new("RGBA", size)
    for x in range(size[0]):
        for y in range(size[1]):
            strength = sum(exp(-(((x-cx)/rx)**2 + ((y-cy)/ry)**2))*opacity
                           for cx, cy, rx, ry, opacity in anchors)
            if strength > 2:
                image.putpixel((x, y), (252, 127, 65, min(200, int(strength))))
    return image


def flame(d, x, y, height, sway, wide):
    def contour(points):
        return [(round(x + px * wide + sway * (1 - py)),
                 round(y - height * (1 - py))) for px, py in points]

    d.polygon(contour([(-.70,.96),(-1,.72),(-.67,.54),(-.73,.39),(-.38,.50),
                      (-.26,.28),(-.28,.14),(0,0),(.09,.30),(.34,.49),(.51,.28),
                      (.56,.57),(.89,.46),(1,.68),(.81,.90),(.46,1),(-.35,1)]),
              fill="#a94551")
    d.polygon(contour([(-.61,.91),(-.73,.72),(-.35,.59),(-.30,.40),(-.06,.48),
                      (.05,.18),(.30,.46),(.32,.68),(.62,.54),(.77,.74),
                      (.55,.93),(.27,.98),(-.31,.98)]), fill="#ea754f")
    d.polygon(contour([(-.43,.93),(-.57,.79),(-.25,.68),(-.21,.56),(.02,.70),
                      (.17,.42),(.32,.64),(.31,.77),(.48,.69),(.49,.85),
                      (.28,.95),(-.25,.97)]), fill="#ffb368")
    d.polygon(contour([(-.25,.89),(-.32,.81),(-.11,.73),(.03,.81),(.17,.61),
                      (.29,.82),(.20,.93),(-.13,.97)]), fill="#fff0a1")


def torch(frame):
    shift = [0, -1, -2, -1, 0, 1, 2, 1][frame]
    h = [19, 20, 17, 21, 19, 17, 20, 21][frame]
    image = flame_glow((39, 44), [(19+shift, 18, 8, 12, 72+h//2)])
    d = ImageDraw.Draw(image)
    d.line([(19, 25), (19, 42)], fill="#805761", width=4)
    d.line([(18, 35), (18, 42)], fill="#bd826e")
    d.polygon([(14, 25), (24, 25), (22, 30), (16, 30)], fill="#5b3e50")
    d.line((15, 26, 23, 26), fill="#d89a74")
    flame(d, 19, 27, h, shift, 6)
    d.point((18 + shift * 2, 5 + (7 - frame) % 4), fill="#e2a76e")
    image.save(ART / f"AntorchaFuego{frame}.png")


def camp(frame, lit):
    shift = [0, 2, -1, -3, 0, 3, 2, -1][frame]
    h = [22, 24, 22, 25, 27, 24, 23, 26][frame]
    image = flame_glow((64, 46), [(32+shift, 22, 15, 14, 95+h//2)]) if lit else Image.new("RGBA",(64,46))
    d = ImageDraw.Draw(image)
    d.ellipse((9, 39, 55, 45), fill="#342b46")
    for x, y, shade in [(10,39,"#6b586b"),(17,37,"#9d787e"),(23,41,"#594861"),
                        (33,41,"#906f79"),(41,38,"#ba8b7f"),(48,40,"#6f5468")]:
        d.rectangle((x,y,x+5,y+3),fill=shade)
        d.line((x,y,x+3,y), fill="#ba9691")
    d.line((20, 38, 42, 28), fill="#563f4e", width=5)
    d.line((22, 28, 44, 38), fill="#79545c", width=5)
    d.line((22, 29, 40, 37), fill="#9c6966")
    d.point((31,34),fill="#2c253b")
    if lit:
        flame(d, 26, 38, h - 9, -shift / 2, 8)
        flame(d, 36, 37, h, shift, 10)
        d.point((30 + 2 * shift, 5 + (7-frame) % 7), fill="#e5a56b")
        d.point((26 - shift, 11 + (frame + 2) % 5), fill="#bd6f61")
    else:
        for i in range(3):
            step = (frame + 2 * i) % 8
            x, y = 31 + step // 2 + i * 2, 27 - 2 * step
            d.line((x, y, x + 1, y - 1), fill=(157, 145, 161, 98 - 10 * step))
    image.save(ART / f"Fogata{'Fuego' if lit else 'Ceniza'}{frame}.png")


def ignition():
    rate = 44100
    seconds = 1.35
    rng = Random(2319)
    samples = []
    low, middle, high, spark = 0, 0, 0, 0
    for i in range(round(rate * seconds)):
        t = i / rate
        noise = rng.uniform(-1, 1)
        low += .027 * (noise - low)
        middle += .145 * (noise - middle)
        high += .41 * (noise - high)
        wash = (1 - exp(-t / .047)) * exp(-t / .23)
        crackle = (1 - exp(-t / .09)) * exp(-t / .38)
        if rng.random() < (.0024 * exp(-t / .36) + .00019):
            spark += rng.uniform(.14, .75)
        spark *= .954
        pulse = .07 * wash * sin(tau * (91 * t + 5.2 * (1 - exp(-t / .07))))
        value = (wash * (2.65 * low + .92 * (middle - low)) +
                 .40 * crackle * (high - middle) + spark * (noise - .38 * high) + pulse)
        fade = min(1, t / .006, (seconds - t) / .16)
        samples.append(value * fade)
    gain = .88 / max(map(abs, samples))
    with wave.open(str(SOUND / "EncenderFogata.wav"), "wb") as file:
        file.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        file.writeframes(struct.pack(f"<{len(samples)}h", *(int(s * gain * 32767) for s in samples)))


for i in range(8):
    torch(i)
    camp(i, False)
    camp(i, True)
ignition()
