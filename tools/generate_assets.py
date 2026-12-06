from PIL import Image, ImageDraw, ImageFilter
import os

OUT = os.path.join(os.path.dirname(__file__), "..", "src", "DurtyCarsTool.App", "Assets")
os.makedirs(OUT, exist_ok=True)

S = 1024
img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
draw = ImageDraw.Draw(img)

# Background with a soft vertical gradient.
bg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
bgd = ImageDraw.Draw(bg)
for y in range(S):
    t = y / (S - 1)
    r = int(10 + (20 - 10) * t)
    g = int(14 + (27 - 14) * t)
    b = int(19 + (36 - 19) * t)
    bgd.line([(0, y), (S, y)], fill=(r, g, b, 255))

mask = Image.new("L", (S, S), 0)
md = ImageDraw.Draw(mask)
md.rounded_rectangle([28, 28, S - 28, S - 28], radius=230, fill=255)
img.paste(bg, (0, 0), mask)

# Warm glow behind the car.
glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
gd = ImageDraw.Draw(glow)
gd.ellipse([250, 330, 850, 760], fill=(255, 94, 28, 110))
glow = glow.filter(ImageFilter.GaussianBlur(110))
img.alpha_composite(glow)

draw = ImageDraw.Draw(img)

# Car body silhouette.
body = [
    (150, 640), (175, 585), (255, 560), (340, 545), (430, 490),
    (530, 462), (640, 478), (715, 520), (820, 545), (875, 590),
    (890, 640), (860, 675), (800, 688), (210, 688), (160, 672)
]
draw.polygon(body, fill=(255, 109, 44, 255))

# Body gradient overlay.
grad = Image.new("RGBA", (S, S), (0, 0, 0, 0))
gdr = ImageDraw.Draw(grad)
for y in range(430, 700):
    t = (y - 430) / 270
    c = (int(255 - 40 * t), int(150 - 100 * t), int(60 - 35 * t), 255)
    gdr.line([(0, y), (S, y)], fill=c)
body_mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(body_mask).polygon(body, fill=255)
img.paste(grad, (0, 0), body_mask)

draw = ImageDraw.Draw(img)

# Windows.
window = [(360, 548), (442, 505), (530, 485), (625, 500), (675, 530), (610, 538), (460, 548)]
draw.polygon(window, fill=(12, 18, 26, 235))
window2 = [(300, 560), (345, 553), (410, 550), (370, 535), (330, 540)]
draw.polygon(window2, fill=(12, 18, 26, 210))

# Wheels.
for cx in (318, 742):
    draw.ellipse([cx - 96, 592, cx + 96, 784], fill=(9, 12, 17, 255))
    draw.ellipse([cx - 54, 634, cx + 54, 742], fill=(255, 122, 48, 255))
    draw.ellipse([cx - 24, 664, cx + 24, 712], fill=(9, 12, 17, 255))
    for i in range(8):
        import math
        a = i * math.pi / 4
        x1 = cx + math.cos(a) * 30
        y1 = 688 + math.sin(a) * 30
        x2 = cx + math.cos(a) * 50
        y2 = 688 + math.sin(a) * 50
        draw.line([(x1, y1), (x2, y2)], fill=(9, 12, 17, 255), width=9)

# Headlight and accents.
draw.polygon([(846, 578), (884, 594), (878, 612), (842, 602)], fill=(255, 244, 220, 255))
draw.line([(210, 640), (820, 640)], fill=(255, 190, 130, 90), width=4)

# Ground shadow.
shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
sd = ImageDraw.Draw(shadow)
sd.ellipse([150, 680, 900, 770], fill=(0, 0, 0, 150))
shadow = shadow.filter(ImageFilter.GaussianBlur(24))
img.alpha_composite(shadow)
# Redraw wheels above shadow.
draw = ImageDraw.Draw(img)
for cx in (318, 742):
    draw.ellipse([cx - 96, 592, cx + 96, 784], fill=(9, 12, 17, 255))
    draw.ellipse([cx - 54, 634, cx + 54, 742], fill=(255, 122, 48, 255))
    draw.ellipse([cx - 24, 664, cx + 24, 712], fill=(9, 12, 17, 255))
    for i in range(8):
        import math
        a = i * math.pi / 4
        x1 = cx + math.cos(a) * 30
        y1 = 688 + math.sin(a) * 30
        x2 = cx + math.cos(a) * 50
        y2 = 688 + math.sin(a) * 50
        draw.line([(x1, y1), (x2, y2)], fill=(9, 12, 17, 255), width=9)

# Save logo and icon.
logo = img.resize((256, 256), Image.LANCZOS)
logo.save(os.path.join(OUT, "logo.png"))

ico_sizes = [16, 24, 32, 48, 64, 128, 256]
img.save(os.path.join(OUT, "icon.ico"), sizes=[(s, s) for s in ico_sizes])
print("Assets generados en", os.path.abspath(OUT))
