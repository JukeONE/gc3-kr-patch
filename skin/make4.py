# 주크박스 스킨: 버튼 5개(설치/복원/폴더/실행/닫기) → 4개(설치/복원/폴더/닫기)
# 버튼 간격은 그대로 두고 4개를 가운데로 모아 다시 배치. 빈 자리는 판넬 배경으로 채움.
import sys
from PIL import Image, ImageFilter
import numpy as np
src, dst = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGBA'); a = np.asarray(im).astype(np.float32)
OLD_C = [147, 211, 275, 339, 403]          # 기존 버튼 가운데 x
STEP = 64; MID = 275
NEW_C = [MID - STEP*3//2 + STEP*i for i in range(4)]   # 179, 243, 307, 371
Y0, Y1 = 797, 886                           # LED~버튼 아래 그림자까지
X0, X1 = 112, 438                           # 다시 칠할 판넬 범위
HALF = 29                                   # 버튼 조각 반폭 (틀+그림자 포함)
# 1) 판넬 배경: 버튼 사이 틈 열의 값으로 줄마다 채우기
gaps = []
for c0, c1 in zip(OLD_C, OLD_C[1:]):
    m = (c0 + c1)//2; gaps.append(a[Y0:Y1, m-4:m+4])
g = np.concatenate(gaps, 1)
rowcol = np.median(g, 1)                    # 줄마다 배경색
out = a.copy()
rng = np.random.default_rng(1)
tex = g.std(1).mean(0)[:3]
for y in range(Y0, Y1):
    out[y, X0:X1, :3] = rowcol[y-Y0, :3] + rng.normal(0, 1, (X1-X0, 3)) * tex * 0.6
    out[y, X0:X1, 3] = 255
# 좌우 끝은 원본과 자연스럽게 섞기
for k in range(8):
    t = k/8
    out[Y0:Y1, X0+k] = a[Y0:Y1, X0+k]*(1-t) + out[Y0:Y1, X0+k]*t
    out[Y0:Y1, X1-1-k] = a[Y0:Y1, X1-1-k]*(1-t) + out[Y0:Y1, X1-1-k]*t
# 2) 버튼 조각(설치/복원/폴더/닫기 자리 = 0,1,2,4번) 옮겨 붙이기 — 가장자리는 부드럽게
w = 2*HALF
mx = np.clip(np.minimum(np.arange(w)+0.5, w-np.arange(w)-0.5)/4, 0, 1)
for src_i, nc in zip([0, 1, 2, 4], NEW_C):
    oc = OLD_C[src_i]
    piece = a[Y0:Y1, oc-HALF:oc+HALF]
    m = mx[None, :, None]
    out[Y0:Y1, nc-HALF:nc+HALF] = piece*m + out[Y0:Y1, nc-HALF:nc+HALF]*(1-m)
# 위아래 경계 한 줄씩 살짝 섞기
for y, t in [(Y0, .5), (Y1-1, .5)]:
    out[y] = a[y]*t + out[y]*(1-t)
Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), 'RGBA').save(dst, optimize=True)
print('새 버튼 가운데 x:', NEW_C)
