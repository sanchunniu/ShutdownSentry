"""Generate the application icon (rounded gradient tile + warning triangle)."""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

S = 1024
SS = 4  # supersampling for smooth shapes

def lerp_color(c1, c2, t):
    t = t[..., None]
    return (np.array(c1) * (1 - t) + np.array(c2) * t).astype(np.uint8)

# ---- background: diagonal indigo -> violet gradient ----
yy, xx = np.mgrid[0:S, 0:S]
t = (xx + yy) / (2.0 * (S - 1))
bg = lerp_color((79, 70, 229), (124, 58, 237), t)  # #4F46E5 -> #7C3AED
bg_img = Image.fromarray(bg, "RGB").convert("RGBA")

# soft highlight in the upper-left corner
hl = np.zeros((S, S), dtype=np.float32)
dist = np.sqrt((xx - S * 0.18) ** 2 + (yy - S * 0.10) ** 2) / (S * 0.72)
hl = np.clip(1.0 - dist, 0.0, 1.0) ** 2 * 0.20
hl_img = Image.fromarray((hl * 255).astype(np.uint8), "L")
white = Image.new("RGBA", (S, S), (255, 255, 255, 255))
white.putalpha(hl_img)
bg_img = Image.alpha_composite(bg_img, white)

# ---- rounded-square mask ----
mask = Image.new("L", (S * SS, S * SS), 0)
d = ImageDraw.Draw(mask)
d.rounded_rectangle([0, 0, S * SS - 1, S * SS - 1], radius=224 * SS, fill=255)
mask = mask.resize((S, S), Image.LANCZOS)
bg_img.putalpha(mask)

# ---- warning triangle (blur+threshold gives soft rounded corners) ----
pts = [(512 * SS, 205 * SS), (864 * SS, 790 * SS), (160 * SS, 790 * SS)]
tri = Image.new("L", (S * SS, S * SS), 0)
ImageDraw.Draw(tri).polygon(pts, fill=255)
tri = tri.filter(ImageFilter.GaussianBlur(15 * SS))
tri = tri.point(lambda p: 255 if p > 128 else 0).filter(ImageFilter.GaussianBlur(2 * SS))
geo = Image.new("RGBA", (S * SS, S * SS), (255, 255, 255, 0))
geo.putalpha(tri)

# shadow under the triangle
sh = Image.new("RGBA", (S * SS, S * SS), (0, 0, 0, 0))
sh_d = ImageDraw.Draw(sh)
sh_d.polygon([(p[0], p[1] + 22 * SS) for p in pts], fill=(23, 16, 64, 110))
sh = sh.filter(ImageFilter.GaussianBlur(26 * SS))
bg_img = Image.alpha_composite(bg_img, sh.resize((S, S), Image.LANCZOS).filter(ImageFilter.GaussianBlur(6)))
bg_img = Image.alpha_composite(bg_img, geo.resize((S, S), Image.LANCZOS))

# ---- exclamation mark ----
fg = Image.new("RGBA", (S * SS, S * SS), (0, 0, 0, 0))
f = ImageDraw.Draw(fg)
# stem, slightly tapered by drawing a rounded rectangle
f.rounded_rectangle([468 * SS, 356 * SS, 556 * SS, 596 * SS], radius=44 * SS, fill=(49, 46, 129, 255))
f.ellipse([468 * SS, 640 * SS, 556 * SS, 728 * SS], fill=(49, 46, 129, 255))
bg_img = Image.alpha_composite(bg_img, fg.resize((S, S), Image.LANCZOS))

# ---- export ----
bg_img.resize((256, 256), Image.LANCZOS).save("app-preview.png")
bg_img.save(
    "app.ico",
    format="ICO",
    sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (24, 24), (16, 16)],
)
print("icon written")
