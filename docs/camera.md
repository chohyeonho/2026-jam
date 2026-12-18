# 카메라: 픽셀 퍼펙트 카메라를 쓰지 않는다

## 쓰지 않는 것

- Pixel Perfect Camera, Cinemachine Pixel Perfect 확장, 픽셀 스냅을 쓰지 않는다(현호님 말씀).
- 까닭: 카메라가 한 픽셀씩 끊겨 움직여 보이고, 도는 물체를 뭉갠다.
- manifest에 com.unity.2d.pixel-perfect를 두지 않는다. PixelPerfectCamera 타입은 URP 패키지 안에 있으니 패키지 코드는 건드리지 않는다.

## 틈을 막는 세 길

1. 씬 뷰 Grid Snap 크기를 1/PPU로 둔다. 손으로 놓는 타일과 스프라이트가 픽셀 칸에 맞는다.
2. 스크립트로 움직일 때 `Mathf.Round(pos * ppu) / ppu`로 맞춘다. 그린 자리만 맞추고, 맞춘 값은 다음 이동 셈에 쓰지 않는다.
3. 꼭 필요한 곳만 셰이더로 골라 스냅한다. 도는 물체에는 쓰지 않는다.

6000.7 URP에서 하는 자세한 법은 뒤에 더한다.
