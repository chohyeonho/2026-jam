"""gen_dialogue_box.py — VN 대화창 그림(판, 이름표, 넘김 표시)을 PNG로 만든다.

실행: python tools/gen_dialogue_box.py [출력 폴더] (Pillow 필요, 기본 출력 Assets/Art/UI/VN)
출력과 9-slice 여백(왼, 아래, 오른, 위 — Unity spriteBorder 차례):
  DialoguePanel.png  판. 여백 MARGIN+44, MARGIN+24, MARGIN+44, MARGIN+44.
                     그림 둘레 MARGIN 픽셀은 흐린 빛이라, Image 칸을 판보다 MARGIN씩 넓게 잡는다.
  NameTag.png        이름표. 여백 MARGIN+16, MARGIN+8, MARGIN+30, MARGIN+8.
  ContinueMark.png   넘김 표시(»). 늘리지 않는다.
.meta는 만들지 않는다. 처음 넣을 때 Unity가 만든 meta에 위 여백을 넣고, 다시 뽑을 때는 meta를 그대로 둔다.

시안(대화창 시안 이미지, 너비 2100px 판)을 게임 판 너비 1520px에 맞춰 0.72배로 옮겼다.
판: 어두운 청록 바탕, 위쪽 모서리 아래가 밝다가 바탕색으로 내려가고, 위 테두리에서 INSET 아래에 크림색 선이
가로로 지나 오른쪽 끝에서 비스듬히 내려간다. 선의 왼쪽 끝은 이름표 밑에 들어간다.
이름표: 크림색 바탕, 왼쪽 청록 띠, 오른쪽 끝이 뾰족하다.
"""
import os
import sys
from PIL import Image, ImageDraw, ImageFilter

SS = 4            # 매끄러운 가장자리를 위한 확대 배율. 이 배율로 그린 뒤 줄인다.
MARGIN = 12       # 바깥 빛 여백

BASE = (25, 45, 55)          # 판 바탕
TOP_LIGHT = (60, 88, 94)     # 위 테두리 바로 아래의 밝은 색
RIM = (46, 71, 75)           # 판 둘레 테
LINE = (236, 233, 218)       # 위 선, 넘김 표시
GLOW = (150, 190, 185)       # 바깥 빛
PANEL_ALPHA = 238

CREAM = (229, 226, 207)
STRIPE = (20, 100, 105)

RADIUS = 18
INSET = 7         # 판 위 끝에서 선까지
LINE_W = 2
DIAG = 24         # 선 오른쪽 끝이 비스듬히 내려가는 길이(가로, 세로 같다)


def finish(big, glow_alpha):
    """확대해 그린 그림을 줄이고, 둘레에 흐린 빛을 깐다."""
    w, h = big.size[0] // SS, big.size[1] // SS
    img = big.resize((w, h), Image.LANCZOS)
    a = img.getchannel('A').point(lambda v: 255 if v > 0 else 0)
    glow = Image.new('RGBA', (w, h), GLOW + (0,))
    glow.putalpha(a.filter(ImageFilter.GaussianBlur(5)).point(lambda v: int(v * glow_alpha)))
    out = Image.new('RGBA', (w, h))
    out.alpha_composite(glow)
    out.alpha_composite(img)
    return out


def panel():
    # 늘어나는 가운데가 있는 최소 크기로 그린다. 가로 가운데·세로 가운데는 한 가지 색이라 늘여도 같다.
    bw, bh = 2 * MARGIN + 44 + 8 + 44, 2 * MARGIN + 44 + 8 + 24
    big = Image.new('RGBA', (bw * SS, bh * SS))
    d = ImageDraw.Draw(big)
    m, r = MARGIN * SS, RADIUS * SS
    x0, y0, x1, y1 = m, m, bw * SS - m - 1, bh * SS - m - 1
    d.rounded_rectangle((x0, y0, x1, y1), r, fill=RIM + (PANEL_ALPHA,))
    rim = 2 * SS
    # 바탕: 위 여백 안에서 밝은 색이 바탕색으로 내려간다. 그 아래는 한 색이다.
    fade = 36 * SS
    for y in range(y0 + rim, y1 - rim + 1):
        t = min(1.0, max(0.0, (y - y0) / fade))
        c = tuple(round(TOP_LIGHT[i] + (BASE[i] - TOP_LIGHT[i]) * t) for i in range(3))
        d.line((x0 + rim, y, x1 - rim, y), fill=c + (PANEL_ALPHA,))
    mask = Image.new('L', big.size)
    ImageDraw.Draw(mask).rounded_rectangle((x0 + rim, y0 + rim, x1 - rim, y1 - rim), r - rim, fill=255)
    inner = big.copy()
    big = Image.new('RGBA', big.size)
    ImageDraw.Draw(big).rounded_rectangle((x0, y0, x1, y1), r, fill=RIM + (PANEL_ALPHA,))
    big.paste(inner, (0, 0), mask)
    d = ImageDraw.Draw(big)
    ly = y0 + INSET * SS
    lw = LINE_W * SS
    right = x1 - (11 + DIAG) * SS
    d.line((x0 + (RADIUS + 10) * SS, ly, right, ly), fill=LINE + (255,), width=lw)
    d.line((right, ly, right + DIAG * SS, ly + DIAG * SS), fill=LINE + (255,), width=lw)
    return finish(big, 0.35)


def name_tag():
    w, h = 2 * MARGIN + 16 + 8 + 30, 2 * MARGIN + 8 + 34 + 8
    big = Image.new('RGBA', (w * SS, h * SS))
    d = ImageDraw.Draw(big)
    m = MARGIN * SS
    x0, y0, x1, y1 = m, m, w * SS - m, h * SS - m
    tip = 18 * SS
    mid = (y0 + y1) // 2
    d.polygon([(x0, y0), (x1 - tip, y0), (x1, mid), (x1 - tip, y1), (x0, y1)], fill=CREAM + (255,))
    d.rectangle((x0, y0, x0 + 8 * SS, y1), fill=STRIPE + (255,))
    return finish(big, 0.45)


def continue_mark():
    w, h = 30, 26
    big = Image.new('RGBA', (w * SS, h * SS))
    d = ImageDraw.Draw(big)
    lw = 3 * SS
    for ox in (3, 13):
        x, top, bot, mid = ox * SS, 4 * SS, (h - 4) * SS, h * SS // 2
        d.line((x, top, x + 10 * SS, mid, x, bot), fill=LINE + (255,), width=lw, joint='curve')
    return big.resize((w, h), Image.LANCZOS)


if __name__ == '__main__':
    out_dir = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Art/UI/VN'
    os.makedirs(out_dir, exist_ok=True)
    for name, img in (('DialoguePanel', panel()), ('NameTag', name_tag()), ('ContinueMark', continue_mark())):
        path = f'{out_dir}/{name}.png'
        img.save(path)
        print(path, img.size)
