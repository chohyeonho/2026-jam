# 가져다 쓴 것

## Yarn Spinner

- 패키지: `dev.yarnspinner.unity` 3.3.2, 태그 `v3.3.2` (`Packages/manifest.json`에서 `https://github.com/YarnSpinnerTool/YarnSpinner-Unity.git#v3.3.2`로 받는다)
- 주소: https://github.com/YarnSpinnerTool/YarnSpinner-Unity
- 라이선스: MIT License, Copyright (c) 2025 Yarn Spinner Pty. Ltd.
- 쓰는 곳: [비주얼노벨 샘플](samples.md#비주얼노벨)의 대사와 공식 Dialogue System 프리팹(`Prefabs/Dialogue System.prefab`의 Line Presenter, Options Presenter). 패키지 안은 고치지 않는다.

## raster-game-skill

- 주소: https://github.com/hyun2xyz/raster-game-skill
- 커밋: `be07fc8e0475634a31b303401facd0dfa9280a9c` (main)
- 라이선스: MIT License, Copyright (c) 2026 hyun2xyz (전문은 아래)
- 쓰는 곳 (비주얼노벨): 코드나 글을 옮겨 오지 않았다. `AGENTS.md`의 Twine scene pacing, Live Twine edits 절과 `docs/twine-workflow.md`, `docs/twine-live.md`의 작업 방식(장면마다 고정 번호와 `scene-001` 태그, 지운 번호는 비워 둠, 한 장면을 끝내고 플레이한 뒤 다음 장면, 번호로 말해 고치고 다시 플레이, 바꿀 것마다 고칠 자리 표)을 [비주얼노벨 샘플](samples.md#비주얼노벨)의 Yarn 대본에 맞게 옮겨 적었다.
- 가져온 것 (렌더러): `src/renderers.js`의 세 렌더러(디더, 픽셀, 클레이 아스키)의 방식과 값. 표(BAYER, INKS, PIXEL_PALETTE, CLAY_COLORS, GLYPHS)와 셈을 URP 풀스크린 셰이더로 한 줄씩 옮겼다.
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

## Noto Sans KR

- 주소: https://github.com/notofonts/noto-cjk
- 받은 파일: https://raw.githubusercontent.com/notofonts/noto-cjk/main/Sans/SubsetOTF/KR/NotoSansKR-Regular.otf (4,644,748바이트), 라이선스 https://raw.githubusercontent.com/notofonts/noto-cjk/main/Sans/LICENSE
- 받은 날: 2026-12-18 (main 가지)
- 라이선스: SIL Open Font License 1.1. 전문은 `Assets/Art/Core/Fonts/OFL.txt`
- 우리 파일: `Assets/Art/Core/Fonts/NotoSansKR-Regular.otf`는 받은 그대로이고, `Assets/Art/Core/Fonts/NotoSansKR-Regular SDF.asset`은 그것으로 만든 TMP 글꼴 에셋이다(Dynamic, 90pt, 여백 9, SDFAA, 1024x1024).

## TextMeshPro 기본 자원

- `Assets/TextMesh Pro/`는 uGUI 2.7.0(com.unity.ugui)에 든 `TMP Essential Resources.unitypackage`를 그대로 들여온 것이다. 기본 글꼴 LiberationSans의 라이선스는 그 안의 `Fonts/LiberationSans - OFL.txt`에 있다.
