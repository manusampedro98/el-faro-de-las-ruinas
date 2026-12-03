from pathlib import Path
from random import Random
from math import exp, sin, tau
import struct
import wave

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets/Faro/Art"
SOUND = ROOT / "Assets/Faro/Sonido"
atlas = Image.open(ROOT / "Tools/Vigia-PoseAtlas.png").convert("RGBA")

for i, (name, body_x) in enumerate(zip(("Reposo", "Aviso", "Golpe", "Herido"), (418, 374, 445, 354))):
    left = i % 2 * 768
    top = i // 2 * 512
    cell = atlas.crop((left, top, left + 768, top + 512))
    opaque = cell.getchannel("A").point(lambda a: 255 if a > 130 else 0)
    _, _, _, bottom = opaque.getbbox()
    canvas = Image.new("RGBA", (880, 504))
    canvas.paste(cell, (440 - body_x, 486 - bottom))
    canvas.resize((200, 115), Image.Resampling.NEAREST).save(ART / f"Vigia{name}.png")

bar = Image.new("RGBA", (112, 14))
d = ImageDraw.Draw(bar)
d.polygon([(0,4),(4,0),(107,0),(111,4),(111,9),(107,13),(4,13),(0,9)], fill="#222035")
d.polygon([(2,4),(5,1),(106,1),(109,4),(109,9),(106,12),(5,12),(2,9)], fill="#ad755f")
d.polygon([(4,5),(6,3),(105,3),(107,5),(107,8),(105,10),(6,10),(4,8)], fill="#332233")
d.line((12,2,99,2), fill="#e1a47d")
bar.save(ART / "VigiaVida.png")

wave_art = Image.new("RGBA", (38, 17))
d = ImageDraw.Draw(wave_art)
d.polygon([(0,14),(7,12),(12,7),(15,12),(22,7),(26,1),(30,6),(34,5),(37,13),(35,15),(8,16)],
          fill="#9e4250")
d.polygon([(1,14),(11,12),(18,13),(25,9),(27,5),(31,9),(34,8),(36,13),(32,15),(10,15)],
          fill="#ef855b")
d.polygon([(6,14),(22,13),(28,10),(33,11),(34,13),(30,14)], fill="#ffd291")
wave_art.save(ART / "VigiaOnda.png")

flare = Image.new("RGBA", (24, 46))
d = ImageDraw.Draw(flare)
d.polygon([(0,44),(3,35),(6,25),(5,17),(10,23),(11,12),(15,1),(16,13),(19,22),(22,18),(22,37),(24,45)],
          fill="#ac4451")
d.polygon([(3,44),(8,31),(10,26),(12,30),(14,17),(17,26),(20,30),(21,44)], fill="#ec7a54")
d.polygon([(7,44),(11,37),(14,30),(17,34),(19,44)], fill="#ffb468")
d.polygon([(10,45),(14,38),(16,39),(19,45)], fill="#fff1a7")
flare.save(ART / "VigiaLlama.png")

seal = Image.new("RGBA", (30, 144))
d = ImageDraw.Draw(seal)
d.polygon([(2,143),(2,19),(5,12),(15,2),(24,11),(28,19),(28,143)], fill=(37,26,43,229))
d.line([(3,143),(3,20),(9,10),(15,4),(22,11),(27,20),(27,143)], fill="#805567",width=2)
d.line((15,15,15,139),fill="#ed965d",width=2)
for y in range(25,139,17):
    d.polygon([(15,y-4),(22,y),(15,y+4),(8,y)],fill="#bd5f54")
    d.polygon([(15,y-2),(19,y),(15,y+2),(11,y)],fill="#ffc182")
seal.save(ART / "VigiaSello.png")

rate = 44100
for index, (name, seconds) in enumerate((("VigiaAviso", .48), ("VigiaGolpe", .42), ("VigiaCae", .88), ("BrasaCurativa", .42))):
    rng = Random(index + 26)
    samples = []
    low = 0
    for i in range(round(rate * seconds)):
        t = i / rate
        noise = rng.uniform(-1, 1)
        low += .061 * (noise - low)
        if index == 0:
            snd = (.19 * sin(tau * (170*t+58*t*t)) + .07 * sin(tau * (258*t+44*t*t))) * sin(3.1416*t/seconds)
        elif index == 1:
            snd = (.6 * low + .44 * sin(tau * (65*t+4*(1-exp(-t/.04))))) * exp(-t/.070)
        elif index == 2:
            snd = (.50 * low + .19 * sin(tau * (65*t+6*(1-exp(-t/.07)))) + .08 * noise) * exp(-t/.23)
        else:
            note = min(2, int(t/.077))
            age = t - note*.077
            snd = .21 * sin(tau * (440, 554.365, 659.255)[note] * age) * min(1, age/.008) * exp(-age/.065)
        envelope = min(1, t/.006, (seconds-t)/.048)
        samples.append(round(32767 * max(-1, min(1, snd*envelope))))
    with wave.open(str(SOUND / (name + ".wav")), "wb") as file:
        file.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        file.writeframes(struct.pack(f"<{len(samples)}h", *samples))
