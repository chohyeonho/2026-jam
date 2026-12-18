# 제삼자 자산

이 저장소에 들인 남의 자산과 그 출처, 판, 라이선스를 적는다.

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

## Galmuri11

- 주소: https://github.com/quiple/galmuri
- 받은 파일: 커밋 71e1cacf1437a11220307120e63e30bc275312d4 (main)의 `dist/Galmuri11.ttf`, 5,376,428바이트, SHA-256 e24256f42e43713d2ea086a1e1669d78b968f5b3cc547e5c157f0606ffa5def1. 같은 dist의 비트맵 파일 이름이 2.40.4이고, 그때 최신 릴리스는 v2.40.4(커밋 bdb86ae89466a361eb8df861222736b81ff975ef)다. package.json의 version 칸은 2.40.3으로 남아 있다.
- 받은 날: 2026-12-18
- 라이선스: SIL Open Font License 1.1 (OFL). 전문은 저장소 `ofl.md`를 그대로 둔 `Assets/Art/Core/Fonts/Galmuri11-OFL.txt`
- 우리 파일: `Assets/Art/Core/Fonts/Galmuri11.ttf`는 받은 그대로이고, `Assets/Art/Core/Fonts/Galmuri11 Raster.asset`은 그것으로 만든 TMP 글꼴 에셋이다(Dynamic, 12pt, 여백 2, RASTER_HINTED, 1024x1024, Point).

## Neo둥근모 (NeoDunggeunmo)

- 주소: https://github.com/neodgm/neodgm
- 받은 파일: 릴리스 v1.601의 https://github.com/neodgm/neodgm/releases/download/v1.601/neodgm.ttf, 651,044바이트, SHA-256 77305267996073aae07bad9313dad2e306a4128e55bfafbed4c41558fee57b4d. 태그 커밋은 cbe9a3c6b7067c62612570ee1261b39a31e5061b(main과 같다). 저장소에는 TTF가 없고(.gitignore) 릴리스에만 있어 릴리스에서 받았다.
- 받은 날: 2026-12-18
- 라이선스: SIL Open Font License 1.1 (OFL). 전문은 저장소 `LICENSE.txt`를 그대로 둔 `Assets/Art/Core/Fonts/NeoDunggeunmo-OFL.txt`. Neo둥근모는 게임 파일에 넣는 것을 허용하고, 저작권 고지와 라이선스 전문을 사용자가 볼 수 있는 곳에 두라고 안내한다.
- 우리 파일: `Assets/Art/Core/Fonts/NeoDunggeunmo.ttf`는 받은 `neodgm.ttf`를 이름만 바꾼 것이고, `Assets/Art/Core/Fonts/NeoDunggeunmo Raster.asset`은 그것으로 만든 TMP 글꼴 에셋이다(Dynamic, 16pt, 여백 2, RASTER_HINTED, 1024x1024, Point).

## TextMeshPro 기본 자원

- `Assets/TextMesh Pro/`는 uGUI 2.7.0(com.unity.ugui)에 든 `TMP Essential Resources.unitypackage`를 GUID 그대로 들여온 것이다(e9005ac). 기본 글꼴 LiberationSans는 지우지 않고 두며, 그 라이선스는 그 안의 `Fonts/LiberationSans - OFL.txt`에 있다. TMP 설정의 기본 글꼴은 Galmuri11 Raster다.
