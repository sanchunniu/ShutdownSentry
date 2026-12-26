# -*- coding: utf-8 -*-
"""Generate the long install-screen promotional banner from the reminder screenshot."""
import os
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "shots", "reminder-fullscreen-native.png")
OUT = os.path.join(HERE, "SetupBanner.png")
W, H = 1252, 232
SS = 2  # supersampling for text/vector layers is done via drawing at this multiple then resizing

def font(name, size):
    return ImageFont.truetype(os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts", name), size)

# ---- background: deep blue gradient with soft blue glows ----
bg = Image.new("RGB", (W, H), (7, 17, 38))
px = bg.load()
for y in range(H):
    for x in range(W):
        t = x / (W - 1)
        v = y / (H - 1)
        r = int(7 + 10 * t + 4 * v)
        g = int(19 + 34 * t + 9 * v)
        b = int(44 + 74 * t + 22 * v)
        px[x, y] = (min(r, 255), min(g, 255), min(b, 255))
glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
gd = ImageDraw.Draw(glow)
gd.ellipse((520, -180, 1080, 360), fill=(37, 99, 235, 120))
gd.ellipse((-160, 60, 380, 500), fill=(14, 165, 233, 70))
gd.ellipse((860, 60, 1320, 420), fill=(37, 99, 235, 110))
glow = glow.filter(ImageFilter.GaussianBlur(70))
bg = Image.alpha_composite(bg.convert("RGBA"), glow)

# subtle star-like dots
dots = Image.new("RGBA", (W, H), (0, 0, 0, 0))
dd = ImageDraw.Draw(dots)
for (x, y, r, a) in [(410, 40, 1, 90), (470, 180, 1, 70), (1020, 34, 1, 80), (720, 30, 1, 60),
                     (360, 110, 1, 60), (1180, 200, 1, 70), (600, 205, 1, 50), (1220, 60, 1, 60)]:
    dd.ellipse((x - r, y - r, x + r, y + r), fill=(191, 219, 254, a))
bg = Image.alpha_composite(bg, dots)

# ---- right: the reminder window, rounded, slightly tilted, with glow ----
shot = Image.open(SRC).convert("RGB")
target_w = 500
target_h = int(shot.height * target_w / shot.width)
shot_small = shot.resize((target_w, target_h), Image.LANCZOS)
card_w, card_h = 486, 196
card = Image.new("RGBA", (card_w, card_h), (0, 0, 0, 0))
mask = Image.new("L", (card_w, card_h), 0)
ImageDraw.Draw(mask).rounded_rectangle((0, 0, card_w - 1, card_h - 1), radius=20, fill=255)
# crop the screenshot around its vertical center so the headline stays visible
crop_top = max(0, (target_h - card_h) // 2 - 6)
card.paste(shot_small.crop((0, crop_top, card_w, crop_top + card_h)), (0, 0), mask)

# card glow / shadow
shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
sd = ImageDraw.Draw(shadow)
sd.rounded_rectangle((782, 26, 782 + card_w, 26 + card_h), radius=22, fill=(0, 0, 0, 170))
shadow = shadow.filter(ImageFilter.GaussianBlur(18))
bg = Image.alpha_composite(bg, shadow)

# thin blue border frame under the screenshot
def paste_card(base, card_img, xy, angle=-3.0):
    rot = card_img.rotate(angle, resample=Image.BICUBIC, expand=True)
    base.alpha_composite(rot, xy)

# border layer (slightly bigger rounded rect in accent blue, then card on top)
border = Image.new("RGBA", (W, H), (0, 0, 0, 0))
bd = ImageDraw.Draw(border)
bd.rounded_rectangle((778, 22, 778 + card_w + 4, 22 + card_h + 4), radius=24, fill=(37, 99, 235, 235))
bd.rounded_rectangle((779, 23, 779 + card_w + 2, 23 + card_h + 2), radius=23, fill=(30, 64, 175, 255))
paste_card(bg, border, (0, 0), 0)
# paste card rotated around its own center by rendering on padded canvas
pad = 40
frame = Image.new("RGBA", (card_w + pad * 2, card_h + pad * 2), (0, 0, 0, 0))
frame.alpha_composite(card, (pad, pad))
rot = frame.rotate(-3.0, resample=Image.BICUBIC, expand=False)
bg.alpha_composite(rot, (778 - pad + 4, 38 - pad))

# soften the left edge of the screenshot so it blends into the copy area
fade = Image.new("RGBA", (W, H), (0, 0, 0, 0))
fd = ImageDraw.Draw(fade)
for x in range(700, 840):
    a = int(105 * (1 - (x - 700) / 140.0))
    fd.line((x, 0, x, H), fill=(7, 17, 38, a))
bg = Image.alpha_composite(bg, fade)

# ---- left copy ----
draw = ImageDraw.Draw(bg)
# accent pill
pill_text = "Windows 事件日志 · 自动检测"
f_pill = font("msyh.ttc", 15)
tw = draw.textlength(pill_text, font=f_pill)
draw.rounded_rectangle((44, 38, 44 + tw + 34, 70), radius=16, fill=(37, 99, 235, 90), outline=(96, 165, 250, 170), width=1)
draw.text((44 + 17, 44), pill_text, font=f_pill, fill=(191, 219, 254, 255))

f_head = font("msyhbd.ttc", 38)
hx = 44
for part, color in [("连续", (248, 250, 252, 255)),
                    ("异常关机", (253, 224, 71, 255)),
                    ("，开机立刻提醒", (248, 250, 252, 255))]:
    draw.text((hx, 84), part, font=f_head, fill=color)
    hx += int(round(draw.textlength(part, font=f_head)))

sub = "自动识别强制断电与意外重启，开机时提醒你排查电源和硬盘隐患"
f_sub = font("msyh.ttc", 17)
draw.text((46, 148), sub, font=f_sub, fill=(186, 230, 253, 245))

# feature chips on their own row so the detection-and-reminder copy stays readable
f_b = font("msyh.ttc", 12)
x = 44
for i, label in enumerate(["异常关机检测", "全屏 / 弹窗提醒", "开机自启", "主题可定制"]):
    w = draw.textlength(label, font=f_b)
    fill = (37, 99, 235, 235) if i == 0 else (15, 23, 42, 170)
    outline = (147, 197, 253, 220) if i == 0 else (96, 165, 250, 170)
    draw.rounded_rectangle((x, 183, x + w + 22, 211), radius=14, fill=fill, outline=outline, width=1)
    draw.text((x + 11, 189), label, font=f_b, fill=(239, 246, 255, 250))
    x += int(w) + 22 + 10

bg.convert("RGB").save(OUT, "PNG", optimize=True)
print("banner written", OUT, bg.size)
