"""python -I tools/make_icon.py: draws release/icon.png (256x256): an orange life ring floating on dark water with glowing
waves, in the game's terminal colours. Our own art, no game assets."""
import math, os
from PIL import Image, ImageDraw, ImageFilter

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 4 * 256
img = Image.new("RGB", (S, S), (8, 10, 12))
d = ImageDraw.Draw(img)
# water below the line
d.rectangle([0, int(S * .56), S, S], fill=(6, 22, 34))


def wave(y, amp, phase):
    return [(x, y + amp * math.sin(x / S * 2 * math.pi * 3 + phase)) for x in range(-20, S + 21, 8)]


# glowing waves
glow = Image.new("RGB", (S, S), (0, 0, 0))
g = ImageDraw.Draw(glow)
for y, a, ph in ((S * .58, S * .018, 0), (S * .72, S * .015, 1.6), (S * .86, S * .012, 3.1)):
    g.line(wave(y, a, ph), fill=(20, 90, 130), width=S // 26)
glow = glow.filter(ImageFilter.GaussianBlur(S // 60))
img = Image.composite(glow, img, glow.convert("L").point(lambda v: 255 if v > 8 else 0))
d = ImageDraw.Draw(img)
for y, a, ph in ((S * .58, S * .018, 0), (S * .72, S * .015, 1.6), (S * .86, S * .012, 3.1)):
    d.line(wave(y, a, ph), fill=(79, 184, 255), width=S // 70)

# the life ring, half sunk: orange with four light bands
cx, cy, ro, ri = S * .5, S * .5, S * .30, S * .16
ring = Image.new("L", (S, S), 0)
rd = ImageDraw.Draw(ring)
rd.ellipse([cx - ro, cy - ro, cx + ro, cy + ro], fill=255)
rd.ellipse([cx - ri, cy - ri, cx + ri, cy + ri], fill=0)
colour = Image.new("RGB", (S, S), (255, 106, 0))
bands = ImageDraw.Draw(colour)
for k in range(4):
    a = math.radians(45 + 90 * k)
    w = math.radians(14)
    bands.pieslice([cx - ro, cy - ro, cx + ro, cy + ro], math.degrees(a - w), math.degrees(a + w), fill=(240, 230, 210))
# the part under the water is darker
under = Image.new("L", (S, S), 0)
ImageDraw.Draw(under).rectangle([0, int(S * .6), S, S], fill=255)
dark = Image.eval(colour, lambda v: int(v * .45))
colour = Image.composite(dark, colour, under)
img = Image.composite(colour, img, ring)
d = ImageDraw.Draw(img)
d.ellipse([cx - ro, cy - ro, cx + ro, cy + ro], outline=(20, 8, 0), width=S // 120)
d.ellipse([cx - ri, cy - ri, cx + ri, cy + ri], outline=(20, 8, 0), width=S // 120)
# a wave over the ring's lower half
d.line(wave(S * .62, S * .014, .8), fill=(79, 184, 255), width=S // 60)
img = img.resize((256, 256), Image.LANCZOS)
img.save(os.path.join(R, "release", "icon.png"))
print("icon written")
