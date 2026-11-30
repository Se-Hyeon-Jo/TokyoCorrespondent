# 옷 이미지의 바깥 여백(짙은 파랑)을 가까운 옷 색으로 채운다. 이음새(겨드랑이 등)에서 여백 색이 번져 검게 보였다
import sys
from PIL import Image, ImageChops
def level(pre, mask, n):
    c = pre.resize((n, n), Image.BOX).load(); m = mask.resize((n, n), Image.BOX).load(); out = Image.new("RGB", (n, n)); o = out.load(); ok = {}
    for y in range(n):
        for x in range(n):
            w = m[x, y]
            if w > 2: r, g, b = c[x, y]; k = 255 / w; o[x, y] = (min(255, int(r * k)), min(255, int(g * k)), min(255, int(b * k))); ok[(x, y)] = True
    return out, ok
for path in sys.argv[1:]:
    im = Image.open(path).convert("RGBA"); rgb = im.convert("RGB"); W, H = im.size; bg = rgb.getpixel((2, 2))
    mask = Image.eval(ImageChops.difference(rgb, Image.new("RGB", im.size, bg)).convert("L"), lambda v: 255 if v > 2 else 0)
    pre = ImageChops.multiply(rgb, Image.merge("RGB", (mask, mask, mask)))
    levels = [level(pre, mask, n) for n in (256, 64, 16, 4)]
    fill = Image.new("RGB", (256, 256)); f = fill.load()
    for y in range(256):
        for x in range(256):
            for li, (img, ok) in enumerate(levels):
                s = img.size[0]; px, py = x * s // 256, y * s // 256
                if (px, py) in ok: f[x, y] = img.getpixel((px, py)); break
    fill = fill.resize((W, H), Image.BILINEAR)
    out = Image.composite(rgb, fill, mask); out.putalpha(im.getchannel("A")); out.save(path)
    print("padded", path, round(sum(1 for v in mask.resize((64, 64)).getdata() if v > 127) / 40.96), "% cloth")
