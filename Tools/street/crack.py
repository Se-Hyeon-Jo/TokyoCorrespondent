# 카메라 렌즈(화면)에 금이 간 모양. 맞은 자리에서 방사형으로 갈라지고, 고리 모양 금과 잔금이 난다
import math, random, sys
from PIL import Image, ImageDraw, ImageFilter
W, H = 1600, 900; cx, cy = int(W * .56), int(H * .42); random.seed(7)
img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
def line(pts, w, a):
    d.line([(x + 1.5, y + 1.5) for x, y in pts], fill=(0, 0, 0, int(a * .6)), width=w + 1)   # 금 아래 그늘
    d.line(pts, fill=(235, 240, 245, a), width=w)
def crack(x, y, ang, length, w, a, depth):
    pts = [(x, y)]; step = 22
    for i in range(int(length / step)):
        ang += random.uniform(-.05, .05) if random.random() > .12 else random.uniform(-.35, .35); x += math.cos(ang) * step; y += math.sin(ang) * step; pts.append((x, y))
        if depth < 2 and random.random() < .045: crack(x, y, ang + random.choice([-1, 1]) * random.uniform(.4, .9), length * random.uniform(.2, .45), max(1, w - 1), int(a * .8), depth + 1)
    line(pts, w, a)
    return pts
rays = []
for k in range(15):
    ang = k / 15 * math.tau + random.uniform(-.15, .15); rays.append((ang, crack(cx, cy, ang, random.uniform(380, 1100), 3, 230, 0)))
# 맞은 자리 둘레의 고리 금
for r in (38, 85, 150):
    for i in range(len(rays)):
        if random.random() < .75:
            a0, a1 = rays[i][0], rays[(i + 1) % len(rays)][0] + (math.tau if i == len(rays) - 1 else 0)
            pts = [(cx + math.cos(a0 + (a1 - a0) * t / 6) * (r + random.uniform(-6, 6)), cy + math.sin(a0 + (a1 - a0) * t / 6) * (r + random.uniform(-6, 6))) for t in range(7)]
            line(pts, 2, 200)
# 가운데 부서진 조각: 하얗게 뿌옇다
d.ellipse((cx - 26, cy - 22, cx + 26, cy + 22), fill=(240, 245, 250, 120))
for i in range(60):
    a = random.uniform(0, math.tau); r = random.uniform(4, 30); d.line([(cx, cy), (cx + math.cos(a) * r, cy + math.sin(a) * r)], fill=(255, 255, 255, 160), width=1)
img = img.filter(ImageFilter.GaussianBlur(.6)); img.save(sys.argv[1])
