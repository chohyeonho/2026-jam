# 바깥에서 가져온 것

## raster-game-skill

- 주소: https://github.com/hyun2xyz/raster-game-skill
- 커밋: be07fc8e0475634a31b303401facd0dfa9280a9c (main)
- 라이선스: MIT License, Copyright (c) 2026 hyun2xyz (전문은 아래)
- 가져온 것: `src/renderers.js`의 세 렌더러(디더, 픽셀, 클레이 아스키)의 방식과 값. 표(BAYER, INKS, PIXEL_PALETTE, CLAY_COLORS, GLYPHS)와 셈을 URP 풀스크린 셰이더로 한 줄씩 옮겼다.
- 우리 파일: `Assets/Art/Core/Raster/RasterCommon.hlsl`, `RasterDither.shader`, `RasterPixel.shader`, `RasterClayAscii.shader`. 각 파일 머리에 원본 주소, 커밋, 원본 줄을 적었다.

```
MIT License

Copyright (c) 2026 hyun2xyz

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## TextMeshPro 기본 자원

- `Assets/TextMesh Pro/`는 uGUI 2.7.0(com.unity.ugui)에 든 `TMP Essential Resources.unitypackage`를 그대로 들여온 것이다. 기본 글꼴 LiberationSans의 라이선스는 그 안의 `Fonts/LiberationSans - OFL.txt`에 있다.
