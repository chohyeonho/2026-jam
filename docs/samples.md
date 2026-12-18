# 샘플

## 탑다운

여덟 방향으로 움직이고, 따라오는 적을 피하고, 아이템을 줍는 탑다운 2D 샘플이다. 잼이 시작되면 이것에서 출발한다.

### 여는 법

1. Unity Hub에서 이 저장소를 연다(판은 `ProjectSettings/ProjectVersion.txt`에 적힌 6000.7).
2. Project 창에서 `Assets/Scenes/Samples/TopDown.unity`를 두 번 눌러 연다.
3. Play를 누른다. WASD나 화살표, 게임패드 왼쪽 스틱으로 움직인다(입력은 `Assets/InputSystem_Actions`의 Player/Move).

- 아이템(초록)을 모두 주우면 이긴다. 체력이 0이 되거나 시간이 0이 되면 진다. 결과는 화면 가운데에 승리/패배로 뜬다.
- 체력은 왼쪽 위, 남은 시간은 오른쪽 위에 보인다.

### 값을 고치는 자리

값은 코드가 아니라 아래 에셋의 인스펙터에서 고친다. 칸에 마우스를 올리면 뜻이 뜬다.

| 고칠 것 | 에셋 | 칸 |
| --- | --- | --- |
| 플레이어 최대 체력 | `Assets/ScriptableObjects/Player/PlayerStats.asset` | Max Health |
| 플레이어 이동 속도 | `Assets/ScriptableObjects/Player/PlayerStats.asset` | Move Speed |
| 적이 다가오는 속도 | `Assets/ScriptableObjects/Enemy/EnemyStats.asset` | Move Speed |
| 적이 멈추는 거리 | `Assets/ScriptableObjects/Enemy/EnemyStats.asset` | Stopping Distance |
| 적이 닿으면 깎는 체력 | `Assets/ScriptableObjects/Enemy/EnemyStats.asset` | Contact Damage |
| 다시 깎기까지 기다리는 시간 | `Assets/ScriptableObjects/Enemy/EnemyStats.asset` | Damage Cooldown |
| 아이템이 채우는 체력 | `Assets/ScriptableObjects/Item/ItemStats.asset` | Heal Amount |
| 판의 시간 | `Assets/ScriptableObjects/Core/GameRules.asset` | Start Time |
| 시간이 다 되면 지는지 | `Assets/ScriptableObjects/Core/GameRules.asset` | Lose When Time Runs Out |
| 카메라가 따라오는 부드러움 | 씬의 `Follow Camera`(Cinemachine Camera) | Position Composer의 Damping |
| 카메라가 보이는 넓이 | 씬의 `Follow Camera` | Lens의 Orthographic Size |

### 짜임

- 코드: `Assets/Scripts/Player`(PlayerStats, PlayerMover), `Enemy`(EnemyStats, ChaserEnemy), `Item`(ItemStats, HealthPickup), `UI`(HudView), `Core`(Health, GameTimer, GameRules와 GameSession), `Bootstrap`(TopDownBootstrap).
- 씬의 `Bootstrap` 오브젝트의 TopDownBootstrap이 판 상태(GameSession)를 만들고 부품마다 Init으로 넘기고 승패를 잇는다. 새 부품은 그 칸에 끌어 넣고 Awake에 Init 한 줄을 더한다.
- Player, Enemy, Item 코드는 UI를 부르지 않는다. Health, GameTimer, GameSession이 C# event로 알리고 HudView가 받아 그린다.
- 프리팹: `Assets/Prefabs/Player/Player.prefab`, `Enemy/ChaserEnemy.prefab`, `Item/HealthPickup.prefab`, `UI/Hud.prefab`. 그림은 임시 단색 `Assets/Art/Core/Square.png`에 색을 입힌 것이다.
- 참고한 바깥 저장소와 옮긴 값의 출처는 [third-party.md](third-party.md)에 있다.
