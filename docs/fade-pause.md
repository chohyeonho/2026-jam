# 씬 전환 페이드와 일시 정지

씬 파일에는 아무것도 없다. 게임이 시작되면 코드(`[RuntimeInitializeOnLoadMethod]`)가 `[ScreenFade]`와 `[PauseMenu]` 두 오브젝트를 DontDestroyOnLoad로 만들고, 캔버스와 글과 단추도 코드로 만든다. 코드는 `Assets/Scripts/Core/`의 `ScreenFade.cs`, `PauseMenu.cs`, `FadePauseSettings.cs`다.

## 무엇이 언제 뜨나

- 페이드: 화면 전체를 덮는 검은 판이 맨 위 캔버스(sortingOrder 32000)에 있다. 평소에는 꺼져 있고, 페이드 중에는 아래 UI를 누르지 못한다. 시간 배율과 상관없이(unscaled) 돈다.
  - VN에서 `<<puzzle N>>`: 어둡게 → VN을 끄고 퍼즐 씬을 더해 연다 → 밝게. 퍼즐이 끝나면 어둡게 → 퍼즐 씬을 닫고 VN을 켠다 → 밝게. (`Assets/Scripts/Flow/PuzzleCommand.cs`)
  - `ScreenFade.LoadScene`을 부를 때: 어둡게 → 씬 로드 → 밝게.
- 일시 정지 메뉴: Esc를 누르면 `Time.timeScale`이 0이 되고 메뉴가 뜬다. 다시 Esc나 '계속'을 누르면 1로 돌아가고 메뉴가 닫힌다. '처음으로'는 빌드 목록 0번 씬(VNMain)을 페이드로 연다. 씬을 넘기는 페이드 중에는 Esc가 듣지 않는다.
  - 메뉴 캔버스는 sortingOrder 31000(페이드 바로 아래), 1920x1080 CanvasScaler, match 0.5다.
  - 단추는 씬의 EventSystem으로 누른다. 씬에 없으면 메뉴가 InputSystemUIInputModule을 단 EventSystem을 하나 만든다(그 씬과 함께 사라진다). 키보드와 패드로도 고를 수 있다.

## 다른 씬 넘김에 페이드를 쓰는 법

```csharp
using BeforeJam.Core;

ScreenFade.LoadScene("VNMain");          // 어둡게, 로드, 밝게. 기다리지 않는다
await ScreenFade.LoadSceneAsync("VNMain"); // 밝게까지 끝나면 이어진다

// 씬을 넘기지 않고 화면만 가릴 때(Additive로 열고 닫을 때 등)
await ScreenFade.Instance.FadeOut();
// ... 씬을 열고 닫는다 ...
await ScreenFade.Instance.FadeIn();
// 콜백으로도 된다: ScreenFade.Instance.FadeOut(() => { ... });
```

씬 이름은 빌드 목록에 있어야 한다. `SceneManager.LoadScene`을 바로 부르던 자리를 `ScreenFade.LoadScene`으로 바꾸면 된다.

## 일시 정지 키

- Esc(`<Keyboard>/escape`). 코드의 InputAction이라 입력 액션 에셋에는 Pause 액션이 없다. 키를 바꾸려면 `PauseMenu.cs`의 `PauseBinding`을 고친다.
- 코드에서 멈추고 잇기: `PauseMenu.SetPaused(true)`, `PauseMenu.SetPaused(false)`. 지금 멈췄는지는 `PauseMenu.IsPaused`.

## 멈춤 동안 Yarn 대사 UI

Yarn Spinner 3.3.2의 Line Presenter는 시간 배율을 따른다(unscaled가 아니다). 그래서 멈추면 대사도 멈춘다.

- 대사창 페이드(`Effects.FadeAlphaAsync`)는 `Time.deltaTime`으로 돈다.
- 글자 한 자씩(`LetterTypewriter`)은 `Time.timeAsDouble`로 잰다.
- 자동 넘김 대기(`YarnTask.Delay`)는 이 프로젝트에 UniTask가 있어 `UniTask.Delay`가 되고, 기본값이 시간 배율을 따른다.

멈춘 동안 대사 넘김 입력도 막는다. 메뉴의 바탕이 화면 전체 클릭을 막고, 키보드 넘김은 `PauseMenu`가 멈출 때 막는다. Yarn 3.3.2에서 키를 읽는 것은 Line Advancer 옆의 입력 컴포넌트(`LineAdvancerInput.KeyCodes`, `LegacyInputAxes`, `InputActions`)다. 멈출 때 씬의 Line Advancer와 이 입력 컴포넌트 가운데 켜져 있던 것만 끄고, `InputActions`는 콜백으로 넘기므로 켜져 있던 넘김 액션도 끈다. 풀 때는 끈 것만 다시 켠다(원래 꺼져 있던 것은 그대로, 멈춘 동안 씬이 바뀌어 사라진 것은 건너뛴다). Esc는 KeyCodes의 기본 nextLine 키와 같다. 멈출 때는 Esc 액션이 Update보다 먼저 와서 그 프레임 넘김이 돌지 않고, 풀 때는 그 프레임의 LateUpdate에서 다시 켜서 Esc나 Space가 잇는 그 프레임에 대사를 넘기지 않는다.

## 값을 바꾸는 자리

`Project` 창에서 Create > BeforeJam > Fade Pause Settings로 에셋을 만들고 이름을 `FadePauseSettings`로 해 `Resources` 폴더(예: `Assets/Resources/FadePauseSettings.asset`)에 둔다. 에셋이 없으면 아래 기본값을 쓴다.

| 칸 | 기본값 | 뜻 |
| --- | --- | --- |
| Fade Duration | 0.4 | 어둡게, 밝게 하는 시간(초) |
| Fade Color | 검정 | 덮는 색 |
| Fade Sorting Order | 32000 | 페이드 캔버스 순서 |
| Title Font | 비어 있음 | 제목과 단추 글꼴. `Assets/Art/Core/Fonts/`의 NeoDunggeunmo Raster를 넣는다. 비면 TMP 기본 글꼴 |
| Body Font | 비어 있음 | 그 밖의 글 글꼴. Galmuri11 Raster를 넣는다. 비면 TMP 기본 글꼴 |
| Pause Sorting Order | 31000 | 메뉴 캔버스 순서 |
| Dim Color | 검정, 알파 0.6 | 메뉴 뒤를 가리는 색 |
| Button Color | 짙은 남색 | 단추 바탕 |
