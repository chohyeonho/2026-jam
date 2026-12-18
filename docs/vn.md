# 비주얼 노벨(VN)

VN 쪽의 시작점과 전투로 넘어가는 이음새를 적는다.

## 여는 씬

- `Assets/Scenes/VN/VNMain.unity`를 열고 Play를 누른다. `Start` 노드부터 대화가 저절로 시작한다.
- 전투 자리 씬은 `Assets/Scenes/VN/BattleStub.unity`다. 이기기와 지기 단추로 전투를 끝낸다.
- 빌드 목록(File > Build Profiles의 Scene List, `ProjectSettings/EditorBuildSettings.asset`)에 `VNMain`(0번)과 `BattleStub`이 들어 있다. 이름으로 여는 씬은 이 목록에 없으면 열리지 않는다.
- 층마다 여는 씬 이름은 `Assets/ScriptableObjects/Flow/BattleFlowSettings.asset`에 있고, VNMain의 Battle Command가 이 에셋을 쓴다.
- 선택지 단추는 Yarn의 Option Item 프리팹을 Neo둥근모로 바꾼 변형 `Assets/Prefabs/VN/Option Item NeoDunggeunmo.prefab`에서 만들어진다.
- 씬에는 Yarn Spinner의 Dialogue Runner, 대사 창(Line Presenter), 선택지(Options Presenter), `BeforeJam.Flow.BattleCommand`, `BeforeJam.VN.VisualNovelStage`가 놓인다.
- 입력은 새 Input System으로 읽는다(EventSystem에는 Input System UI Input Module). UI 글은 TextMeshPro다. 대사와 일반 글은 Galmuri11, 이름표와 단추는 Neo둥근모를 쓴다.

## 대본 쓰는 자리

- `Assets/Dialogue`에 `.yarn`을 둔다. `Assets/Dialogue/VNMain.yarnproject`가 이 폴더 아래의 `.yarn`을 모두 모은다.
- 시작 노드는 `Start`(`Assets/Dialogue/VNMain.yarn`)다.
- 화면 명령: `<<background 이름>>`, `<<portrait 인물 표정>>`(표정이 `hide`면 내린다). 이름과 그림의 짝은 VisualNovelStage의 목록에 둔다.

## 전투 부르기

- 대본에서 `<<battle 층>>`을 쓴다. 층은 1, 2, 3이다.
- 전투 씬이 VN 씬 위에 더해 열리고(Additive), 그동안 VN의 캔버스와 카메라는 꺼진다.
- 전투가 끝나면 그 씬만 닫히고, 대화는 `<<battle>>` 다음 줄에서 잇는다.
- 결과는 bool 변수 `$battle_won`에 들어간다. 노드 앞에서 `<<declare $battle_won = false>>`로 둔다.

```
<<battle 1>>
<<if $battle_won>>
    안내자: 이겼다.
<<else>>
    안내자: 졌다.
<<endif>>
```

## 전투 쪽이 할 일

- 전투가 끝날 때 한 줄만 부른다: `BeforeJam.Flow.BattleFlow.Finish(won);` (이겼으면 true)
- 지금 층은 `BattleFlow.Floor`에서 읽는다(Awake나 Start에서).
- 층마다 여는 씬 이름은 `BattleFlowSettings` 에셋(Create > BeforeJam > Battle Flow Settings)에서 바꾼다. 기본은 모두 `BattleStub`이다.
- 전투 씬은 EditorBuildSettings에 넣어야 열린다. 전투 씬에는 제 카메라를 두고, EventSystem은 VNMain의 것을 쓴다.

## 자기 폴더

- `Assets/Scenes/VN`, `Assets/Scripts/VN`, `Assets/Dialogue`, `Assets/Prefabs/VN`, `Assets/ScriptableObjects/Flow`
- 이음새 코드는 `Assets/Scripts/Flow`(BattleFlow, BattleFlowSettings, BattleCommand, BattleStub)에 있다.

## 건드리지 말 것

- 전투 폴더(`Assets/Scripts/HairyBall` 등)는 고치지 않는다.
- 같은 씬을 둘이 함께 고치지 않는다.
- `ProjectSettings`와 `Packages/manifest.json`을 고칠 때는 미리 말한다.

## 가지와 PR

- `develop`에서 `feature/…` 가지를 따고, 작은 PR로 `develop`에 연다.
- `docs/`에 가지 규칙 문서가 생기면 그것을 따른다.

## Yarn 패키지가 열리지 않을 때

- Yarn Spinner는 `Packages/manifest.json`의 `dev.yarnspinner.unity`(git, `#v3.3.2`)다.
- Unity를 열면 Package Manager가 git에서 받는다. 그러려면 git이 PATH에 있어야 한다(명령창에서 `git --version`).
- Window > Package Manager에서 Yarn Spinner 3.3.2가 보이는지 본다. 없거나 오류면 Unity를 닫고 git을 PATH에 둔 뒤 다시 연다.
