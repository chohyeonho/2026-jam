# 샘플

## 횡스크롤

원본 Game-Side-Mobile(docs/third-party.md)의 플레이어 이동을 베껴 적은 2D 횡스크롤 샘플이다. 달리기, 점프, 코요테 타임, 점프 버퍼, 2단 점프, 벽 미끄럼, 벽 점프가 있다.

### 여는 법

`Assets/Scenes/Samples/SideScroll.unity`를 열고 플레이한다. 왼쪽, 오른쪽 화살표나 A, D로 달리고 Space로 뛴다.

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
