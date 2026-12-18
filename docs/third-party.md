# 바깥에서 가져온 것

## UnityGameJamTemplate (탑다운 샘플의 코드)

- 원본: https://github.com/villesepp/UnityGameJamTemplate
- 커밋: 16aa09c3e52611fe6adddb87e8118a91aa6e2182
- 라이선스: 코드는 MIT, Copyright (c) 2026 villesepp. 그림과 소리는 CC0(원본 LICENSE:3 "Third-party CC0 audio: CC0, credited in README and in-game Credits").
- 원본 LICENSE 전문: 아직 옮겨 적지 않았다. 원본 저장소의 `LICENSE`(위 커밋)를 그대로 아래에 옮겨 적는 일이 남아 있다(MIT 본문만이 아니라 CC0 소리 줄까지 있는 파일이다).

원본 프로젝트를 통째로 들이지 않았다. 코드는 원본 파일 하나를 우리 파일 하나로, 로직 그대로 베껴 적었고, 원본 안의 숫자는 갈래마다 값 에셋 클래스의 칸으로 뺐다. 베낀 파일마다 머리 주석에 원본 경로가 있다.

### 베낀 파일(우리 파일 <- 원본 파일, 원본은 모두 `Assets/_TopDownStarter/` 아래)

| 우리 파일 | 원본 파일 | 바꾼 것 |
| --- | --- | --- |
| `Assets/Scripts/Player/TopDownPlayerController.cs` | `Scripts/Player/TopDownPlayerController.cs` | 빠르기를 PlayerMoveSettings에서 읽음 |
| `Assets/Scripts/Player/PlayerDeathHandler.cs` | `Scripts/Player/PlayerDeathHandler.cs` | Health.Died C# event 구독 |
| `Assets/Scripts/Player/PauseInput.cs` | `Scripts/Player/PauseInput.cs` | 튜토리얼 검사(:29-30) 뺌 |
| `Assets/Scripts/Enemy/ChaserEnemy.cs` | `Scripts/Gameplay/ChaserEnemy.cs` | 값을 ChaserSettings에서 읽음 |
| `Assets/Scripts/Enemy/DamageZone.cs` | `Scripts/Gameplay/DamageZone.cs` | 값을 ChaserSettings에서 읽음 |
| `Assets/Scripts/Item/HealthPickup.cs` | `Scripts/Gameplay/HealthPickup.cs` | 값을 PickupSettings에서 읽음 |
| `Assets/Scripts/Core/Health.cs` | `Scripts/Gameplay/Health.cs` | UnityEvent를 C# event HealthChanged, Died로, 최대 체력은 Init으로 받음 |
| `Assets/Scripts/Core/GameTimer.cs` | `Scripts/Gameplay/GameTimer.cs` | UnityEvent를 C# event TimeChanged, Finished로, 값을 CoreSettings에서 읽음 |
| `Assets/Scripts/Core/GameManager.cs` | `Scripts/Core/GameManager.cs` | UnityEvent를 C# event StateChanged로 |
| `Assets/Scripts/Core/AudioManager.cs` | `Scripts/Audio/AudioManager.cs` | 소리 크기 기본값을 CoreSettings에서 읽음 |
| `Assets/Scripts/Bootstrap/TopDownBootstrap.cs` | `Scripts/Core/Bootstrapper.cs` | 이름 바꿈, 값 에셋 Init을 더함 |
| `Assets/ScriptableObjects/Player/TopDownControls.inputactions` | `Settings/TopDownControls.inputactions` | 그대로 |

아직 베끼지 않은 것: `Scripts/Gameplay/CoinPickup.cs`, `ScoreManager.cs`, `CollectAllObjective.cs`, `Scripts/UI/HealthDisplay.cs`, `ScoreDisplay.cs`, `TimerDisplay.cs`, `GameOverUI.cs`, `VictoryUI.cs`, `PauseMenuButton.cs`.

### 값의 출처

| 칸 | 원본 값 | 원본 파일:줄 |
| --- | --- | --- |
| PlayerMoveSettings.MoveSpeed | 5 | `Prefabs/Player/Player.prefab:218` |
| PlayerMoveSettings.MaxHealth | 3 | `Prefabs/Player/Player.prefab:232` |
| ChaserSettings.MoveSpeed | 2 | `Prefabs/Gameplay/ChaserEnemy.prefab:185` |
| ChaserSettings.StoppingDistance | 0.1 | `Prefabs/Gameplay/ChaserEnemy.prefab:186` |
| ChaserSettings.DamageAmount | 1 | `Prefabs/Gameplay/ChaserEnemy.prefab:199` |
| ChaserSettings.DamageCooldown | 1 | `Prefabs/Gameplay/ChaserEnemy.prefab:200` |
| ChaserSettings.DamageRepeatedly | 켬 | `Scripts/Gameplay/DamageZone.cs:10` (프리팹 대조 전) |
| ChaserSettings.DamageImmediatelyOnEnter | 켬 | `Scripts/Gameplay/DamageZone.cs:11` (프리팹 대조 전) |
| PickupSettings.HealAmount | 1 | `Prefabs/Gameplay/HealthPickup.prefab:144` |
| PickupSettings.DestroyOnPickup | 켬 | `Scripts/Gameplay/HealthPickup.cs:8` (프리팹 대조 전) |
| CoreSettings.StartTime | 60 | `Scripts/Gameplay/GameTimer.cs:7` |
| CoreSettings.StartTimerAutomatically | 켬 | `Scripts/Gameplay/GameTimer.cs:8` |
| CoreSettings.GameOverWhenTimeRunsOut | 켬 | `Scripts/Gameplay/GameTimer.cs:9` |
| CoreSettings.CameraDamping | 0.1 | `Scenes/02_Game.unity:1350` (smoothTime) |
| CoreSettings.MasterVolume | 1 | `Scripts/Audio/AudioManager.cs:19` |
| CoreSettings.MusicVolume | 0.7 | `Scripts/Audio/AudioManager.cs:22` |
| CoreSettings.SFXVolume | 1 | `Scripts/Audio/AudioManager.cs:25` |
| CoreSettings.UIVolume | 1 | `Scripts/Audio/AudioManager.cs:28` |

### 2단계에 들일 그림과 소리

원본의 그림과 소리는 CC0이고, 출처는 원본 `README.md`의 "Sound effect credits"(README.md:349 근처)와 게임 안 Credits 패널에 적혀 있다. 그 목록과 원본 경로를 읽어 여기에 옮겨 적는 일이 남아 있다. 그림은 `Assets/_TopDownStarter/Art/Sprites/` 아래에 있다(예: `spikeball.psd`).
