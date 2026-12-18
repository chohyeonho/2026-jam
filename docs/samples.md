# 샘플

## 횡스크롤

달리고 뛰는 2D 횡스크롤 샘플이다. 코요테 타임, 점프 버퍼, 2단 점프, 벽 점프가 있고, 구덩이에 떨어지면 시작 자리로 되살아난다. 동작과 값은 Game-Side-Mobile을 참고해 우리 구조로 새로 지었다(출처는 [third-party.md](third-party.md)).

### 여는 법

1. Project 창에서 `Assets/Scenes/Samples/SideScroll.unity`를 두 번 눌러 연다.
2. Play를 누른다. A/D 또는 화살표로 달리고 Space로 뛴다. 공중에서 한 번 더 누르면 2단 점프, 벽에 붙어 누르면 벽 점프다.

씬의 Bootstrap(`Assets/Scripts/Bootstrap/SideScrollBootstrap.cs`)이 Play 때 `Assets/Prefabs/Player/Player.prefab`을 Spawn Point에 만들고, Follow Camera와 Stage의 되살리기에 잇는다.

### 값을 고치는 자리

| 고칠 것 | 에셋 | 칸 |
|---|---|---|
| 달리기 속도 | `Assets/ScriptableObjects/Player/PlayerMoveStats.asset` | Move Speed |
| 점프 높이(위 속도) | 같은 에셋 | Jump Velocity |
| 점프 수(2단 점프) | 같은 에셋 | Max Jump Count |
| 코요테 타임 | 같은 에셋 | Coyote Time |
| 점프 버퍼 | 같은 에셋 | Jump Buffer Time |
| 벽 점프 옆 속도 | 같은 에셋 | Wall Jump Horizontal |
| 벽 점프 뒤 조작 막는 시간 | 같은 에셋 | Wall Jump Lock Time |
| 벽 미끄러짐 | 같은 에셋 | Wall Slide Damping |
| 중력 | 같은 에셋 | Gravity Scale |
| 땅, 벽 찾는 거리 | 같은 에셋 | Ground Check Distance, Wall Check Distance |
| 카메라 따라가는 부드러움 | 씬의 Follow Camera, Cinemachine Position Composer | Damping |
| 카메라가 플레이어보다 얼마나 위아래를 비추나 | 같은 부품 | Target Offset |
| 보이는 넓이 | 씬의 Follow Camera, Cinemachine Camera | Lens > Orthographic Size |
| 떨어지면 되살리는 높이 | 씬의 Stage, Fall Respawn | Kill Y |
| 되살아나는 자리 | 씬의 Spawn Point | Transform Position |

칸에 마우스를 올리면 뜻이 나온다. 레벨 모양은 씬의 Grid > Ground 타일맵을 Tile Palette로 고친다(타일은 `Assets/Art/Stage/GroundTile.asset`).
