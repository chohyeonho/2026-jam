# 샘플

## 탑다운

여덟 방향으로 움직이고, 따라오는 적을 피하고, 아이템과 동전을 줍는 탑다운 2D 샘플이다. 코드는 동작이 검증된 잼 틀 villesepp/UnityGameJamTemplate(@16aa09c)의 `Assets/_TopDownStarter/Scripts`를 우리 규칙의 파일로 베껴 적은 것이다. 무엇을 어디서 베꼈는지는 [third-party.md](third-party.md)에 있다.

### 여는 법

지금은 코드와 입력만 있고 씬과 프리팹은 아직 없다(2단계에서 만든다). 2단계 뒤에는 이렇게 연다.

1. Unity Hub에서 이 저장소를 연다(판은 `ProjectSettings/ProjectVersion.txt`에 적힌 6000.7).
2. Project 창에서 탑다운 샘플 씬을 두 번 눌러 연다.
3. Play를 누른다. WASD나 화살표로 움직이고, Esc, P, 게임패드 Start로 멈춘다(입력은 `Assets/ScriptableObjects/Player/TopDownControls.inputactions`의 Player/Move와 Player/Pause).

- 체력이 0이 되면 PlayerDeathHandler가, 시간이 0이 되면 GameTimer가 게임 오버로 보낸다.
- 동전을 모두 모으면 CollectAllObjective가 승리로 보낸다.

### 값을 고치는 자리

값은 코드가 아니라 아래 값 에셋의 인스펙터에서 고친다. 칸에 마우스를 올리면 뜻과 원본 값이 뜬다. 에셋은 Project 창에서 Create > Settings 아래로 만든다.

| 고칠 것 | 값 에셋 클래스 | 칸 |
| --- | --- | --- |
| 플레이어 이동 속도, 최대 체력 | `Assets/Scripts/Player/PlayerMoveSettings.cs` | Move Speed, Max Health |
| 적이 다가오는 속도, 멈추는 거리 | `Assets/Scripts/Enemy/ChaserSettings.cs` | Move Speed, Stopping Distance |
| 적이 닿으면 깎는 체력, 다시 깎기까지 기다리는 시간 | `Assets/Scripts/Enemy/ChaserSettings.cs` | Damage Amount, Damage Cooldown |
| 아이템이 채우는 체력 | `Assets/Scripts/Item/PickupSettings.cs` | Heal Amount |
| 동전 하나의 점수 | `Assets/Scripts/Item/PickupSettings.cs` | Coin Score Value |
| 판의 시간, 시간이 다 되면 지는지 | `Assets/Scripts/Core/CoreSettings.cs` | Start Time, Game Over When Time Runs Out |
| 카메라가 따라오는 늦춤 | `Assets/Scripts/Core/CoreSettings.cs` | Camera Damping(씬의 CinemachinePositionComposer Damping에 넣는다) |
| 소리 크기 기본값 | `Assets/Scripts/Core/CoreSettings.cs` | Master, Music, SFX, UI Volume |
| 점수 표시의 앞글, 자리 수, 올라가는 빠르기 | `Assets/Scripts/Core/CoreSettings.cs` | Score Prefix, Score Minimum Digits, Score Points Per Second |
| 시간 표시의 경고 초와 색 | `Assets/Scripts/Core/CoreSettings.cs` | Timer Warning Threshold Seconds, Timer Normal Color, Timer Warning Color |

### 짜임

- 코드: `Assets/Scripts/Player`(TopDownPlayerController, PlayerDeathHandler, PauseInput, PlayerMoveSettings), `Enemy`(ChaserEnemy, DamageZone, ChaserSettings), `Item`(HealthPickup, CoinPickup, PickupSettings), `Core`(Health, GameTimer, GameManager, AudioManager, ScoreManager, CollectAllObjective, CoreSettings), `UI`(HealthDisplay, ScoreDisplay, TimerDisplay, GameOverUI, VictoryUI, PauseMenuButton), `Bootstrap`(TopDownBootstrap).
- 씬의 TopDownBootstrap이 원본 Bootstrapper처럼 Core 프리팹(GameManager, AudioManager, ScoreManager)이 없으면 만들고 판 상태를 정한 뒤, 부품마다 값 에셋을 Init으로 넘긴다. 새 부품은 그 칸에 끌어 넣고 Awake에 Init 한 줄을 더한다.
- Player, Enemy, Item 코드는 UI를 부르지 않는다. Health(HealthChanged, Died), GameTimer(TimeChanged, Finished), GameManager(StateChanged), ScoreManager(ScoreChanged)가 C# event로 알리고 UI가 받는다.
- GameOverUI, VictoryUI의 다시 하기와 메인 메뉴 단추는 SceneLoader를 아직 베끼지 않아 비어 있다.
