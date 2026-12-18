# 플레이 봇

프레임이 흘러야 확인되는 동작(점프, 씬 넘기기 같은 것)을 손으로 다시 플레이하지 않고 확인하는 편집기 도구다. 봇은 실제 입력 길로만 플레이한다. 가상 키보드에 키를 누르고 떼고, 살아 있는 상태를 읽기만 한다. 게임 함수를 직접 부르거나 순간이동하지 않는다.

## 쓰는 법

- **메뉴**: Project 창에서 대본 에셋(BotScript)을 고르고 `Tools > Play Bot > Run Selected Script`. 대본이 끝나도 플레이 모드에 머문다. 사람은 거기서 이어서 본다.
- **진입점(편집기 코드, pipeline eval)**: `EditorBot.PlayBot.Run("Assets/ScriptableObjects/Bot/SampleKeyPress.asset")`. 끝나면 플레이 모드를 나간다. 결과 파일 경로와 플레이 모드에 머물지를 받는 `Run(대본 경로, 결과 경로, 끝나면 나갈지)`도 있다.
- **batch**: `Unity -projectPath <프로젝트> -batchmode -executeMethod EditorBot.PlayBot.RunFromCommandLine -botScript <대본 경로> [-botResult <결과 파일>]`. 끝나면 편집기를 닫고, 성공이면 0, 실패면 1로 끝난다. batch로 돌린 것은 아직 확인하지 않았다.
- **결과**: `Logs/PlayBot/<대본 이름>.txt`(git이 무시하는 폴더)에 성공 또는 실패, 까닭, 마지막으로 본 증거, 걸린 실제 시간과 게임 시간, 프레임 수, 걸음마다의 기록을 적는다. 같은 글을 Console에도 남긴다.

## 봇이 하는 일

1. 대본의 시작 씬으로 플레이 모드에 들어간다.
2. 입력 설정을 DontSave 복사본으로 바꾼다(backgroundBehavior는 IgnoreFocus, editorInputBehaviorInPlayMode는 AllDeviceInputAlwaysGoesToGameView). 그래서 편집기가 포커스를 잃어도 키가 들어간다. 프로젝트의 설정 에셋은 바꾸지 않는다.
3. 가상 키보드 `PlayBotKeyboard`를 더하고 CanRunInBackground로 표시하고 MakeCurrent 한다. 진짜 키보드에는 아무것도 쓰지 않는다.
4. 프레임마다 입력 업데이트 직전에 QueueStateEvent로 키 상태를 넣는다. 누르는 길이는 게임 시간(Time.time)으로 잰다.
5. 걸음의 증거를 보면 키를 다 떼고 다음 걸음으로 간다. 걸음의 제한 시간(실제 초)이 지나면 실패로 끝낸다.
6. 끝나면 장치를 빼고, 원래 키보드를 MakeCurrent 하고, 입력 설정과 Application.runInBackground를 되돌리고, 결과를 쓴다.

## 대본 고치는 자리

- 클래스: `Assets/Editor/Bot/BotScript.cs`. 런타임에서 쓰지 않아 편집기 어셈블리에 둔다. 칸마다 Tooltip이 있다.
- 에셋: `Assets/ScriptableObjects/Bot/`. 새 대본은 Project 창에서 `Create > Play Bot > Bot Script`.
- 걸음 칸: 누를 키(None이면 안 누름), 누르는 길이(게임 초), 증거의 종류(None, Scene, Value), 씬 이름, 값을 읽을 컴포넌트 클래스 이름과 필드나 속성 이름, 기대값(글자로 비교), 제한 시간(실제 초).
- 본보기 `SampleKeyPress.asset`: SampleScene 도착을 보고, Space를 0.2초 눌러 `KeyPressCounter.Count`가 1이 되는 것을 본다. develop에는 키로 바뀌는 값이 없어 시험용 컴포넌트 `Assets/Scripts/Core/KeyPressCounter.cs`를 SampleScene에 두었다.

## 씬 흐름 대본 (feature/scenes 뒤)

feature/scenes가 develop에 들어오면 `Assets/ScriptableObjects/Bot/SceneFlow.asset`을 이렇게 쓴다. 키는 그 가지가 정한 넘기기 키로 바꾼다.

1. 증거 Scene `Title`, 키 없음.
2. 넘기기 키를 짧게 누름, 증거 Scene `Game`.
3. 게임을 끝내는 입력(그 가지가 정한 것), 증거 Scene `Result`.

시작 씬은 Title 씬 경로로 둔다.

## PlayMode 시험 자리를 두지 않는 까닭

우리 게임 코드는 어셈블리 정의(asmdef) 없이 Assembly-CSharp에 들어간다. 시험 어셈블리는 asmdef로 만들어야 하는데 asmdef 어셈블리는 Assembly-CSharp를 참조할 수 없다. 그래서 PlayMode 시험은 게임 코드를 부르지 못한다. 봇은 편집기 코드(Assembly-CSharp-Editor)라서 asmdef 없이도 게임 코드를 볼 수 있다. 프레임이 흘러야 확인되는 동작은 PlayMode 시험 대신 봇으로 확인한다.

## 원본

방식과 값을 베꼈다. 코드는 옮기지 않았다.

- `C:\Users\robor\Documents\GitHub\DJ\.wiki\engineering\wiki\references\플레이 상태 재현 방식.md:24-30` ('봇의 규약')
- `C:\Users\robor\Documents\GitHub\DJ\.wiki\engineering\wiki\references\Unity 확인 영상과 가상 입력.md:21-29` ('키 입력을 대신 넣기')
- `C:\Users\robor\Documents\GitHub\DJ\tmp\orca_unity_session.json:16` (notes_input)
- Dojuck `Assets/Game/Probe/UnityProbeGame.cs`(가상 키보드 DojuckProbeKeyboard와 QueueStateEvent): Dojuck checkout에는 없고 `C:\Users\robor\Documents\GitHub\DJ\tmp\1204_워커_배정\상주\patches\261209-050632_probe07.patch:2774-2855`에서 읽었다.
- Dojuck `C:\Users\robor\Documents\GitHub\DJ\Dojuck\Assets\Game\Tests\PlayMode\InputActionsSourceTests.cs:29` (AddDevice&lt;Keyboard&gt;)
