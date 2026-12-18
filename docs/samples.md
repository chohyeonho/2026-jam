# 샘플

## 횡스크롤

원본 Game-Side-Mobile(https://github.com/taha-heidaryfard/Game-Side-Mobile, 커밋 5ae801ef7176cc48e72f9df7b8d648fe05afdca4, MIT, docs/third-party.md)의 플레이어 이동을 베껴 적은 2D 횡스크롤 샘플이다. 달리기, 점프, 코요테 타임, 점프 버퍼, 2단 점프, 벽 미끄럼, 벽 점프가 있다. 손맛은 원본 씬 `Assets/Scenes/Starter Levels/Levels/Lv3.unity`의 값이다.

### 여는 법

- 씬: `Assets/Scenes/Samples/SideScroll.unity`를 열고 플레이한다.
- 조작: 왼쪽, 오른쪽 화살표나 A, D로 달리고 Space로 뛴다. 공중에서 Space를 한 번 더 누르면 2단 점프, 벽에 붙은 채 공중에서 Space를 누르면 벽 점프다.
- 땅: 바닥, 양 끝 벽, 발판 둘, 벽 점프용 벽 둘(x 8, x 12, 높이 7)이 있다.
- 끝 표지: 오른쪽 끝 벽 앞(x 19.5)의 `End (Idle)`. 원본 `Assets/Scripts/EndCheckpointScript.cs`를 그대로 베낀 것이라 닿으면 원본처럼 `Lv2` 씬을 부른다. 이 저장소에는 Lv2가 없어 닿아도 씬이 바뀌지 않고 콘솔에 씬을 못 연다는 오류가 난다.
- 카메라: orthographic size 6, CinemachinePositionComposer Damping 0.58, TargetOffset y -0.5(아래 표). 픽셀 퍼펙트 카메라는 두지 않는다.

### 값을 고치는 자리

값은 코드가 아니라 `Assets/ScriptableObjects/Player`의 값 에셋 칸에서 고친다. 플레이 중에 고친 값도 에셋에 남는다.

- PlayerMoveSettings: speed(달리기 속도), jumpForce(점프 힘), maxJumpCount(점프 수, 2면 2단 점프), groundCheckDistance, wallCheckDistance(땅과 벽을 찾는 광선 길이), groundLayer(땅과 벽 레이어), coyoteTime, jumpBufferTime, wallLinearDamping(벽 미끄럼), wallJumpSideSpeed(벽 점프 옆 속도), wallJumpLockTime(벽 점프 뒤 입력을 막는 시간)
- PlayerHealthSettings: health, hitKnockbackSpeed, hitStunTime, blinkInterval, blinkCount

씬의 SideScrollBootstrap이 플레이어에 이 에셋들을 넘기고, CinemachineCamera의 Follow에 플레이어를 잇는다.

### 카메라

원본 SmoothCameraFollow 대신 CinemachineCamera와 CinemachinePositionComposer로 따라간다. 따라가는 값은 카메라 오브젝트의 CinemachinePositionComposer 칸에서 고친다.

| 원본 SmoothCameraFollow 칸(Main Camera.prefab 값) | 가장 가까운 Cinemachine 칸 | 넣을 값 |
|---|---|---|
| smoothSpeed 0.125 (매 LateUpdate마다 남은 거리의 12.5%를 좇음) | PositionComposer Damping x, y | 0.58 안팎 (아래 셈) |
| offset (0, -0.5, -10) | PositionComposer TargetOffset (0, -0.5, 0)과 CameraDistance 10 | 그대로 |
| useLookAhead 0, lookAheadDistance 2, lookAheadSpeed 2 | PositionComposer Lookahead | 끔 |
| useBounds 0, minX..maxY ±50 | CinemachineConfiner2D | 두지 않음 |

감쇠 셈: 원본은 프레임마다 남은 거리의 0.875를 남기니, 남은 거리가 1%가 되는 데 ln(0.01)/ln(0.875) ≈ 34.5프레임, 60fps에서 약 0.58초 걸린다. Cinemachine의 Damping은 남은 거리가 거의 없어질 때까지의 초로 읽히므로 0.58을 가장 가까운 값으로 둔다. 원본은 프레임 수에 묶여 30fps에서는 두 배로 느리고, Cinemachine은 프레임과 상관없이 같다. 이 대응은 2단계에서 원본 Lv3와 나란히 놓고 눈으로 맞춘다.

## 픽셀 효과

장르와 따로 둔 FX 쇼케이스다. 잼 주제가 나오면 장르에 맞는 효과를 여기서 골라 붙인다. 출처와 라이선스는 [third-party.md](third-party.md)에 있다.

### 여는 법

- 씬: `Assets/Scenes/Samples/PixelFxShowcase.unity` (2단계에서 만든다).
- Play를 누르고 Tab으로 장르(횡스크롤, 탑다운, 비주얼노벨)를 바꾸고, 1~4로 그 장르의 효과를 재생한다. Space는 마지막 효과를 다시, H는 히트스톱을 켜고 끈다.
- 코드: `Assets/Scripts/Core/Effects/` 의 PixelFxPlayer(재생), PixelFxAsset(효과 하나의 프레임과 맞는 순간), PixelFxSettings(기본값 에셋, `Assets/ScriptableObjects/Effects/PixelFxSettings.asset`).

### 효과를 더 가져오는 법

1. 원본을 받는다: nst clone https://github.com/BaronCyrus/PixelEffects 로 Home의 tmp/clones/PixelEffects 에 둔다.
2. 원본 `Packages/com.baroncyrus.pixelfx/Effects/<category>/<name>.png` 와 그 `.meta` 를 함께 `Assets/Art/Core/Effects/<장르>/` 로 옮긴다. `.meta` 를 그대로 옮겨야 PPU 16, Point 필터, 프레임 슬라이스, GUID가 지켜진다.
3. 원본 `<name>.asset` 은 원본 스크립트를 가리키므로 옮기지 않는다. 우리 PixelFxAsset을 새로 만들고(Create > Jam > Effects > Pixel Fx Asset) 원본 .asset의 frames 순서, frameRate, loop, size, origin, hits 값을 옮겨 적는다. material은 `Assets/Art/Core/Effects/Shaders/PixelFxSprite.mat` 이다.
4. 효과 목록 전체(원본 PixelFxLibrary)를 실행 중에 잡지 않는다. 모든 텍스처가 빌드에 실린다. 쓰는 효과의 에셋만 잡는다.
5. third-party.md 효과 목록에 한 줄 더한다.

### 장르 씬에 붙이는 법

1. `Assets/Prefabs/Effects/<장르>/` 의 효과 프리팹을 캐릭터의 앵커(Hit, Feet, Overhead) 아래 넣거나, 코드에서 그 자리에 둔다.
2. 프리팹의 PixelFxPlayer는 Play On Enable이 꺼져 있다. 맞는 때에 `Play()` 를 부른다. 다른 효과는 `Play(asset)`.
3. Sorting Layer: 바닥 효과는 FX_Back, 나머지는 FX_Front. 순서는 Background, FX_Back, Characters, FX_Front, Foreground.
4. Pixel Perfect Camera는 두지 않는다(현호님 결정). 스프라이트는 PPU 16, Point 필터로 둔다.

### OnHit에 잇는 자리

- 맞는 순간은 둘로 나온다: 인스펙터의 UnityEvent `OnHit`(PixelFxHit을 넘긴다)와 C# event `Hit`(플레이어와 PixelFxHit). 같은 때에 함께 난다.
- Impulse: 프리팹의 OnHit에 같은 오브젝트의 CinemachineImpulseSource.GenerateImpulse가 이어져 있다. 카메라 쪽 CinemachineImpulseListener가 받는다. 세기를 맞는 순간마다 바꾸려면 C# `Hit` 에서 `hit.amplitude` 로 GenerateImpulse(Vector3)를 부른다.
- Animation Sequencer: 아직 develop에 없다. 들어오면 OnHit에 시퀀서의 Play를 잇는다(맞은 캐릭터의 깜박임, 밀려남은 hit.push로).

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
