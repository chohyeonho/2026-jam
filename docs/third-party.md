# 바깥에서 가져온 것

## UnityGameJamTemplate (탑다운 샘플의 코드)

- 원본: https://github.com/villesepp/UnityGameJamTemplate
- 커밋: 16aa09c3e52611fe6adddb87e8118a91aa6e2182
- 라이선스: 코드는 MIT, Copyright (c) 2026 villesepp. 그림과 소리는 CC0(원본 LICENSE:2-3). 전문은 아래에 있다.

원본 프로젝트를 통째로 들이지 않았다. 코드는 원본 파일 하나를 우리 파일 하나로, 로직 그대로 베껴 적었고, 원본 안의 숫자는 갈래마다 값 에셋 클래스의 칸으로 뺐다. 베낀 파일마다 머리 주석에 원본 경로가 있다.

### 원본 LICENSE 전문(위 커밋의 `LICENSE` 그대로)

```text
Code: MIT
Original placeholder art: CC0
Third-party CC0 audio: CC0, credited in README and in-game Credits

MIT License

Copyright (c) 2026 villesepp

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### 베낀 파일(우리 파일 <- 원본 파일, 원본은 모두 `Assets/_TopDownStarter/` 아래)

| 우리 파일 | 원본 파일 | 바꾼 것 |
| --- | --- | --- |
| `Assets/Scripts/Player/TopDownPlayerController.cs` | `Scripts/Player/TopDownPlayerController.cs` | 빠르기를 PlayerMoveSettings에서 읽음 |
| `Assets/Scripts/Player/PlayerDeathHandler.cs` | `Scripts/Player/PlayerDeathHandler.cs` | Health.Died C# event 구독 |
| `Assets/Scripts/Player/PauseInput.cs` | `Scripts/Player/PauseInput.cs` | 튜토리얼 검사(:29-30) 뺌 |
| `Assets/Scripts/Enemy/ChaserEnemy.cs` | `Scripts/Gameplay/ChaserEnemy.cs` | 값을 ChaserSettings에서 읽음 |
| `Assets/Scripts/Enemy/DamageZone.cs` | `Scripts/Gameplay/DamageZone.cs` | 값을 ChaserSettings에서 읽음 |
| `Assets/Scripts/Item/HealthPickup.cs` | `Scripts/Gameplay/HealthPickup.cs` | 값을 PickupSettings에서 읽음 |
| `Assets/Scripts/Item/CoinPickup.cs` | `Scripts/Gameplay/Pickup.cs` | 클래스 이름 Pickup을 CoinPickup으로, 점수와 사라지는 방식을 PickupSettings에서 읽음 |
| `Assets/Scripts/Core/Health.cs` | `Scripts/Gameplay/Health.cs` | UnityEvent를 C# event HealthChanged, Died로, 최대 체력은 Init으로 받음 |
| `Assets/Scripts/Core/GameTimer.cs` | `Scripts/Gameplay/GameTimer.cs` | UnityEvent를 C# event TimeChanged, Finished로, 값을 CoreSettings에서 읽음 |
| `Assets/Scripts/Core/GameManager.cs` | `Scripts/Core/GameManager.cs` | UnityEvent를 C# event StateChanged로 |
| `Assets/Scripts/Core/AudioManager.cs` | `Scripts/Audio/AudioManager.cs` | 소리 크기 기본값을 CoreSettings에서 읽음 |
| `Assets/Scripts/Core/ScoreManager.cs` | `Scripts/Gameplay/ScoreManager.cs` | UnityEvent OnScoreChanged를 C# event ScoreChanged로 |
| `Assets/Scripts/Core/CollectAllObjective.cs` | `Scripts/Gameplay/CollectAllObjective.cs` | Pickup을 CoinPickup으로 부름 |
| `Assets/Scripts/UI/HealthDisplay.cs` | `Scripts/UI/HealthDisplay.cs` | Health.HealthChanged C# event 구독 |
| `Assets/Scripts/UI/ScoreDisplay.cs` | `Scripts/UI/ScoreDisplay.cs` | ScoreManager.ScoreChanged 구독, 표시 값을 CoreSettings에서 읽음 |
| `Assets/Scripts/UI/TimerDisplay.cs` | `Scripts/UI/TimerDisplay.cs` | GameTimer.TimeChanged 구독, 경고 초와 색을 CoreSettings에서 읽음 |
| `Assets/Scripts/UI/GameOverUI.cs` | `Scripts/UI/GameOverUI.cs` | GameManager.StateChanged 구독, SceneLoader를 부르는 단추 메서드(:87-101) 뺌 |
| `Assets/Scripts/UI/VictoryUI.cs` | `Scripts/UI/VictoryUI.cs` | GameManager.StateChanged 구독, SceneLoader를 부르는 단추 메서드(:87-101) 뺌 |
| `Assets/Scripts/UI/PauseMenuButton.cs` | `Scripts/UI/PauseMenuButton.cs` | 그대로 |
| `Assets/Scripts/Bootstrap/TopDownBootstrap.cs` | `Scripts/Core/Bootstrapper.cs` | 이름 바꿈, 값 에셋 Init을 더함 |
| `Assets/ScriptableObjects/Player/TopDownControls.inputactions` | `Settings/TopDownControls.inputactions` | 그대로 |

아직 베끼지 않은 것: `Scripts/Core/SceneLoader.cs`와 그것이 부르는 `SceneTransition`(GameOverUI, VictoryUI의 다시 하기와 메인 메뉴 단추가 부른다).

### 값의 출처

| 칸 | 원본 값 | 원본 파일:줄 |
| --- | --- | --- |
| PlayerMoveSettings.MoveSpeed | 5 | `Prefabs/Player/Player.prefab:218` |
| PlayerMoveSettings.MaxHealth | 3 | `Prefabs/Player/Player.prefab:232` |
| ChaserSettings.MoveSpeed | 2 | `Prefabs/Gameplay/ChaserEnemy.prefab:185` |
| ChaserSettings.StoppingDistance | 0.1 | `Prefabs/Gameplay/ChaserEnemy.prefab:186` |
| ChaserSettings.DamageAmount | 1 | `Prefabs/Gameplay/ChaserEnemy.prefab:199` |
| ChaserSettings.DamageCooldown | 1 | `Prefabs/Gameplay/ChaserEnemy.prefab:200` |
| ChaserSettings.DamageRepeatedly | 켬 | `Prefabs/Gameplay/ChaserEnemy.prefab:201` (코드 기본값 `Scripts/Gameplay/DamageZone.cs:10`과 같다) |
| ChaserSettings.DamageImmediatelyOnEnter | 켬 | `Prefabs/Gameplay/ChaserEnemy.prefab:202` (코드 기본값 `Scripts/Gameplay/DamageZone.cs:11`과 같다) |
| PickupSettings.HealAmount | 1 | `Prefabs/Gameplay/HealthPickup.prefab:144` |
| PickupSettings.DestroyOnPickup | 켬 | `Prefabs/Gameplay/HealthPickup.prefab:145` (코드 기본값과 같다) |
| PickupSettings.CoinScoreValue | 100 | `Scenes/02_Game.unity:496` (씬이 덮는다. 프리팹 `CoinPickup.prefab:144`와 코드 `Pickup.cs:7`은 1) |
| PickupSettings.CoinDestroyOnPickup | 켬 | `Prefabs/Gameplay/CoinPickup.prefab:145` (02_Game의 동전은 덮지 않는다. 코드 `Pickup.cs:8`도 켬) |
| CoreSettings.StartTime | 15 | `Scenes/02_Game.unity:5014` (씬이 덮는다. 코드 `GameTimer.cs:7`은 60) |
| CoreSettings.StartTimerAutomatically | 켬 | `Scenes/02_Game.unity:5015` (코드 `GameTimer.cs:8`도 켬) |
| CoreSettings.GameOverWhenTimeRunsOut | 켬 | `Scenes/02_Game.unity:5016` (코드 `GameTimer.cs:9`도 켬) |
| CoreSettings.CameraDamping | 0.1 | `Scenes/02_Game.unity:1350` (smoothTime) |
| CoreSettings.MasterVolume | 1 | `Scripts/Audio/AudioManager.cs:19` |
| CoreSettings.MusicVolume | 0.7 | `Scripts/Audio/AudioManager.cs:22` |
| CoreSettings.SFXVolume | 1 | `Scripts/Audio/AudioManager.cs:25` |
| CoreSettings.UIVolume | 1 | `Scripts/Audio/AudioManager.cs:28` |
| CoreSettings.ScorePrefix | 'SCORE ' | `Scenes/02_Game.unity:703` (씬이 덮는다. 코드 `ScoreDisplay.cs:13`은 빈 글) |
| CoreSettings.ScoreMinimumDigits | 3 | `Scenes/02_Game.unity:704` (씬이 덮는다. 코드 `ScoreDisplay.cs:14`는 6) |
| CoreSettings.ScorePointsPerSecond | 100 | `Scenes/02_Game.unity:705` (씬이 덮는다. 코드 `ScoreDisplay.cs:17`은 500) |
| CoreSettings.ScoreSnapDownwardChanges | 켬 | `Scenes/02_Game.unity:706` (코드 `ScoreDisplay.cs:18`도 켬) |
| CoreSettings.TimerWarningThresholdSeconds | 10 | `Scenes/02_Game.unity:4655` (코드 `TimerDisplay.cs:13`도 10) |
| CoreSettings.TimerNormalColor | 흰색 | `Scenes/02_Game.unity:4656` (코드 `TimerDisplay.cs:14`도 흰색) |
| CoreSettings.TimerWarningColor | 빨간색 | `Scenes/02_Game.unity:4657` (코드 `TimerDisplay.cs:15`도 빨간색) |

### 2단계에 들일 그림과 소리

아직 들이지 않았다. 2단계에서 들일 때 아래 묶음과 근거를 그대로 따른다. 경로는 모두 원본 `Assets/_TopDownStarter/` 아래다.

| 묶음 | 원본 폴더 | 만든 이 | 라이선스 | 근거(원본 파일:줄) |
| --- | --- | --- | --- | --- |
| 픽셀 그림 | `Art/` (`Art/Sprites/` 아래, 예: `spikeball.psd`) | surt, https://opengameart.org/content/simple-broad-purpose-tileset | CC0 | `Art/Art_info.txt:1-6`, `Scenes/01_MainMenu.unity:6524-6525`(Credits 패널 글 "Pixel Art Sprites by surt Licensed under CC0"), `LICENSE:2` |
| 음악 | `Audio/Chasersgaming/` | Chasersgaming, https://opengameart.org/users/chasersgaming | CC0 | `Audio/Chasersgaming/Chasersgaming_info.txt:1-3`, `Scenes/01_MainMenu.unity:6525`, `LICENSE:3` |
| 효과음 | `Audio/OwlishMedia/8-Bit-Sound-Effect-Pack/` (예: `wobbleup2.wav`) | OwlishMedia, https://opengameart.org/content/8-bit-sound-effect-pack | CC0 | `Audio/OwlishMedia/OwlishMedia_info.txt:1-3`, `Scenes/01_MainMenu.unity:6525-6526`, `LICENSE:3` |

원본 `README.md:342-353`의 Credits 절에는 파일 목록이 없고, 게임 안 Credits 패널에 넣을 갈래만 적혀 있다. 원본 Credits 패널 글은 `Scenes/01_MainMenu.unity:6524-6527`에 있고, 끝에 "Based on Game Jam Starter Kit by Ville Seppänen"이 붙는다. 우리 Credits에도 이 세 이름을 적는다.

02_Game이 쓰는 소리 중 guid로 확인한 것: 적의 피해 소리 `damageSound` guid `67bb228e4a06b4c46b84b69e974b1d84`(`Prefabs/Gameplay/ChaserEnemy.prefab:203`), 동전 소리 `pickupSound` guid `16f86728e25e69848933de9d38c856e8`(`Prefabs/Gameplay/CoinPickup.prefab:147`). 이 guid가 어느 파일의 `.meta`인지, 그리고 02_Game과 그 프리팹이 쓰는 그림 파일 하나하나는 2단계에서 파일을 들일 때 `.meta`의 guid로 짝지어 이 표에 파일 이름으로 더한다.
