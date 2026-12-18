# 샘플 씬

## RasterRenderers: 화면 그림체 바꾸기

`Assets/Scenes/Samples/RasterRenderers.unity`를 열고 플레이한다. 색 스프라이트 몇 개와 대사 한 줄이 있다.

- `1` 디더, `2` 픽셀, `3` 클레이 아스키. 켜진 것의 번호를 다시 누르거나 `0`을 누르면 모두 꺼진다. 한 번에 하나만 켜진다.
- 대사 글자(TMP)는 Screen Space - Overlay 캔버스에 있어 효과를 받지 않는다. 효과를 받지 않을 글자는 이 캔버스 모드로 둔다.
- 대사는 한글이다. 한글 글꼴은 `Assets/Art/Core/Fonts/NotoSansKR-Regular SDF.asset`이고, 한글을 쓸 TMP 글자의 Font Asset 칸에 이것을 넣는다. Dynamic 에셋이라 쓰인 한글 음절이 실행 중 아틀라스에 채워진다(Noto Sans KR, docs/third-party.md).
- 세 렌더러는 [raster-game-skill](https://github.com/hyun2xyz/raster-game-skill)의 `src/renderers.js`를 옮긴 것이다(docs/third-party.md).

### 다른 씬에서 쓰기

`Raster Renderer Switch` 오브젝트를 그 씬에 복사한다. 효과는 URP 렌더러 에셋(`Assets/Settings/PC_Renderer.asset`, `Mobile_Renderer.asset`)의 Full Screen Pass Renderer Feature 셋(`Raster Dither`, `Raster Pixel`, `Raster Clay ASCII`)이고, 에셋에서는 꺼 두었다가 이 컴포넌트가 켜진 동안만 켠다. 그래서 컴포넌트가 없는 씬은 그대로 그려진다.

### 인스펙터 칸 (RasterRendererSwitch)

| 칸 | 뜻 |
| --- | --- |
| Dither Features, Pixel Features, Clay Ascii Features | 각 렌더러의 Renderer Feature. 렌더러 에셋마다 하나씩, PC와 Mobile 둘이 들어 있다 |
| Start Mode | 컴포넌트가 켜질 때 켤 렌더러(None, Dither, Pixel, ClayAscii) |
| Number Keys | 끄면 1, 2, 3, 0 키로 바꾸지 않는다 |

UnityEvent(버튼의 On Click 등)에서 부를 메서드: `ShowDither()`, `ShowPixel()`, `ShowClayAscii()`, `ShowNone()`, `ShowNumber(int)`(0은 끔, 1에서 3은 위 번호).

### 렌더러 값

값은 머티리얼(`Assets/Art/Core/Raster/RasterDither.mat`, `RasterPixel.mat`, `RasterClayAscii.mat`)에서 바꾼다. 기본값이 원본 값이다.

- 디더: Grid width 432, Exposure 0, 잉크 `#142020`, `#ede4bb`
- 픽셀: Grid width 144 (팔레트 22색은 셰이더 안 표)
- 클레이 아스키: Glyph scale 1, Relief 1 (글리프 64개와 다섯 색 램프는 셰이더 안 표)
- 셋 모두: Matte `#142020`. "Lay the matte under the picture's alpha"를 켜면 화면의 알파가 1보다 작은 곳에 매트를 깐다(기본은 꺼짐)
