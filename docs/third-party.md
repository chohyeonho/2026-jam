# 참고한 바깥 저장소

바깥 저장소는 옮겨 들이지 않았다. 읽고 동작과 값을 참고해 우리 구조로 새로 지었다. 파일이나 폴더를 통째로 들인 것은 없다.

| 저장소 | 커밋 | 라이선스 | 참고한 것 |
| --- | --- | --- | --- |
| [villesepp/UnityGameJamTemplate](https://github.com/villesepp/UnityGameJamTemplate) | 16aa09c3e52611fe6adddb87e8118a91aa6e2182 | 코드 MIT, Copyright (c) 2026 villesepp. 원본 임시 그림 CC0, 외부 소리 CC0(이 샘플은 그림과 소리를 가져오지 않았다) | 8방향 이동, 따라오는 적과 닿으면 깎는 피해, 체력 아이템, 카운트다운 타이머, 지는 조건, 카메라 따라가기의 동작과 값 |
| [Unity-Technologies/UnityPlayground](https://github.com/Unity-Technologies/UnityPlayground) | 받아 둔 복사본(tmp/clones/UnityPlayground) | MIT, Unity Technologies | 인스펙터만으로 값을 고치게 하는 짜임(Move, CameraFollow, HealthSystem, 아이템). 값은 가져오지 않았다 |

## 가져온 값과 출처

원본 프리팹이나 씬에 저장된 값이 코드 기본값을 덮을 때는 그 저장된 값을 원본 값으로 삼았다. 파일은 모두 UnityGameJamTemplate @16aa09c 안의 경로다.

| 값 | 원본 파일:줄 | 우리 에셋의 칸 |
| --- | --- | --- |
| 플레이어 이동 속도 5 | Assets/_TopDownStarter/Prefabs/Player/Player.prefab:218 (코드 기본값도 5, Scripts/Player/TopDownPlayerController.cs:8) | PlayerStats.asset Move Speed |
| 플레이어 최대 체력 3 | Assets/_TopDownStarter/Prefabs/Player/Player.prefab:232 | PlayerStats.asset Max Health |
| 적 속도 2 | Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:185 (코드 기본값도 2, Scripts/Gameplay/ChaserEnemy.cs:11) | EnemyStats.asset Move Speed |
| 적이 멈추는 거리 0.1 | Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:186 (Scripts/Gameplay/ChaserEnemy.cs:12) | EnemyStats.asset Stopping Distance |
| 적이 닿으면 깎는 체력 1 | Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:199 (DamageZone, 코드 기본값 Scripts/Gameplay/DamageZone.cs:8) | EnemyStats.asset Contact Damage |
| 다시 깎기까지 1초 | Assets/_TopDownStarter/Prefabs/Gameplay/ChaserEnemy.prefab:200 (Scripts/Gameplay/DamageZone.cs:9) | EnemyStats.asset Damage Cooldown |
| 아이템이 채우는 체력 1 | Assets/_TopDownStarter/Prefabs/Gameplay/HealthPickup.prefab:144 (Scripts/Gameplay/HealthPickup.cs:7) | ItemStats.asset Heal Amount |
| 판의 시간 60초 | Assets/_TopDownStarter/Scripts/Gameplay/GameTimer.cs:7 (02_Game.unity에서 덮지 않음) | GameRules.asset Start Time |
| 시간이 다 되면 진다(켜짐) | Assets/_TopDownStarter/Scripts/Gameplay/GameTimer.cs:9 | GameRules.asset Lose When Time Runs Out |
| 카메라 감쇠 0.1초 | Assets/_TopDownStarter/Scenes/02_Game.unity:1350 (TopDownCameraFollow smoothTime, 코드 기본값 0.15는 Scripts/Camera/TopDownCameraFollow.cs:9) | 씬 Follow Camera의 CinemachinePositionComposer Damping x, y = 0.1, z = 0 |

- 카메라: 원본은 Vector3.SmoothDamp의 smoothTime으로 x, y를 부드럽게 따라간다. Position Composer의 Damping도 목표에 닿는 데 걸리는 대략의 시간(초)이라 가장 가까운 칸이다. 2D라 깊이(z)는 0으로 둔다. 원본엔 Dead Zone이 없으니 두지 않는다.
- 이기는 규칙(아이템을 모두 주우면 승리)은 원본에 없고 이 샘플이 정한 것이다.
