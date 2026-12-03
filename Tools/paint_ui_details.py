from math import exp, sin, tau
from pathlib import Path
from random import Random
from struct import pack
from wave import open as open_wave

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
HUD = ROOT / "Assets/Assets/Interfaz"
ART = ROOT / "Assets/Faro/Art"
SOUND = ROOT / "Assets/Faro/Sonido"


for i, color in enumerate(("blue", "green", "red", "yellow")):
    key = Image.open(HUD / f"key_{color}.png").convert("RGBA")
    key.crop((16, 32, 112, 96)).save(ART / f"LlaveHud{i}.png")

rail = Image.new("RGBA", (36, 16))
d = ImageDraw.Draw(rail)
d.polygon([(0,5),(5,0),(30,0),(35,5),(35,10),(30,15),(5,15),(0,10)],fill="#151222")
d.polygon([(1,5),(6,1),(29,1),(34,5),(34,10),(29,14),(6,14),(1,10)],fill="#90656a")
d.polygon([(2,6),(7,2),(28,2),(33,6),(33,9),(28,13),(7,13),(2,9)],fill="#302338")
d.polygon([(3,6),(8,3),(27,3),(32,6),(32,9),(27,12),(8,12),(3,9)],fill="#191626")
d.line((8,12,27,12),fill="#4e394e")
rail.save(ART / "RielFaro.png")

fill = Image.new("RGBA", (16,8))
d = ImageDraw.Draw(fill)
d.polygon([(0,2),(2,0),(13,0),(15,2),(15,5),(13,7),(2,7),(0,5)],fill="#ac6755")
d.polygon([(1,2),(3,1),(12,1),(14,2),(14,5),(12,6),(3,6),(1,5)],fill="#ec9d68")
d.line((4,2,11,2),fill="#ffd09a")
d.line((4,5,11,5),fill="#ce7857")
fill.save(ART / "RellenoFaro.png")

knob = Image.new("RGBA", (17,19))
d = ImageDraw.Draw(knob)
d.polygon([(8,0),(16,7),(16,11),(8,18),(0,11),(0,7)],fill="#20182a")
d.polygon([(8,1),(15,8),(15,10),(8,17),(1,10),(1,8)],fill="#dfaa83")
d.polygon([(8,3),(13,8),(13,10),(8,15),(3,10),(3,8)],fill="#7d4d52")
d.polygon([(8,5),(12,9),(8,13),(4,9)],fill="#f3bd83")
d.line((7,8,9,8),fill="#ffe5ae")
knob.save(ART / "CursorFaro.png")

rate = 44100
duration = .13
rng = Random(972)
noise_low = 0
samples = []
for i in range(round(rate * duration)):
    t = i / rate
    noise = rng.uniform(-1, 1)
    noise_low += .22 * (noise - noise_low)
    attack = min(1, t / .004)
    fade = min(1, (duration - t) / .025)
    body = .40 * sin(tau * (450*t + .30 * (1 - exp(-t / .011)))) * exp(-t / .024)
    tick = .15 * noise_low * exp(-t / .010)
    chime = .15 * sin(tau * 1030 * t) * exp(-t / .025)
    samples.append(round(32767 * attack * fade * (body + tick + chime)))
with open_wave(str(SOUND / "PasarBoton.wav"), "wb") as file:
    file.setparams((1, 2, rate, 0, "NONE", "not compressed"))
    file.writeframes(pack(f"<{len(samples)}h", *samples))
