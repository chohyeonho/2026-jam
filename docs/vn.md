# 비주얼 노벨(VN)

VN 쪽의 시작점과 퍼즐로 넘어가는 이음새를 적는다. 비주얼 노벨은 최진서님이 맡는다.

## 여는 씬

- `Assets/Scenes/VN/VNMain.unity`를 열고 Play를 누른다. `Start` 노드부터 대화가 저절로 시작한다.
- 퍼즐 자리 씬은 `Assets/Scenes/VN/PuzzleStub.unity`다. 성공과 실패 단추로 퍼즐을 끝낸다.
- 빌드 목록(File > Build Profiles의 Scene List, `ProjectSettings/EditorBuildSettings.asset`)에는 `VNMain`(0번), `PuzzleStub`, `HairyBallSandbox`, `HairyCatSandbox`, `VisualNovelAlice`가 있다. 이름으로 여는 씬은 이 목록에 없으면 열리지 않는다.
- 퍼즐 번호마다 여는 씬 이름은 `Assets/ScriptableObjects/Flow/PuzzleFlowSettings.asset`에 있고, VNMain의 Puzzle Command가 이 에셋을 쓴다.
- 선택지 단추는 Yarn의 Option Item 프리팹을 Neo둥근모로 바꾼 변형 `Assets/Prefabs/VN/Option Item NeoDunggeunmo.prefab`에서 만들어진다.
- 씬에는 Yarn Spinner의 Dialogue Runner, 대사 창(Line Presenter), 선택지(Options Presenter), `BeforeJam.Flow.PuzzleCommand`, `BeforeJam.VN.VisualNovelStage`가 놓인다.
- 입력은 새 Input System으로 읽는다(EventSystem에는 Input System UI Input Module). UI 글은 TextMeshPro다. 대사와 일반 글은 Galmuri11, 이름표와 단추는 Neo둥근모를 쓴다.

## 대본 쓰는 자리

- `Assets/Dialogue`에 `.yarn`을 둔다. `Assets/Dialogue/VNMain.yarnproject`가 이 폴더 아래의 `.yarn`을 모두 모은다.
- 시작 노드는 `Start`(`Assets/Dialogue/VNMain.yarn`)다.
- 화면 명령: `<<background 이름>>`, `<<portrait 인물 표정>>`(표정이 `hide`면 내린다). 이름과 그림의 짝은 VisualNovelStage의 목록에 둔다. 배경은 비율을 지킨 채 화면을 꽉 채우고, 넘치는 쪽은 가운데를 기준으로 잘린다. 16:9 그림이면 잘리는 곳이 없다. 지금 대본은 첫 장면(Start)에서 `<<background opening>>`을 띄운다. 1층 퍼즐이 성공으로 끝난 바로 뒤(Floor1_After 첫머리)에는 `<<background cat_portal_enter>>`로 정지 일러스트(임시 스케치 `Assets/Art/Stage/VN/Bg_CatPortalEnterSketch.png`)를 띄우고 대사 한 줄 뒤 `<<background floor1>>`로 돌아간다.
- 장소 이동: `<<move 장소>>`. 문 소리와 발소리와 함께 화면이 어두워지고, 배경을 그 장소로 바꾸고 떠 있던 인물을 모두 내린 뒤 밝아진다. 밝아질 때까지 다음 줄로 가지 않는다. 장소 이름은 배경 목록의 이름이다. 새 장소에서 인물이 나오면 다음 줄에 `<<portrait …>>`를 쓴다.
- 문 소리, 문 소리 뒤 첫 발까지의 시간, 발소리와 그 수, 간격은 `Assets/ScriptableObjects/Flow/VnMoveSettings.asset`(Create > BeforeJam > VN Move Settings)에서 바꾼다. 이 시간과 간격은 시간 배율을 따라 일시 정지 중에는 멈춘다.
- 효과음: `<<sfx 이름>>`. 그 이름의 소리를 한 번 내고 기다리지 않고 다음 줄로 간다. 소리가 끝날 때까지 기다리려면 다음 줄에 `<<hold 초>>`를 쓴다. Yarn의 `<<wait 초>>`는 쓰지 않는다. 이 프로젝트의 Yarn은 UniTask로 기다리는데, `<<wait>>` 중에 넘김 입력(클릭 등)이 오면 취소 예외가 나 대화가 멈춘다(2026-12-19 엔딩에서 대화가 멈춘 판의 에디터 로그에 `<<wait>>`의 OperationCanceledException이 남았다. Yarn Spinner 3.3.2의 `<<wait>>`는 넘김 입력이 취소하는 토큰으로 `UniTask.Delay`를 부르고, 취소되면 예외를 던진다). `<<hold>>`는 넘김 입력으로 줄지 않고 정한 초를 다 기다린다. 이름과 소리의 짝은 `Assets/ScriptableObjects/Flow/VnSoundSettings.asset`(Create > BeforeJam > VN Sound Settings)에 둔다. 지금은 엔딩의 전화 연결음 `ringback`과 전화 너머 펑 소리 `explosion`, 1층 퍼즐 뒤 고양이 포털 그림의 포털 소리 `portal`, 목숨이 다 떨어져 게임 오버 화면을 띄우기 직전의 피아노 소리 `gameover`, 고양이 울음 `cat`(1층에서 고양이가 처음 말하는 줄 앞과, 엔딩 갈림에서 리본을 풀어 달라고 하는 줄 앞), 선택지를 고른 바로 뒤에 나는 카드 놓는 소리 `choice`가 있다. 선택지 소리는 대본에서 선택지마다 `<<sfx choice>>`를 첫 줄에 넣어 낸다.- 가운데 인물은 아무도 없다가 나오거나 다른 인물로 바뀌면 스며 나오며 조금 올라오고, `hide`로 내리면 흐려지며 사라진다. 같은 인물의 표정만 바뀌면 바로 바뀐다. `<<move>>`로 내릴 때는 화면이 덮여 있어 바로 지운다. 시간과 올라오는 거리는 `Assets/ScriptableObjects/Flow/VnPortraitSettings.asset`(Create > BeforeJam > VN Portrait Settings)에서 바꾼다. 비워 두면 움직이지 않고 바로 바뀐다.
- 배경음 멈추기: `<<stopbgm>>`. 배경음을 짧게 줄여 멈추고 바로 다음 줄로 간다. 지금 대본은 엔딩(Ending) 첫머리, 전화 연결음 앞에 쓴다. 연결음이 배경음에 묻힌다는 사용자 판단(2026-12-19)에 따라 넣었다. 다시 트는 명령은 없고, 엔딩이 끝나 VN 씬을 다시 열면 기본 배경음이 다시 나온다.
- 배경음: VN 씬이 열리면(메인화면과 첫 장면 Start, 백화점에 들어가기 전) `SoundConfig`의 `vnOpeningBgm`을 튼다(비면 `vnDefaultBgm`). 대본의 `<<bgm default>>`가 기본 배경음 `vnDefaultBgm`(지금의 피아노)으로 짧게 넘긴다. 지금 대본은 Start 끝, `<<jump Floor1>>` 앞에 쓴다. 메인화면의 이어하기는 백화점 안의 층에서 시작하므로 누를 때 기본 배경음으로 넘긴다. 백화점에 들어가기 전에는 산뜻한 곡, 들어간 뒤에는 지금 곡이라는 협업자 요청(2026-12-19, 사용자가 전함)이고, 켜면 나오는 메인화면부터 그 곡을 트는 것은 사용자가 정했다(같은 날).
- 엔딩: `<<ending 이름>>`. 화면이 어두워진 뒤 엔딩 그림을 화면 가득(비율 유지) 띄우고, 넘김 입력(Space, Enter, 왼쪽 클릭, 패드 아래 단추)이 오면 빌드 목록 0번 씬으로 돌아간다. 그림은 VisualNovelStage의 엔딩 목록에 이름으로 둔다. 목록에 없으면 임시 글(처음 「끝」)만 띄운다. 임시 글, 바탕색, 입력을 받기 시작할 때까지의 시간은 `Assets/ScriptableObjects/Flow/VnEndingSettings.asset`(Create > BeforeJam > VN Ending Settings)에서 바꾼다. 같은 에셋의 Fills 목록에 이름을 넣은 엔딩 그림은 화면을 띠 없이 꽉 채우고(비율 유지, 넘치는 쪽은 잘림), Keep Y로 잘릴 때 남길 높이를 정한다(1은 그림 맨 위가 화면 맨 위에 붙는다). 지금은 `main`이 Keep Y 1로 들어 있어 위쪽이 보이고 아래가 잘린다. 목록에 없는 그림(게임 오버 등)은 화면 안에 다 들어오게 띄운다. 지금 대본은 Ending 노드 끝에서 `<<ending main>>`을 부르고, `main`에는 `End_Main.png`가 들어 있다.
- 게임 오버: `<<gameover>>`. 엔딩과 같은 화면에 엔딩 목록의 `gameover` 그림(없으면 임시 글 「게임 오버」, 지금은 `End_GameOver.png`)을 띄우고, 넘김 입력이 오면 인물을 내리고 화면을 걷은 뒤 대본의 다음 줄로 간다. 화면이 떠 있는 동안 배경음은 줄여 멈추고, 화면을 걷을 때 같은 곡을 처음부터 다시 튼다. 지금 대본은 목숨(`$lives`, 처음 3)이 0이 되면 LoseLife에서 부르고, 전투 노드가 `Retry`로 보낸다. `Retry`는 목숨을 3으로 채우고 마지막에 도착한 층(`$checkpoint`, 층 노드 첫 줄에서 적는다)의 도착 장면부터 다시 한다. 게임을 끄면 남지 않는다.

## 퍼즐 부르기

- 대본에서 `<<puzzle 번호>>`를 쓴다. 번호는 1, 2, 3이다.
- 퍼즐 씬이 VN 씬 위에 더해 열리고(Additive), 그동안 VN의 캔버스와 카메라는 꺼진다.
- 퍼즐 씬에 켜진 AudioListener가 있으면 그것 하나만 남기고 VN 쪽(카메라와 DontDestroyOnLoad)의 켜진 리스너를 끈다. 퍼즐이 끝나면 끈 것만 다시 켠다. 퍼즐 씬에 리스너가 없으면 VN 쪽 것이 그대로 들린다.
- 퍼즐이 끝나면 그 씬만 닫히고, 대화는 `<<puzzle>>` 다음 줄에서 잇는다.
- 배경음: 퍼즐 씬을 열기 전 화면이 어두운 동안 `PuzzleFlowSettings.attemptBgms`에서 이번 도전 횟수의 곡으로 넘긴다. 도전 횟수(`PuzzleFlow.Attempts`)는 퍼즐을 열 때마다 하나 늘고, 게임 오버 뒤 이어하기나 '처음부터'를 거쳐도 이어지며, 게임을 다시 켜야 0이 된다. 목록을 다 쓰면 처음 곡부터 다시 돌고, 목록이 비면 VN 배경음이 이어진다. 지금은 첫 도전 `bgmPuzzleTry1.ogg`(Kitty Yarn Play), 두 번째 `bgmPuzzleTry2.ogg`(Trotting Along), 세 번째 `bgmPuzzleTry3.ogg`(Rabbit Bop)이고, 네 번째는 다시 첫 곡이다. 다시 할수록 빨라지게 사용자가 2026-12-19에 골랐다. 그날 2층과 3층은 없어졌고(PR 150, `7bef1e4`), 미니게임을 다시 하는 길(실패, 엔딩2)이 있는 흐름으로 정해졌다(사용자가 전한 흐름 그림). 씬을 닫은 뒤에는 퍼즐 곡이 돌든 퍼즐이 배경음을 멈췄든(털난 공의 정리 끝) `SoundConfig`의 기본 배경음(`vnDefaultBgm`)으로 돌아간다.
- 결과는 bool 변수 `$puzzle_cleared`에 들어간다. 노드 앞에서 `<<declare $puzzle_cleared = false>>`로 둔다.

```
<<puzzle 1>>
<<if $puzzle_cleared>>
    주인공: 됐다.
<<else>>
    주인공: 다시 해야겠다.
<<endif>>
```

## 퍼즐 쪽이 할 일

- 퍼즐 쪽(털난 공, `Assets/Scenes/HairyBallSandbox.unity`)이 끝날 때 `BeforeJam.Flow.PuzzleFlow.Finish(true)`(성공) 또는 `PuzzleFlow.Finish(false)`(실패)를 한 줄 부르면 VN으로 돌아온다.
- 지금 퍼즐 번호는 `PuzzleFlow.Number`에서 읽는다(Awake나 Start에서).
- 흐름 확인용 개발 키: 퍼즐이 열려 있을 때 F9는 성공, F10은 실패로 끝낸다(`Assets/Scripts/VN/PuzzleDevKeys.cs`). 퍼즐이 열려 있는 동안 오른쪽 위에 이 안내가 뜬다. 편집기와 개발 빌드에서만 켜지고, 씬에 놓지 않아도 스스로 뜬다. F1(털난 공의 확인용 점)과 F2(소리 설정)는 이미 쓰인다.
- 퍼즐 번호마다 여는 씬 이름은 `PuzzleFlowSettings` 에셋(Create > BeforeJam > Puzzle Flow Settings)에서 바꾼다. 1번은 `HairyBallSandbox`(털난 공), 2번은 `HairyCatSandbox`(고양이 빗질, `Assets/Scenes/HairyCatSandbox.unity`), 3번은 `PuzzleStub`이다.
- 퍼즐 씬은 EditorBuildSettings에 넣어야 열린다. 퍼즐 씬에는 제 카메라를 두고, EventSystem은 VNMain의 것을 쓴다.

## 자기 폴더

- `Assets/Scenes/VN`, `Assets/Scripts/VN`, `Assets/Dialogue`, `Assets/Prefabs/VN`, `Assets/ScriptableObjects/Flow`, `Assets/Art/Stage/VN`, `Assets/Audio/Stage/VN`
- 이음새 코드는 `Assets/Scripts/Flow`(PuzzleFlow, PuzzleFlowSettings, PuzzleCommand, PuzzleStub)에 있다.

## 건드리지 말 것

- 퍼즐 폴더(`Assets/Scripts/HairyBall` 등)는 고치지 않는다.
- 같은 씬을 둘이 함께 고치지 않는다.
- `ProjectSettings`와 `Packages/manifest.json`을 고칠 때는 미리 말한다.

## 가지와 PR

- `develop`에서 `feature/…` 가지를 따고, 작은 PR로 `develop`에 연다.
- `docs/`에 가지 규칙 문서가 생기면 그것을 따른다.

## Yarn 패키지가 열리지 않을 때

- Yarn Spinner는 `Packages/manifest.json`의 `dev.yarnspinner.unity`(git, `#v3.3.2`)다.
- Unity를 열면 Package Manager가 git에서 받는다. 그러려면 git이 PATH에 있어야 한다(명령창에서 `git --version`).
- Window > Package Manager에서 Yarn Spinner 3.3.2가 보이는지 본다. 없거나 오류면 Unity를 닫고 git을 PATH에 둔 뒤 다시 연다.
