# 샘플

## 비주얼노벨

대사는 [Yarn Spinner](third-party.md#yarn-spinner) 3.3.2로 쓰고, 화면에는 Yarn Spinner의 공식 Dialogue System 프리팹(Line Presenter, Options Presenter)이 그린다. Yarn Spinner는 패키지 그대로 쓰고 그 안을 고치지 않는다. 작업 방식은 [raster-game-skill](third-party.md#raster-game-skill)의 Twine 규칙을 유니티로 옮긴 것이다.

- 대본: `Assets/ScriptableObjects/Stage/VisualNovelSample.yarn`
- 장면: `Assets/Scenes/VisualNovel.unity` (아직 없음, 만든 뒤 이 줄을 고친다)

### VS Code에서 지도로 열기

1. VS Code에서 확장 **Yarn Spinner**(`SecretLab.yarn-spinner`)를 설치한다.
2. `VisualNovelSample.yarn`을 연다. 문법 색과 오류 표시가 바로 붙는다.
3. 명령 팔레트(Ctrl+Shift+P)에서 Yarn Spinner의 지도 명령(Show Graph)을 골라 지도(Graph View)를 연다. 노드가 카드로, `<<jump>>`가 카드 사이의 선으로 보이고, 카드의 자리는 노드의 `position:` 머리말이다.
4. 단추와 명령의 정확한 이름, 카드를 끌거나 두 번 누를 때 일어나는 일은 확장의 판마다 다를 수 있어 아직 확인하지 않았다. 확인되면 이 두 줄을 고친다.

### 장면 번호

- 장면마다 `#001`처럼 바뀌지 않는 번호를 붙인다. `#001`은 노드 `Scene_001`, 태그 `scene-001`이다. Yarn의 노드 제목에는 `#`과 띄어쓰기를 쓸 수 없어 Twine의 `작업실 · #001` 대신 `Scene_001`로 쓰고, 장면 이름은 노드 첫 줄의 주석(`// #001 작업실`)에 적는다.
- 한 장면에 노드가 여럿이면(선택의 갈래, 장면의 끝) `Scene_001_Take`처럼 번호 뒤에 이름을 붙이고 같은 태그 `scene-001`을 단다.
- 번호는 이야기 속 편집 주소다. 장면을 옮겨도 번호를 그대로 두고, 지운 번호는 아래 목록에 비워 둔 채 다시 쓰지 않는다. 새 장면은 지금까지 쓴 가장 큰 번호의 다음 번호를 쓴다.
- 새 장면은 말로 하나씩 청한다. 한 장면의 글, 선택지, 그 선택의 바로 뒤 결과를 다 쓰고 플레이해 본 뒤에 다음 장면을 시작한다. 셋 이상을 한 번에 청해도 처음에는 한 장면을 끝내 보여 준다.

| 번호 | 노드 | 내용 | 상태 |
| --- | --- | --- | --- |
| `#001` | `Scene_001`, `Scene_001_Take`, `Scene_001_Refuse`, `Scene_001_End` | 작업실. 미오가 하루에게 창고 열쇠를 건넨다. 받으면 `$has_key`가 참 | 씀, 플레이 확인 전 |
| `#002` | `Scene_002` | (다음 장면) | 비어 있음 |
| `#003` | `Scene_003` | (그다음 장면) | 비어 있음 |

### 말로 고치고 다시 플레이하기

1. 에이전트에게 `#001에서 미오의 대사를 더 짧게 고쳐줘`처럼 번호를 넣어 말한다. 말에 적힌 번호가 고칠 대상이다.
2. 에이전트는 `.yarn`에서 태그 `scene-001`의 노드를 찾아 아래 표의 자리를 고친다. VS Code가 파일을 열어 두고 있으면 그 사이 사람이 고친 내용을 먼저 읽고 그 위에 고친다.
3. 유니티가 `.yarn`을 다시 가져오면 `VisualNovel.unity`를 플레이해 그 장면까지 가서, 바꾼 선택지를 하나씩 열고 변수가 바뀐 경우 두 결과를 다 본다.
4. 에이전트는 바꾼 번호, 고친 자리, 확인한 선택과 결과를 짧게 알린다.

| 바꾸고 싶은 것 | 고칠 자리 |
| --- | --- |
| 문장, 대사, 선택지 문구 | 그 번호의 노드 본문 |
| 선택의 결과, 조건, 변수 | 그 선택을 처리하는 노드의 `<<set>>`, `<<if>>`와 `Scene_001`의 `<<declare>>` |
| 다음 장면 | 새 번호의 노드와, 그리로 `<<jump>>`하는 앞 장면의 선택지 |
| 배경, 초상 | 노드 본문의 `<<background>>`, `<<portrait>>` 명령 (아래) |
| 지도에서 카드의 자리 | VS Code 지도에서 카드를 끈다 (`position:` 머리말) |

### 캐릭터와 배경을 바꾸는 자리

- 배경: `<<background 이름>>`. 이름은 배경 그림의 이름이다(예: `workshop`, `workshop_night`).
- 초상: `<<portrait 캐릭터 표정>>`(예: `<<portrait Mio smile>>`), 내릴 때는 `<<portrait Mio hide>>`.
- 대사의 말하는 이는 줄 앞의 `하루:`, `미오:`다. Line Presenter가 이름 칸에 보여 준다.
- 두 명령은 `Assets/Scripts/UI/VisualNovelStage.cs`의 `VisualNovelStage` 컴포넌트가 받는다(아직 없음). Dialogue Runner의 `AddCommandHandler`로 등록해 `.yarn`에 게임 오브젝트 이름을 적지 않게 한다. 새 배경이나 표정은 그 컴포넌트가 이름으로 찾는 그림 목록에 더한다.

## 앨리스 예시 씬

위의 `VisualNovelSample.yarn`은 빈 틀이다. 앨리스 예시 씬은 같은 규칙으로 앨리스 기획의 첫 장면 공터를 대사, 선택지, 그림, 렌더러까지 붙여 실제 게임처럼 돌린다. 잼에서 한 장면을 만들 때 이 씬을 보고 따라 만든다.

- 대본: `Assets/ScriptableObjects/Stage/Alice/Alice_Scene01_Clearing.yarn`
- 장면: `Assets/Scenes/Alice/VisualNovelAlice.unity`
- 그림: `Assets/Art/Stage/Alice/` (`Alice_normal.png`, `WhiteRabbit_normal.png`, `Bg_clearing.png`)

### 여는 법

1. Project 창에서 `Assets/Scenes/Alice/VisualNovelAlice.unity`를 두 번 눌러 열고 플레이한다. Dialogue Runner의 자동 시작은 꺼져 있고, `AliceSampleBootstrap`이 노드 `Alice_001_A`부터 시작한다.
2. 클릭이나 스페이스로 줄을 넘긴다. 선택지는 단추가 아니라 과녁이다. 마우스로 조준선을 움직이고, 오른쪽 단추를 누르는 동안 숨을 참아 느려지고 손 떨림이 멈추며, 왼쪽 단추로 쏜다. A에서는 떨어지는 물건 하나를 받고, C에서는 대화창 안에서 움직이는 선택지 하나를 맞힌다.
3. 1, 2, 3 키로 그림체(렌더러)를 바꾸고, 0이나 같은 번호로 끈다. Main Camera의 `RasterRendererSwitch`가 받는다. 대화창과 과녁은 Screen Space - Overlay 캔버스라 그림체를 타지 않는다.

### 바꾸는 자리

- 과녁의 빠르기, 흔들림, 숨, 제한 시간: `Assets/ScriptableObjects/Stage/Alice/AliceClearingAim.asset`. 씬의 `AimChoicePresenter` Settings 칸이 이 에셋을 가리킨다. 칸은 아래 [값 에셋 자리](#값-에셋-자리)에 있다.
- 대화창 색: 씬의 Line Presenter 바탕 Image의 Color 칸. 지금은 기획 덱의 짙은 자주 `#2A0A26`이 바탕이고 분홍 `#E5168F`가 강조다(아래 출처).
- 대사와 선택지: 대본 `Alice_Scene01_Clearing.yarn`. 그림: `Assets/Art/Stage/Alice/`와 `VisualNovelStage`의 그림 목록.

### 꼴: 브랜치와 병목

```
[A 떨어진 것들] ─잼 병, 'DRINK ME' 병─→ A로 돌아옴(주운 것은 빠짐)
      └─째깍거리는 것─→ [B 시계] 시계 창이 뜸 → [C 흰 토끼] ─위는 어떤 곳이에요?─→ C로 돌아옴(빠짐)
                                         돌려준다 ↓        ↓ 주머니에 숨긴다
                                   [C1] $tried_return=true  [C2] false
                                              └──→ [D 6시 종] 끝 한 줄만 $tried_return으로 갈림
```

- 노드 `Alice_001_A`, `_B`, `_C`, `_C1`, `_C2`, `_D`, 태그 `alice-001`. 변수는 `$tried_return` 하나다.
- 되돌아오는 선택지는 `<<once>>`로 한 번 고르면 빠진다. Yarn이 그 선택지마다 bool 변수를 스스로 둔다.
- C에서 제한 시간(시계 창 바늘 한 바퀴) 안에 못 맞히면 `AliceSampleBootstrap`이 대화를 멈추고 변수를 지운 뒤 `Alice_001_A` 처음으로 돌린다.
- `#draft`가 붙은 줄은 자리 표시 문장이다. 대사의 작가는 현호님이고, 바꿀 줄을 이 태그로 찾는다.

### 과녁식 선택 모듈을 다른 장면에 붙이는 법

1. Dialogue Runner의 Dialogue Presenters 목록에서 Options Presenter를 빼고 `AimChoicePresenter`(`Assets/Scripts/UI/AimChoice/AimChoicePresenter.cs`)를 넣는다. Yarn Spinner의 `DialoguePresenterBase.RunOptionsAsync`를 덮어쓴 것이라 패키지 안은 고치지 않는다.
2. 같은 캔버스에 과녁 뿌리(Root), 떨어지는 사각형(Fall Area), 대화창 안 사각형(Choice Area), 조준선(Crosshair)을 두고 칸에 넣는다. 과녁 프리팹은 `AimTarget`과 TMP 글자 하나다.
3. 장면의 값 에셋을 만들어 Settings 칸에 넣는다(아래).
4. 선택지 태그로 과녁 꼴을 고른다. `#fall`이 하나라도 있으면 떨어지는 과녁, 없으면 움직이는 선택지 과녁이다. `#watch`는 판마다 더 빨리 떨어지는 것, `#vanish`는 맞혀도 대답 없이 사라지는 것이다.
5. 장면의 시작 스크립트에서 `<<aim_shake 배율>>`을 `SetSwayMultiplier`에, `<<show_window 이름>>`을 `WindowCommands.Show`에 `AddCommandHandler`로 잇는다(`Assets/Scripts/Bootstrap/AliceSampleBootstrap.cs`가 본보기). 제한 시간이 끝났을 때 할 일은 `TimeLimitEnded` event를 받아 그 장면이 정한다.
6. 시계 창 같은 UI는 `WindowCommands`와 모듈의 event(`TimeLimitStarted`, `Ticked` 등)를 받는다. 규칙 셈은 `Assets/Scripts/Core/AimChoice/AimRules.cs`다.

### 값 에셋 자리

- 만들기: Project 창에서 Create > Before Jam > Aim Choice Settings. 앨리스 공터의 것은 `Assets/ScriptableObjects/Stage/Alice/AliceClearingAim.asset`에 있다.
- 칸: 조준 속도, 흔들림 폭(기본, 최대)과 빠르기, 째깍 박자와 출렁임, 숨 길이, 숨 회복, 과호흡 초와 배율, 숨 참을 때 시간 배율, 떨어지는 속도와 판마다 빨라지는 양, 선택지 제한 시간과 오가는 폭과 빠르기. 칸마다 인스펙터에 풀이가 뜬다.
- 숨을 참아 느려지는 것은 모듈 안 배율이다. `Time.timeScale`은 건드리지 않는다.
- 1, 2, 3 키로 그림체(렌더러)를 바꾸고 0이나 같은 번호로 끈다. 대화창과 글자는 Screen Space - Overlay 캔버스라 그림체를 타지 않는다.
- 대본은 VS Code에서 위의 [지도로 열기](#vs-code에서-지도로-열기)처럼 연다.

### 장면을 더하는 법

- 앨리스 장면의 번호는 이 대본 안의 번호다. `#001`의 노드는 `Alice_001_A`, `_B`, `_C`, `_C1`, `_C2`, `_D`이고, 태그는 `alice-001`이다. `VisualNovelSample.yarn`의 `Scene_001`, `scene-001`과 한 Yarn 프로젝트에 같이 있어도 노드 이름과 태그가 겹치지 않도록 `Scene_` 대신 `Alice_`를, `scene-` 대신 `alice-`를 붙인다. 나머지 규칙은 위의 [장면 번호](#장면-번호)와 같다.
- 새 장면은 `Alice_Scene02_TeaParty.yarn`처럼 파일 하나에 한 장면을 쓰고, 앞 장면의 끝 노드에서 `<<jump Alice_002>>`로 잇는다.
- 줄마다 이야기 원본의 몇째 줄에서 왔는지 `// 보고서 N줄` 주석을 단다. 원본에 없는 대사는 짓지 않고, 작가가 정할 일로 남긴다.
- 배경과 초상은 `<<background 이름>>`, `<<portrait 인물 표정>>`이다. 새 그림은 `Assets/Art/Stage/Alice/`에 `인물_표정.png`, `Bg_곳.png` 이름으로 넣고 `VisualNovelStage`의 그림 목록에 더한다.
- 장면이 정한 상태는 끝 노드의 주석에 적는다. 공터는 `$tried_return`을 정한다. 참이면 앨리스가 시계를 돌려주려 했고, 거짓이면 숨겼다.

| 번호 | 노드 | 내용 | 상태 |
| --- | --- | --- | --- |
| `#001` | `Alice_001_A`, `_B`, `_C`, `_C1`, `_C2`, `_D` | 공터. 떨어진 것 가운데 째깍거리는 회중시계를 받고, 흰 토끼에게 돌려주거나 숨긴다. 돌려주려 했으면 `$tried_return`이 참 | 씀, 플레이 확인 전 |
| `#002` | `Alice_002` | 늘 6시 다과회 (보고서 흐름 2) | 비어 있음 |

### 등장과 퇴장 연출을 얹을 자리

DOTween과 Animation Sequencer는 아직 develop에 없어, 지금은 Yarn 기본 꼴(글자 타자기, 프리팹의 기본 페이드, 초상 켜고 끄기)로 둔다. 패키지가 들어오면 다음 세 자리에 시퀀스를 건다.

- `VisualNovelStage`의 `portrait` 처리: 인물이 들어오고 나가는 움직임
- `VisualNovelStage`의 `background` 처리: 장면이 바뀔 때의 암전
- Line Presenter 패널이 뜨고 지는 자리

### 출처

- 이야기와 대사: 앨리스 기획 보고서 `DJ/.wiki/앨리스/output/reports/1213_앨리스 트와인 스토리 쓰는 법.md`의 배경(77줄), 인물 앨리스(83줄)와 흰 토끼(87줄), 흐름 1(107줄), 선택의 뜻(141줄), 만들 때(175줄). 대본의 줄은 그 문장을 그대로 옮겼다. 작가는 현호님이다.
- 그림: 앨리스 기획 덱 `DJ/.wiki/앨리스/output/artifacts/1213_앨리스 기획 덱/그림/`의 `1216_앨리스_정본.png`, `1215_흰토끼_답_그림1.png`, `1222_공터_답_그림1.png`. 이 기획을 위해 ChatGPT로 만든 그림이고, 받은 그대로 이름만 바꿨다.
- 대화창과 얼굴 칸의 꼴과 색: 같은 덱의 게임 화면 예시(`project/slides/mood.html`, `project/deck.css` 96-125줄). 짙은 자주 `#2A0A26`, `#7A1F6E`가 바탕, 분홍 `#E5168F`가 강조다.

## 픽셀 효과

장르와 따로 둔 FX 쇼케이스다. 잼 주제가 나오면 장르에 맞는 효과를 여기서 골라 붙인다. 출처와 라이선스는 [third-party.md](third-party.md)에 있다.

### 여는 법

- 씬: `Assets/Scenes/DoNotBuild/Samples/PixelFxShowcase.unity` (2단계에서 만든다).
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

`Assets/Scenes/DoNotBuild/Samples/RasterRenderers.unity`를 열고 플레이한다. 색 스프라이트 몇 개와 대사 한 줄이 있다.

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
