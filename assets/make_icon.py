from PIL import Image, ImageDraw
import math
import os

# GuardianProc mark: paper tile, ink "G", terracotta dot. Flat, print-like, no glow.
S = 1024
PAPER = (243, 237, 226, 255)
INK = (20, 38, 60, 255)
ACCENT = (232, 117, 61, 255)

img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rounded_rectangle((72, 72, 952, 952), radius=208, fill=PAPER)

# Thin ink edge keeps the paper tile visible on light backgrounds.
edge = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ed = ImageDraw.Draw(edge)
ed.rounded_rectangle((72, 72, 952, 952), radius=208, outline=(20, 38, 60, 44), width=10)
img = Image.alpha_composite(img, edge)
d = ImageDraw.Draw(img)

cx, cy = 488, 512
outer, inner = 270, 170
d.ellipse((cx - outer, cy - outer, cx + outer, cy + outer), fill=INK)
d.ellipse((cx - inner, cy - inner, cx + inner, cy + inner), fill=PAPER)

# Cut the upper-right opening, then add the horizontal G bar.
wedge = [(cx, cy)]
for i in range(33):
    ang = (-42 + 50 * i / 32) * 3.141592653589793 / 180
    wedge.append((cx + 380 * math.cos(ang), cy + 380 * math.sin(ang)))
d.polygon(wedge, fill=PAPER)
d.rectangle((496, 465, 754, 559), fill=INK)

# Terracotta status dot in the upper-right corner.
dot_x, dot_y, dot_r = 784, 250, 48
d.ellipse((dot_x - dot_r, dot_y - dot_r, dot_x + dot_r, dot_y + dot_r), fill=ACCENT)

out_dir = os.path.dirname(os.path.abspath(__file__))
img.resize((256, 256), Image.LANCZOS).save(os.path.join(out_dir, "app_256.png"))
img.save(os.path.join(out_dir, "app.ico"), format="ICO", sizes=[(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)])
print("written", os.path.join(out_dir, "app.ico"))
