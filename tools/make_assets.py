# Generates the "Liquid Glass" texture kit used by the in-game UIs (mods that use this kit).
# GTA's native text is drawn BELOW ScriptHookV textures, so every element (panels, icons and text
# glyphs) is a PNG drawn with ScriptHookVDotNet CustomSprite in call order.
# Scale: 2 px per virtual UI unit (720 units = screen height).
import math, os, shutil, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

S = 2
# usage: python make_assets.py [output folder]   (default: <repo>/build/GlassUIKit). The folder is wiped first.
# The text and icon PNGs are rasterised from Windows system fonts on THIS machine; they are not redistributed.
OUT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "build", "GlassUIKit"))
FONTS = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts")
FONT_VAR = os.path.join(FONTS, "SegUIVar.ttf")
FONT_ICONS = os.path.join(FONTS, "SegoeIcons.ttf")


def save(img, rel):
    p = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    img.save(p, optimize=True)


# ---------------------------------------------------------------- shapes (numpy SDF, 4x supersampling)
def rrect_sdf(w, h, r, ss=4):
    ys, xs = np.mgrid[0:h * ss, 0:w * ss].astype(np.float32)
    px = (xs + 0.5) / ss
    py = (ys + 0.5) / ss
    qx = np.abs(px - w / 2) - (w / 2 - r)
    qy = np.abs(py - h / 2) - (h / 2 - r)
    outside = np.sqrt(np.maximum(qx, 0) ** 2 + np.maximum(qy, 0) ** 2)
    inside = np.minimum(np.maximum(qx, qy), 0)
    return outside + inside - r, py


def down(a, ss=4):
    h, w = a.shape[0] // ss, a.shape[1] // ss
    return a.reshape(h, ss, w, ss).mean(axis=(1, 3))


def glass(w, h, r, fill_rgb, fill_a, rim_top, rim_bot, sheen=0.0, glint=0.0, inner_shadow=0.0, stroke=1.6, solid_grad=False):
    """Rounded glass tile. Values are straight alpha. Rim brightness depends on height (light from above)."""
    ss = 4
    d, py = rrect_sdf(w, h, r, ss)
    cov = np.clip(0.5 - d, 0, 1)
    rim = cov * np.clip(0.5 + (d + stroke), 0, 1)
    t = np.clip(py / max(h, 1), 0, 1)
    rgb = np.zeros(d.shape + (3,), np.float32)
    base = np.array(fill_rgb, np.float32) / 255.0
    if solid_grad:  # tintable solid: multiply can only darken, so fake the gradient in the texture
        g = 0.84 + 0.16 * np.clip(1 - t / 0.45, 0, 1)
        rgb[:] = base * g[..., None]
    else:
        rgb[:] = base
    a = cov * fill_a
    if sheen > 0:  # soft white light in the top part
        s = sheen * np.clip(1 - t / 0.5, 0, 1) ** 1.6 * cov
        rgb = rgb * (1 - s[..., None]) + s[..., None]
        a = a + s * (1 - a)
    if inner_shadow > 0:  # thin darker band at the bottom edge inside the shape
        band = cov * np.clip(0.5 + (d + 3.0), 0, 1) * np.clip((t - 0.6) / 0.4, 0, 1) * inner_shadow
        rgb = rgb * (1 - band[..., None])
        a = a + band * (1 - a)
    ri = rim_bot + (rim_top - rim_bot) * (1 - t) ** 1.4
    if glint > 0:  # specular glint in the upper-left corner (Liquid Glass light direction)
        px = (np.mgrid[0:d.shape[0], 0:d.shape[1]][1].astype(np.float32) + 0.5) / ss
        g = glint * np.clip(1 - np.sqrt((px / max(r * 2.2, 1)) ** 2 + (py / max(r * 2.2, 1)) ** 2), 0, 1)
        ri = ri + g
    ri = np.clip(ri, 0, 1) * rim
    rgb = rgb * (1 - ri[..., None]) + ri[..., None]
    a = a + ri * (1 - a)
    out = np.dstack([down(rgb[..., i], ss) for i in range(3)] + [down(a, ss)])
    return Image.fromarray((np.clip(out, 0, 1) * 255).round().astype(np.uint8), "RGBA")


def shadow_tile(w, h, r, blur, alpha):
    pad = int(blur * 3)
    img = Image.new("L", (w + pad * 2, h + pad * 2), 0)
    ImageDraw.Draw(img).rounded_rectangle([pad, pad, pad + w - 1, pad + h - 1], radius=r, fill=int(255 * alpha))
    img = img.filter(ImageFilter.GaussianBlur(blur))
    rgba = Image.new("RGBA", img.size, (0, 0, 0, 0))
    rgba.putalpha(img)
    return rgba, pad


def slice9(img, c, name):
    """Cuts a tile into 9 pieces: corners c x c px, 4 px stretchable middle."""
    w, h = img.size
    xs = [0, c, w - c, w]
    ys = [0, c, h - c, h]
    names = [["tl", "t", "tr"], ["l", "c", "r"], ["bl", "b", "br"]]
    for j in range(3):
        for i in range(3):
            save(img.crop((xs[i], ys[j], xs[i + 1], ys[j + 1])), "glass/%s_%s.png" % (name, names[j][i]))


def slice3(img, c, name):
    w, h = img.size
    for i, (a, b) in enumerate([(0, c), (c, w - c), (w - c, w)]):
        save(img.crop((a, 0, b, h)), "glass/%s_%s.png" % (name, "lmr"[i]))


def build_glass():
    meta = []
    # (name, radius units, fill rgb, fill alpha, rim top, rim bottom, sheen, glint, inner shadow)
    panels = [
        ("panel", 18, (12, 15, 23), 0.74, 0.52, 0.10, 0.07, 0.30, 0.20),
        ("panelsolid", 18, (14, 18, 28), 0.93, 0.45, 0.10, 0.05, 0.25, 0.20),
        ("card", 12, (255, 255, 255), 0.055, 0.30, 0.07, 0.04, 0.12, 0.0),
        ("pill", 12, (255, 255, 255), 0.24, 0.75, 0.26, 0.18, 0.35, 0.0),
        ("field", 10, (0, 0, 0), 0.30, 0.10, 0.30, 0.0, 0.0, 0.0),
        ("bar", 16, (255, 255, 255), 0.10, 0.55, 0.12, 0.10, 0.25, 0.0),
    ]
    for name, ru, rgb, fa, rt, rb, sh, gl, ins in panels:
        r = ru * S
        size = r * 2 + 4
        tile = glass(size, size, r, rgb, fa, rt, rb, sheen=sh, glint=gl, inner_shadow=ins)
        slice9(tile, r, name)
        meta.append("nine %s %d" % (name, ru))
    for name, ru, blur, alpha in (("shadow", 18, 12, 0.46), ("shadowsm", 12, 6, 0.38)):
        r = ru * S
        tile, pad = shadow_tile(r * 2 + 4, r * 2 + 4, r, blur * S / 2, alpha)
        slice9(tile, r + pad, name)
        meta.append("nine %s %d pad %d" % (name, ru, pad // S))
    # capsules (3-slice), 20 units tall
    for name, fa, rt, rb, sh, solid in (("capglass", 0.18, 0.70, 0.22, 0.12, False), ("capsolid", 1.0, 0.0, 0.0, 0.0, True)):
        h = 20 * S
        r = h // 2
        tile = glass(h + 4, h, r, (255, 255, 255), fa, rt, rb, sheen=sh, stroke=1.5 if not solid else 0.01, solid_grad=solid)
        slice3(tile, r, name)
        meta.append("three %s 20" % name)
    # circles
    save(glass(96, 96, 48, (255, 255, 255), 0.20, 0.80, 0.25, sheen=0.16, glint=0.25), "glass/circleglass.png")
    save(glass(96, 96, 48, (255, 255, 255), 1.0, 0.0, 0.0, stroke=0.01, solid_grad=True), "glass/circlesolid.png")
    save(glass(24, 24, 12, (255, 255, 255), 1.0, 0.0, 0.0, stroke=0.01), "glass/dot.png")
    ys, xs = np.mgrid[0:128, 0:128].astype(np.float32)
    rr = np.sqrt((xs - 63.5) ** 2 + (ys - 63.5) ** 2) / 64.0
    ga = np.clip(1 - rr, 0, 1) ** 2.2
    glow = np.dstack([np.ones_like(ga)] * 3 + [ga])
    save(Image.fromarray((glow * 255).astype(np.uint8), "RGBA"), "glass/glow.png")
    # 1 px white for lines/separators
    save(Image.new("RGBA", (4, 4), (255, 255, 255, 255)), "glass/px.png")
    return meta


# ---------------------------------------------------------------- icons
ICONS = {
    "car": 0xE804, "carfront": 0xE7EC, "star": 0xE735, "heartpulse": 0xE95E, "flame": 0xECAD,
    "plane": 0xE709, "headset": 0xE7F6, "shield": 0xEA18, "location": 0xE81D, "person": 0xE77B,
    "people": 0xE716, "close": 0xE711, "check": 0xE73E, "warning": 0xE7BA, "info": 0xE946,
    "refresh": 0xE72C, "search": 0xE721, "add": 0xE710, "robot": 0xE99A, "package": 0xE7B8,
    "cube": 0xEBD2, "open": 0xE8A7, "filter": 0xE71C, "folder": 0xE8B7, "city": 0xEC06,
    "bug": 0xEBE8, "leaf": 0xEC0A, "play": 0xE768, "sparkle": 0xF133, "more": 0xE712,
    "grid": 0xF0E2, "chip": 0xE950, "pencil": 0xE70F, "library": 0xE8F1, "bolt": 0xE945,
    "power": 0xE7E8, "chevron": 0xE76C, "starline": 0xE734, "globe": 0xE774, "clock": 0xE823,
    "back": 0xE72B,
}


def icon_glyph(cp, px=96):
    font = ImageFont.truetype(FONT_ICONS, int(px * 0.78))
    img = Image.new("RGBA", (px, px), (255, 255, 255, 0))
    d = ImageDraw.Draw(img)
    ch = chr(cp)
    bbox = d.textbbox((0, 0), ch, font=font)
    if bbox[2] - bbox[0] <= 0:
        return None
    x = (px - (bbox[2] - bbox[0])) / 2 - bbox[0]
    y = (px - (bbox[3] - bbox[1])) / 2 - bbox[1]
    d.text((x, y), ch, font=font, fill=(255, 255, 255, 255))
    return img


def icon_motorcycle(px=96):
    ss = 8
    big = Image.new("L", (px * ss, px * ss), 0)
    d = ImageDraw.Draw(big)
    w = int(5.2 * ss)
    def P(x, y): return (x * px * ss / 96.0, y * px * ss / 96.0)
    for cx in (22, 74):  # wheels
        r = 15
        d.ellipse([P(cx - r, 62 - r), P(cx + r, 62 + r)], outline=255, width=w)
    d.line([P(22, 62), P(40, 40), P(58, 40), P(74, 62)], fill=255, width=w, joint="curve")
    d.line([P(40, 40), P(48, 54), P(58, 40)], fill=255, width=w, joint="curve")
    d.line([P(58, 40), P(64, 24), P(74, 22)], fill=255, width=w, joint="curve")   # fork + bars
    d.line([P(34, 36), P(50, 34)], fill=255, width=w)                            # seat
    mask = big.resize((px, px), Image.LANCZOS)
    img = Image.new("RGBA", (px, px), (255, 255, 255, 0))
    img.putalpha(mask)
    return img


def build_icons():
    missing = []
    for name, cp in ICONS.items():
        img = icon_glyph(cp)
        if img is None:
            missing.append(name)
            continue
        save(img, "icons/%s.png" % name)
    save(icon_motorcycle(), "icons/moto.png")
    return missing


# ---------------------------------------------------------------- glyph fonts
CHARS = "".join(chr(c) for c in range(33, 127)) + "àâäçéèêëîïôöùûüÿœæÀÂÄÇÉÈÊËÎÏÔÖÙÛÜŸŒÆ«»’‘“”…–—°·€•×←↑→↓"
MULTI = set("abcdefghijklmnopqrstuvwxyzàâçéèêëîïôöùûü0123456789.,'’-:/()%")


def build_font(set_name, instance, px, copies_hot):
    font = ImageFont.truetype(FONT_VAR, px)
    font.set_variation_by_name(instance)
    asc, desc = font.getmetrics()
    line_h = asc + desc
    pad = int(math.ceil(px * 0.12)) + 2
    rows = []
    space_adv = font.getlength(" ")
    for ch in CHARS:
        adv = font.getlength(ch)
        if adv <= 0:
            continue
        cw = int(math.ceil(adv)) + pad * 2
        chh = line_h + pad * 2
        glyph = Image.new("L", (cw, chh), 0)
        ImageDraw.Draw(glyph).text((pad, pad), ch, font=font, fill=255, anchor="la")
        if glyph.getbbox() is None:
            continue
        shadow = glyph.filter(ImageFilter.GaussianBlur(1.1)).point(lambda v: int(v * 0.55))
        img = Image.new("RGBA", (cw, chh), (0, 0, 0, 0))
        sh = Image.new("RGBA", (cw, chh), (0, 0, 0, 0))
        sh.putalpha(shadow)
        img.alpha_composite(sh, (0, 1))
        white = Image.new("RGBA", (cw, chh), (255, 255, 255, 0))
        white.putalpha(glyph)
        img.alpha_composite(white)
        copies = copies_hot if ch in MULTI else 1
        code = ord(ch)
        save(img, "glyphs/%s/%d.png" % (set_name, code))
        for k in range(1, copies):
            save(img, "glyphs/%s/%d_%d.png" % (set_name, code, k))
        rows.append("%d %.3f %d %d %d" % (code, adv, cw, chh, copies))
    with open(os.path.join(OUT, "glyphs", set_name, "metrics.txt"), "w", encoding="ascii") as f:
        f.write("# px ascent descent lineheight pad space\n")
        f.write("%d %d %d %d %d %.3f\n" % (px, asc, desc, line_h, pad, space_adv))
        f.write("# code advance cellw cellh copies\n")
        f.write("\n".join(rows) + "\n")
    return len(rows)


def main():
    if os.path.isdir(OUT):
        shutil.rmtree(OUT)
    os.makedirs(OUT)
    meta = build_glass()
    missing = build_icons()
    counts = {
        "text": build_font("text", "Regular", 26, 3),
        "semi": build_font("semi", "Semibold Text", 26, 3),
        "display": build_font("display", "Semibold Display", 40, 2),
    }
    with open(os.path.join(OUT, "kit.txt"), "w", encoding="ascii") as f:
        f.write("GlassKit 1 scale=%d\n" % S)
        f.write("\n".join(meta) + "\n")
    files = sum(len(fs) for _, _, fs in os.walk(OUT))
    size = sum(os.path.getsize(os.path.join(dp, fn)) for dp, _, fs in os.walk(OUT) for fn in fs)
    print("glyphs", counts, "missing_icons", missing, "files", files, "bytes", size)
    if missing:
        sys.exit(1)


if __name__ == "__main__":
    main()
