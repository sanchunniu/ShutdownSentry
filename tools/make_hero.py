# -*- coding: utf-8 -*-
"""Build the 16:9 README / social preview artwork from the real reminder screenshot."""
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "assets", "promo-16x9.png")
ICON = os.path.join(ROOT, "tools", "app-preview.png")
SHOT = os.path.join(ROOT, "shots", "reminder-fullscreen-native.png")
W, H = 1920, 1080
SW, SH = 928, 522
SX, SY = 880, 246


def font(name, size):
    return ImageFont.truetype(os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts", name), size)


def tracked(draw, xy, text, fnt, fill, spacing):
    x, y = xy
    for ch in text:
        draw.text((x, y), ch, font=fnt, fill=fill, anchor="lt")
        x += draw.textlength(ch, font=fnt) + spacing


# ---------------- background ----------------
base = Image.new("RGB", (W, H), (5, 11, 27))
px = base.load()
for y in range(H):
    ty = y / (H - 1)
    for x in range(W):
        tx = x / (W - 1)
        d = min(1.0, max(0.0, (tx * 0.55 + ty * 0.55)))
        r = int(6 + 5 * tx + 4 * ty + 5 * d)
        g = int(14 + 18 * tx + 11 * ty + 10 * d)
        b = int(34 + 35 * tx + 28 * ty + 18 * d)
        px[x, y] = (min(r, 255), min(g, 255), min(b, 255))
bg = base.convert("RGBA")

glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
gd = ImageDraw.Draw(glow)
gd.ellipse((1030, -280, 2160, 760), fill=(37, 99, 235, 118))
gd.ellipse((1390, 560, 2180, 1300), fill=(14, 116, 144, 58))
gd.ellipse((-420, 480, 620, 1500), fill=(29, 78, 216, 54))
glow = glow.filter(ImageFilter.GaussianBlur(160))
bg = Image.alpha_composite(bg, glow)

# faint technical rings behind the product window
rings = Image.new("RGBA", (W, H), (0, 0, 0, 0))
rd = ImageDraw.Draw(rings)
cx, cy = SX + SW // 2, SY + SH // 2
for radius, alpha in ((500, 20), (600, 14), (720, 10)):
    rd.ellipse((cx - radius, cy - radius, cx + radius, cy + radius), outline=(96, 165, 250, alpha), width=2)
bg = Image.alpha_composite(bg, rings)

# subtle stars
dots = Image.new("RGBA", (W, H), (0, 0, 0, 0))
dd = ImageDraw.Draw(dots)
for x, y, r, a in ((860, 70, 2, 95), (1220, 120, 1, 70), (1760, 210, 2, 65), (710, 240, 1, 55),
                   (1030, 920, 2, 60), (1650, 860, 1, 75), (540, 950, 1, 55), (1480, 160, 1, 65),
                   (690, 520, 1, 45), (1860, 440, 1, 60), (180, 760, 1, 40)):
    dd.ellipse((x - r, y - r, x + r, y + r), fill=(191, 219, 254, a))
bg = Image.alpha_composite(bg, dots)

# ---------------- brand block ----------------
icon = Image.open(ICON).convert("RGBA").resize((94, 94), Image.Resampling.LANCZOS)
bg.alpha_composite(icon, (112, 76))
draw = ImageDraw.Draw(bg)
draw.text((228, 76), "关机守夜人", font=font("msyhbd.ttc", 48), fill=(248, 250, 252, 255), anchor="lt")
draw.text((231, 143), "ShutdownSentry  ·  异常关机检测与开机提醒", font=font("msyh.ttc", 23),
          fill=(147, 197, 253, 255), anchor="lt")

# Windows compatibility badge, top right
badge_font = font("msyh.ttc", 22)
badge_text = "Windows 7 SP1 · 10 · 11"
bw = int(draw.textlength(badge_text, font=badge_font)) + 76
bx1, by1, bx2, by2 = 1808 - bw, 96, 1808, 154
draw.rounded_rectangle((bx1, by1, bx2, by2), radius=29, fill=(15, 23, 42, 165), outline=(96, 165, 250, 120), width=2)
draw.ellipse((bx1 + 23, 120, bx1 + 35, 132), fill=(52, 211, 153, 255))
draw.text((bx1 + 48, (by1 + by2) // 2 - 1), badge_text, font=badge_font, fill=(219, 234, 254, 255), anchor="lm")

# ---------------- headline ----------------
draw.rounded_rectangle((112, 282, 152, 286), radius=2, fill=(96, 165, 250, 255))
tracked(draw, (170, 272), "ABNORMAL SHUTDOWN DETECTION & REMINDER", font("bahnschrift.ttf", 21),
        (125, 211, 252, 255), 3.2)

f_head = font("msyhbd.ttc", 102)
hx, baseline = 112, 416
for part, color in (("连续", (248, 250, 252, 255)),
                    ("异常关机", (253, 224, 71, 255)),
                    ("，", (248, 250, 252, 255))):
    draw.text((hx, baseline), part, font=f_head, fill=color, anchor="ls")
    hx += int(round(draw.textlength(part, font=f_head)))
draw.text((112, baseline + 138), "开机立刻提醒", font=f_head, fill=(248, 250, 252, 255), anchor="ls")

f_sub = font("msyh.ttc", 33)
draw.text((118, 632), "自动识别强制断电与意外重启，", font=f_sub, fill=(186, 230, 253, 250), anchor="lt")
draw.text((118, 686), "开机时提醒你排查电源和硬盘隐患。", font=f_sub, fill=(186, 230, 253, 250), anchor="lt")

# ---------------- feature pills ----------------
f_pill = font("msyh.ttc", 25)
pills = (("异常关机自动检测", "全屏 / 弹窗提醒"), ("连续 2 次才提醒", "主题色自由定制"))
for row, labels in enumerate(pills):
    x, y = 112, 804 + row * 64
    for label in labels:
        tw = draw.textlength(label, font=f_pill)
        w = int(tw) + 61
        draw.rounded_rectangle((x, y, x + w, y + 50), radius=25, fill=(15, 23, 42, 155),
                               outline=(96, 165, 250, 105), width=2)
        draw.ellipse((x + 21, y + 20, x + 31, y + 30), fill=(56, 189, 248, 255))
        draw.text((x + 41, y + 12), label, font=f_pill, fill=(226, 232, 240, 255), anchor="lt")
        x += w + 16

# ---------------- product window ----------------
card = Image.open(SHOT).convert("RGBA").resize((SW, SH), Image.Resampling.LANCZOS)
mask = Image.new("L", (SW, SH), 0)
ImageDraw.Draw(mask).rounded_rectangle((0, 0, SW - 1, SH - 1), radius=24, fill=255)
window = Image.new("RGBA", (SW, SH), (0, 0, 0, 0))
window.paste(card, (0, 0), mask)

blue_glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
ImageDraw.Draw(blue_glow).rounded_rectangle((SX - 6, SY - 6, SX + SW + 6, SY + SH + 6), radius=30,
                                            fill=(37, 99, 235, 150))
blue_glow = blue_glow.filter(ImageFilter.GaussianBlur(38))
bg = Image.alpha_composite(bg, blue_glow)

shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
ImageDraw.Draw(shadow).rounded_rectangle((SX + 4, SY + 30, SX + SW + 4, SY + SH + 30), radius=28,
                                         fill=(0, 0, 0, 190))
shadow = shadow.filter(ImageFilter.GaussianBlur(26))
bg = Image.alpha_composite(bg, shadow)
bg.alpha_composite(window, (SX, SY))
draw = ImageDraw.Draw(bg)
draw.rounded_rectangle((SX - 2, SY - 2, SX + SW + 1, SY + SH + 1), radius=26,
                       outline=(125, 211, 252, 175), width=2)

# ---------------- facts under the window ----------------
stats = (("≥ 2 次", "连续异常才提醒", (253, 224, 71, 255)),
         ("0 秒", "默认进桌面即检测", (103, 232, 249, 255)),
         ("30 天", "日志过期自动清理", (110, 231, 183, 255)))
gap, pad = 20, 24
card_w = (SW - gap * 2) // 3
for i, (value, label, color) in enumerate(stats):
    x = SX + i * (card_w + gap)
    y = 812
    draw.rounded_rectangle((x, y, x + card_w, y + 112), radius=20, fill=(15, 23, 42, 160),
                           outline=(96, 165, 250, 78), width=2)
    draw.text((x + pad, y + 15), value, font=font("msyhbd.ttc", 37), fill=color, anchor="lt")
    draw.text((x + pad, y + 71), label, font=font("msyh.ttc", 22), fill=(203, 213, 225, 255), anchor="lt")

# ---------------- footer ----------------
draw.line((112, 962, 1808, 962), fill=(96, 165, 250, 44), width=2)
f_foot = font("msyh.ttc", 23)
draw.text((112, 988), "v2.6.0   ·   三春牛-创客   ·   MIT License", font=f_foot, fill=(148, 163, 184, 255), anchor="lt")
draw.text((1808, 988), "本地检测  ·  无需联网  ·  开源免费", font=f_foot, fill=(148, 163, 184, 255), anchor="rt")

os.makedirs(os.path.dirname(OUT), exist_ok=True)
bg.convert("RGB").save(OUT, "PNG", optimize=True)
print("hero written", OUT, bg.size)
