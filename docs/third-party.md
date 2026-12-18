# 참고한 바깥 저장소

파일이나 그림을 들이지 않았다. 동작과 값만 읽고 우리 구조로 새로 짰다.

| 저장소 | 라이선스 | 본 판 | 무엇을 참고했나 |
|---|---|---|---|
| [taha-heidaryfard/Game-Side-Mobile](https://github.com/taha-heidaryfard/Game-Side-Mobile) | MIT, Copyright (c) 2025 Taxtander | 커밋 5ae801ef7176cc48e72f9df7b8d648fe05afdca4 | 횡스크롤 샘플의 이동 동작과 모든 값, 카메라 감쇠, 레벨 모양(Lv3) |
| [Daagudelop/Platformer-Game-Example](https://github.com/Daagudelop/Platformer-Game-Example) | MIT | 받아 둔 사본 | 이동 값을 ScriptableObject로 나누는 꼴 |
| [Tarodev/Ultimate-2D-Controller](https://github.com/Tarodev/Ultimate-2D-Controller) | MIT, Copyright (c) 2022 Matthew Spencer | 받아 둔 사본 | 손맛 값의 이름과 뜻(코요테, 버퍼). 값은 가져오지 않았다 |

## 횡스크롤 샘플에 옮긴 값

원본 프리팹에 직렬화된 값이 코드 기본값을 덮으면 프리팹 값을 썼다.

| 값 | 원본 파일:줄 (Game-Side-Mobile) | 우리 자리 |
|---|---|---|
| 10 | Assets/Game Objects/Player/Virtual Guy/Player.prefab:139 (코드 기본값 6, Assets/Scripts/Player/PlayerMovement.cs:43) | PlayerMoveStats.asset, Move Speed |
| 14 | Player.prefab:140 (코드 기본값 12, PlayerMovement.cs:44) | Jump Velocity |
| 2 | Player.prefab:141, PlayerMovement.cs:45 | Max Jump Count |
| 0.15 | Player.prefab:148, PlayerMovement.cs:54 | Coyote Time |
| 0.2 | Player.prefab:149, PlayerMovement.cs:55 | Jump Buffer Time |
| 6 | PlayerMovement.cs:146, 153 | Wall Jump Horizontal |
| 0.7 | PlayerMovement.cs:187 | Wall Jump Lock Time |
| 8 | PlayerMovement.cs:105 | Wall Slide Damping |
| 3 | Player.prefab:115 (m_GravityScale) | Gravity Scale |
| 1.32 | Player.prefab:143 | Ground Check Distance |
| 0.65 | Player.prefab:144 | Wall Check Distance |
| 8 | Player.prefab:112 (m_Mass) | Assets/Prefabs/Player/Player.prefab, Rigidbody2D Mass |
| 0.125 (프레임마다 Lerp) | Assets/Game Objects/Camera/Main Camera.prefab:100 (smoothSpeed), Assets/Scripts/Camera/SmoothCameraFollow.cs:14, 62 | SideScroll.unity Follow Camera, Position Composer Damping X, Y = 0.58 |
| (0, -0.5, -10) | Main Camera.prefab:101 (offset) | Position Composer Target Offset (0, -0.5, 0)과 Camera Distance 10 |

### 카메라 감쇠를 옮긴 셈

원본은 LateUpdate마다 `Lerp(현재, 목표, 0.125)`라 한 프레임에 남은 거리의 0.875가 남는다. Cinemachine의 Damping은 남은 거리가 약 1%가 되는 시간이다. 60fps에서 0.875^n = 0.01이면 n은 약 34.5프레임, 곧 0.575초라 Damping X, Y를 0.58로 두었다. 원본은 프레임 수에 따라 빠르기가 바뀌지만 Cinemachine은 시간으로 맞춘다. 원본의 경계(useBounds)와 앞보기(useLookAhead)는 Main Camera.prefab:102, 107에서 꺼져 있어 옮기지 않았다.
