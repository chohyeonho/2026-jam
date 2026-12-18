"""cut_portrait_sheet.py — 흰 바탕에 표정을 가로로 나란히 그린 시트 한 장을 표정마다 바탕이 투명한 PNG로 자른다.

실행: python tools/cut_portrait_sheet.py <시트.png> <출력 폴더> <이름 접두> <표정1> <표정2> ... (Pillow 필요)
예: python tools/cut_portrait_sheet.py hero_sheet.png Assets/Art/Stage/VN Hero smile sad normal
  → Assets/Art/Stage/VN/Hero_smile.png, Hero_sad.png, Hero_normal.png

- 보이는 픽셀을 이어진 덩어리로 나눠 가장 큰 덩어리들을 인물로 본다. 표정은 왼쪽부터 적은 차례다.
- 바탕: 시트 가장자리에서 이어진 거의 흰 픽셀(세 채널 모두 BG_MIN 이상)을 지운다. 선에 둘러싸인 흰 곳은 바탕처럼 무채색이고 HOLE_MIN 픽셀 이상일 때만 지운다. 따뜻한 흰색인 셔츠와 작은 눈 반짝임은 남는다.
- 가장자리: 지운 바탕에서 EDGE 픽셀 안쪽까지는 흰 바탕이 섞인 색으로 보고, 밝기로 알파를 셈한 뒤 흰색을 걷어 낸다.
- 모든 표정을 같은 크기로 자르고, 머리 가운데와 아래 끝을 같은 자리에 맞춘다. 표정을 바꿔 끼워도 인물이 움직이지 않게 하려는 것이다.
"""
import sys
from collections import deque
from PIL import Image

BG_MIN = 236  # 이 값 이상이면 바탕 후보
EDGE = 2      # 가장자리 섞임을 다룰 너비(픽셀)
PAD = 4       # 잘라 낸 그림 둘레에 남길 투명 여백
HEAD_ROWS = 300   # 머리 가운데를 잴 때 쓸 위쪽 줄 수
HOLE_MIN = 12     # 둘러싸인 흰 곳을 지울 최소 픽셀 수
HOLE_WHITE = 248  # 지울 흰 곳의 평균 채널 하한
HOLE_TINT = 6     # 지울 흰 곳의 평균 채널 차이 상한(무채색)


def cut(sheet_path, out_dir, prefix, states):
    im = Image.open(sheet_path).convert('RGB')
    w, h = im.size
    px = im.load()
    bg = bytearray(w * h)
    q = deque()

    def is_light(x, y):
        r, g, b = px[x, y]
        return r >= BG_MIN and g >= BG_MIN and b >= BG_MIN

    for x in range(w):
        for y in (0, h - 1):
            if is_light(x, y) and not bg[y * w + x]:
                bg[y * w + x] = 1; q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if is_light(x, y) and not bg[y * w + x]:
                bg[y * w + x] = 1; q.append((x, y))
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny * w + nx] and is_light(nx, ny):
                bg[ny * w + nx] = 1; q.append((nx, ny))

    # 선에 둘러싸인 밝은 곳 가운데 바탕처럼 무채색 흰색인 곳(머리카락 사이 틈, 머리 뒤 흰 테)도 지운다.
    # 셔츠는 따뜻한 흰색이라 남고, 눈의 반짝임은 HOLE_MIN보다 작아 남는다.
    seen = bytearray(bg)
    for y0 in range(h):
        for x0 in range(w):
            i0 = y0 * w + x0
            if seen[i0] or not is_light(x0, y0):
                continue
            seen[i0] = 1
            comp = [i0]
            q = deque([(x0, y0)])
            while q:
                x, y = q.popleft()
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    j = ny * w + nx
                    if 0 <= nx < w and 0 <= ny < h and not seen[j] and is_light(nx, ny):
                        seen[j] = 1; comp.append(j); q.append((nx, ny))
            if len(comp) < HOLE_MIN:
                continue
            sums = [0, 0, 0]
            for j in comp:
                c = px[j % w, j // w]
                sums[0] += c[0]; sums[1] += c[1]; sums[2] += c[2]
            mean = [s / len(comp) for s in sums]
            if min(mean) >= HOLE_WHITE and max(mean) - min(mean) <= HOLE_TINT:
                for j in comp:
                    bg[j] = 1

    # 바탕에서 EDGE 픽셀 안의 인물 픽셀까지의 거리
    dist = [0] * (w * h)
    q = deque()
    for i in range(w * h):
        if bg[i]:
            q.append(i)
    while q:
        i = q.popleft()
        d = dist[i]
        if d >= EDGE:
            continue
        x, y = i % w, i // w
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h:
                j = ny * w + nx
                if not bg[j] and dist[j] == 0:
                    dist[j] = d + 1; q.append(j)

    out = Image.new('RGBA', (w, h))
    op = out.load()
    for y in range(h):
        for x in range(w):
            i = y * w + x
            r, g, b = px[x, y]
            if bg[i]:
                op[x, y] = (0, 0, 0, 0)
            elif dist[i]:
                # 흰 바탕 위에 알파 a로 얹힌 색으로 보고 a와 본래 색을 되짚는다.
                a = max(1, 255 - min(r, g, b))
                a = min(255, a * 2)
                f = a / 255
                un = lambda c: max(0, min(255, round((c - 255 * (1 - f)) / f)))
                op[x, y] = (un(r), un(g), un(b), a)
            else:
                op[x, y] = (r, g, b, 255)

    figures = split_figures(out, len(states))
    # 머리 가운데를 맞춘 자리로 모두 같은 크기에 얹는다. 아래 끝은 시트에서처럼 같은 줄이다.
    heads = [head_center_x(f, b) for f, b in figures]
    left = max(hc - b[0] for (f, b), hc in zip(figures, heads))
    right = max(b[2] - hc for (f, b), hc in zip(figures, heads))
    top = min(b[1] for f, b in figures)
    bottom = max(b[3] for f, b in figures)
    cw = round(left + right) + 2 * PAD
    ch = bottom - top + 2 * PAD
    for (fig, box), hc, state in zip(figures, heads, states):
        piece = Image.new('RGBA', (cw, ch))
        piece.paste(fig.crop(box), (round(PAD + left - (hc - box[0])), PAD + box[1] - top))
        path = f'{out_dir}/{prefix}_{state}.png'
        piece.save(path)
        print(path, piece.size)


def split_figures(out, n):
    """보이는 픽셀을 이어진 덩어리로 나눠, 가장 큰 n개를 인물로 본다. 작은 덩어리(떨어진 머리카락 끝 등)는
    가로 가운데가 가장 가까운 인물에 붙인다. 이웃 표정의 머리카락이 끼어들지 않게 하려는 것이다.
    인물은 왼쪽부터의 차례로 돌려준다."""
    w, h = out.size
    alpha = out.getchannel('A').load()
    label = [0] * (w * h)
    comps = []
    for y0 in range(h):
        for x0 in range(w):
            if alpha[x0, y0] == 0 or label[y0 * w + x0]:
                continue
            cid = len(comps) + 1
            label[y0 * w + x0] = cid
            pixels = [y0 * w + x0]
            q = deque([(x0, y0)])
            while q:
                x, y = q.popleft()
                for nx in (x - 1, x, x + 1):
                    for ny in (y - 1, y, y + 1):
                        if 0 <= nx < w and 0 <= ny < h:
                            j = ny * w + nx
                            if not label[j] and alpha[nx, ny] > 0:
                                label[j] = cid; pixels.append(j); q.append((nx, ny))
            comps.append(pixels)
    order = sorted(range(len(comps)), key=lambda c: -len(comps[c]))
    main = sorted(order[:n], key=lambda c: sum(j % w for j in comps[c]) / len(comps[c]))
    centers = [sum(j % w for j in comps[c]) / len(comps[c]) for c in main]
    owner = {c: k for k, c in enumerate(main)}
    for c in order[n:]:
        cx = sum(j % w for j in comps[c]) / len(comps[c])
        owner[c] = min(range(n), key=lambda k: abs(centers[k] - cx))
    src = out.load()
    figs = [Image.new('RGBA', (w, h)) for _ in range(n)]
    dst = [f.load() for f in figs]
    for c, pixels in enumerate(comps):
        d = dst[owner[c]]
        for j in pixels:
            x, y = j % w, j // w
            d[x, y] = src[x, y]
    return [(f, f.getbbox()) for f in figs]


def head_center_x(fig, box):
    """위에서 HEAD_ROWS줄 안의 불투명 픽셀 가로 평균. 표정이 바뀌어도 머리가 같은 자리에 오게 맞출 기준이다."""
    a = fig.getchannel('A').load()
    xs = [x for y in range(box[1], min(box[3], box[1] + HEAD_ROWS)) for x in range(box[0], box[2]) if a[x, y] > 128]
    return sum(xs) / len(xs)

if __name__ == '__main__':
    if len(sys.argv) < 5:
        print(__doc__)
        sys.exit(1)
    cut(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:])
