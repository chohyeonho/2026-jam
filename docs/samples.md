# 샘플 씬

## RasterRenderers: 화면 그림체 바꾸기

`Assets/Scenes/Samples/RasterRenderers.unity`를 열고 플레이한다. 색 스프라이트 몇 개와 대사 한 줄이 있다.

- `1` 디더, `2` 픽셀, `3` 클레이 아스키. 켜진 것의 번호를 다시 누르거나 `0`을 누르면 모두 꺼진다. 한 번에 하나만 켜진다.
- 대사 글자(TMP)는 Screen Space - Overlay 캔버스에 있어 효과를 받지 않는다. 효과를 받지 않을 글자는 이 캔버스 모드로 둔다.
- 대사는 한글이다. 안내 글자는 `Assets/Art/Core/Fonts/Galmuri11 Raster.asset`으로 36pt다.

### 한글 글꼴

픽셀 글꼴 둘을 쓴다(docs/third-party.md). 둘 다 Dynamic 에셋이라 쓰인 한글 음절이 실행 중 아틀라스에 채워진다. TMP 설정의 기본 글꼴은 Galmuri11 Raster다.

| 쓰임 | 글꼴 에셋 | 글자 크기 |
| --- | --- | --- |
| 대사, 일반 UI | `Assets/Art/Core/Fonts/Galmuri11 Raster.asset` (12pt로 만듦) | 24 또는 36 (두 배, 세 배) |
| 제목, 창 제목줄, 버튼 | `Assets/Art/Core/Fonts/NeoDunggeunmo Raster.asset` (16pt로 만듦) | 32 또는 48 (두 배, 세 배) |

- 글자 크기는 만든 크기의 정수배로만 쓴다. 정수배가 아니면 글자 화소가 고르지 않게 늘어 흐려 보인다.
- 두 에셋은 RASTER_HINTED, Point 필터로 만들었다. 캔버스가 화면을 키우거나 줄이면(Canvas Scaler) 정수배가 깨지므로, 1920x1080 기준 해상도에서 맞춘다.
- 세 렌더러는 [raster-game-skill](https://github.com/hyun2xyz/raster-game-skill)의 `src/renderers.js`를 옮긴 것이다(docs/third-party.md).

### 다른 씬에서 쓰기

`Raster Renderer Switch` 오브젝트를 그 씬에 복사한다. 효과는 URP 렌더러 에셋(`Assets/Settings/PC_Renderer.asset`, `Mobile_Renderer.asset`)의 Renderer Feature `Raster Cells`(`RasterCellsRendererFeature`)다. 에셋에서는 켜 두되 그릴 렌더러를 None으로 두고, 이 컴포넌트가 켜진 동안만 렌더러를 고른다. 그래서 컴포넌트가 없는 씬은 그대로 그려진다.

- 세 렌더러 모두 후처리 앞(Before Rendering Post Processing)에 걸린다. 블룸 같은 후처리는 바뀐 그림 위에 얹힌다.
- 셈은 칸마다 한 번 한다. 화면을 격자 크기로 한 번 줄여 칸 평균을 내고, 팔레트, 디더 판정, 클레이 글자와 음영을 칸마다 한 번 고른 뒤, 화면 크기로 최근접으로 키운다. 클레이의 음영 보간(칸 넷), 글자 비트로 낸 높이, 경사, 그림자는 작은 텍스처를 읽어 화면 픽셀마다 셈한다. 그림은 픽셀마다 셈하던 옛 방식과 같다.
- 옛 Full Screen Pass Renderer Feature 셋(`Raster Dither`, `Raster Pixel`, `Raster Clay ASCII`)은 견주기용으로 꺼 둔 채 남아 있다. `Use Cells Feature`를 끄면 이것으로 그린다.

### 인스펙터 칸 (RasterRendererSwitch)

| 칸 | 뜻 |
| --- | --- |
| Dither Features, Pixel Features, Clay Ascii Features | 옛 Full Screen Pass 렌더러의 Renderer Feature. 렌더러 에셋마다 하나씩, PC와 Mobile 둘이 들어 있다 |
| Cells Features | `Raster Cells` 기능. 비워 두면 URP가 읽은 것을 모두 쓴다 |
| Use Cells Feature | 켜면(기본) `Raster Cells`로, 끄면 옛 Full Screen Pass로 그린다 |
| Start Mode | 컴포넌트가 켜질 때 켤 렌더러(None, Dither, Pixel, ClayAscii) |
| Number Keys | 끄면 1, 2, 3, 0 키로 바꾸지 않는다 |

UnityEvent(버튼의 On Click 등)에서 부를 메서드: `ShowDither()`, `ShowPixel()`, `ShowClayAscii()`, `ShowNone()`, `ShowNumber(int)`(0은 끔, 1에서 3은 위 번호).

### 렌더러 값

값은 머티리얼(`Assets/Art/Core/Raster/RasterDither.mat`, `RasterPixel.mat`, `RasterClayAscii.mat`)에서 바꾼다. 기본값이 원본 값이다.

- 디더: Grid width 432, Exposure 0, 잉크 `#142020`, `#ede4bb`
- 픽셀: Grid width 144 (팔레트 22색은 셰이더 안 표)
- 클레이 아스키: Glyph scale 1, Relief 1 (글리프 64개와 다섯 색 램프는 셰이더 안 표)
- 셋 모두: Matte `#142020`. "Lay the matte under the picture's alpha"를 켜면 화면의 알파가 1보다 작은 곳에 매트를 깐다(기본은 꺼짐)
