# 제삼자 자산

이 저장소에 들인 남의 자산과 그 출처, 판, 라이선스를 적는다.

## raster-game-skill

- 주소: https://github.com/hyun2xyz/raster-game-skill
- 커밋: be07fc8e0475634a31b303401facd0dfa9280a9c (main)
- 라이선스: MIT License, Copyright (c) 2026 hyun2xyz (전문은 아래)
- 가져온 것: `src/renderers.js`의 세 렌더러(디더, 픽셀, 클레이 아스키)의 방식과 값. 표(BAYER, INKS, PIXEL_PALETTE, CLAY_COLORS, GLYPHS)와 셈을 URP 풀스크린 셰이더로 한 줄씩 옮겼다.
- 우리 파일: `Assets/Art/Core/Raster/RasterCommon.hlsl`, `RasterDither.shader`, `RasterPixel.shader`, `RasterClayAscii.shader`. 각 파일 머리에 원본 주소, 커밋, 원본 줄을 적었다.

```
MIT License

Copyright (c) 2026 hyun2xyz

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

## Galmuri11

- 주소: https://github.com/quiple/galmuri
- 받은 파일: 커밋 71e1cacf1437a11220307120e63e30bc275312d4 (main)의 `dist/Galmuri11.ttf`, 5,376,428바이트, SHA-256 e24256f42e43713d2ea086a1e1669d78b968f5b3cc547e5c157f0606ffa5def1. 같은 dist의 비트맵 파일 이름이 2.40.4이고, 그때 최신 릴리스는 v2.40.4(커밋 bdb86ae89466a361eb8df861222736b81ff975ef)다. package.json의 version 칸은 2.40.3으로 남아 있다.
- 받은 날: 2026-12-18
- 라이선스: SIL Open Font License 1.1 (OFL). 전문은 저장소 `ofl.md`를 그대로 둔 `Assets/Art/Core/Fonts/Galmuri11-OFL.txt`
- 우리 파일: `Assets/Art/Core/Fonts/Galmuri11.ttf`는 받은 그대로이고, `Assets/Art/Core/Fonts/Galmuri11 Raster.asset`은 그것으로 만든 TMP 글꼴 에셋이다(Dynamic, 12pt, 여백 2, RASTER_HINTED, 1024x1024, Point).

## Neo둥근모 (NeoDunggeunmo)

- 주소: https://github.com/neodgm/neodgm
- 받은 파일: 릴리스 v1.601의 https://github.com/neodgm/neodgm/releases/download/v1.601/neodgm.ttf, 651,044바이트, SHA-256 77305267996073aae07bad9313dad2e306a4128e55bfafbed4c41558fee57b4d. 태그 커밋은 cbe9a3c6b7067c62612570ee1261b39a31e5061b(main과 같다). 저장소에는 TTF가 없고(.gitignore) 릴리스에만 있어 릴리스에서 받았다.
- 받은 날: 2026-12-18
- 라이선스: SIL Open Font License 1.1 (OFL). 전문은 저장소 `LICENSE.txt`를 그대로 둔 `Assets/Art/Core/Fonts/NeoDunggeunmo-OFL.txt`. Neo둥근모는 게임 파일에 넣는 것을 허용하고, 저작권 고지와 라이선스 전문을 사용자가 볼 수 있는 곳에 두라고 안내한다.
- 우리 파일: `Assets/Art/Core/Fonts/NeoDunggeunmo.ttf`는 받은 `neodgm.ttf`를 이름만 바꾼 것이고, `Assets/Art/Core/Fonts/NeoDunggeunmo Raster.asset`은 그것으로 만든 TMP 글꼴 에셋이다(Dynamic, 16pt, 여백 2, RASTER_HINTED, 1024x1024, Point).

## TextMeshPro 기본 자원

- `Assets/TextMesh Pro/`는 uGUI 2.7.0(com.unity.ugui)에 든 `TMP Essential Resources.unitypackage`를 GUID 그대로 들여온 것이다(e9005ac). 기본 글꼴 LiberationSans는 지우지 않고 두며, 그 라이선스는 그 안의 `Fonts/LiberationSans - OFL.txt`에 있다. TMP 설정의 기본 글꼴은 Galmuri11 Raster다.

## BaronCyrus/PixelEffects

- 주소: https://github.com/BaronCyrus/PixelEffects
- 커밋: 6fff781bb7ba26eefe31232938d8160fbd9a06ed
- 무엇: patch-gg/pixelfx(MIT) 0.3.1에서 구운 픽셀 아트 효과의 유니티 이식판. 패키지를 통째로 들이지 않고, 재생 코드의 로직과 고른 효과의 스프라이트만 옮긴다.

### LICENSE 전문

```
MIT License

Copyright (c) 2026 BaronCyrus (Unity port: runtime, shader, editor tools, bake script)
Copyright (c) 2026 Patch (pixelfx: the effects and the renderer they are baked from)
Copyright (c) 2026 Hugo Duprez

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

### 베낀 파일

원본 경로는 `Packages/com.baroncyrus.pixelfx/` 아래다.

| 우리 파일 | 원본 파일 |
|---|---|
| Assets/Scripts/Core/Effects/PixelFxPlayer.cs | Runtime/PixelFxPlayer.cs |
| Assets/Scripts/Core/Effects/PixelFxAsset.cs | Runtime/PixelFxAsset.cs (PixelFxHit 포함) |
| Assets/Scripts/Core/Effects/PixelFxSettings.cs | 새 파일. 위 두 원본 안의 숫자를 뺀 값 에셋 클래스 |
| Assets/Art/Core/Effects/Shaders/PixelFxSprite.shader (2단계) | Runtime/Shaders/PixelFxSprite.shader |
| Assets/Art/Core/Effects/Shaders/PixelFxSprite.mat (2단계) | Runtime/Materials/PixelFxSprite.mat |
| Assets/Art/Core/Effects/&lt;장르&gt;/&lt;이름&gt;.png와 .meta (2단계) | Effects/&lt;category&gt;/&lt;name&gt;.png와 .meta |

### 효과 목록

| 장르 | 우리 이름 | 원본 파일 |
|---|---|---|
| 횡스크롤 | 피격 스파크 | Effects/impacts/hit-spark.png |
| 횡스크롤 | 착지 먼지 | Effects/impacts/heavy-landing.png |
| 횡스크롤 | 베기 | Effects/melee/sword-slash.png |
| 횡스크롤 | 폭발 | Effects/explosions/barrel-explosion.png |
| 탑다운 | 범위 공격 | Effects/impacts/ground-slam.png |
| 탑다운 | 투사체 충격 | Effects/impacts/bullet-impact.png |
| 탑다운 | 마법진 | Effects/arcane/magic-circle-cast.png |
| 탑다운 | 획득 | Effects/pickups/collect-burst.png |
| 비주얼노벨 | 등장과 사라짐 | Effects/spawn/poof.png |
| 비주얼노벨 | 반짝임 | Effects/pickups/key-glint.png |
| 비주얼노벨 | 화면 전환 | Effects/transitions/iris.png |
| 비주얼노벨 | 감정 강조 | Effects/ui/exclamation.png |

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
| `Assets/Scripts/Player/TopDownPlayerController.cs` | `Scripts/Player/TopDownPlayerController.cs` | 빠르기를 TopDownMoveSettings에서 읽음 |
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
| TopDownMoveSettings.MoveSpeed | 5 | `Prefabs/Player/Player.prefab:218` |
| TopDownMoveSettings.MaxHealth | 3 | `Prefabs/Player/Player.prefab:232` |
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

### 들인 그림과 소리

원본 `Scenes/02_Game.unity`와 그것이 쓰는 프리팹(`Prefabs/Gameplay/CoinPickup.prefab`, `ChaserEnemy.prefab`, `DamageZone.prefab`, `HealthPickup.prefab`, `Prefabs/Core/Core.prefab`, `Prefabs/Player/Player.prefab`)이 guid로 가리키는 파일만 들였다. 파일과 `.meta`는 바이트 그대로이고 GUID도 원본과 같다. 원본 경로는 `Assets/_TopDownStarter/` 아래, 우리 경로는 `Art/`가 `Assets/Art/Samples/TopDown/`, `Audio/`가 `Assets/Audio/Samples/TopDown/`이다.

| 우리 파일 | 원본 파일 | GUID | 만든 이, 라이선스 | 쓰는 곳(원본) |
| --- | --- | --- | --- | --- |
| `Assets/Art/Samples/TopDown/Sprites/coin.psd` | `Art/Sprites/coin.psd` | 07fd899db4be2ed43905d1429666f476 | surt, CC0 | `CoinPickup.prefab` |
| `Assets/Art/Samples/TopDown/Sprites/enemy.psd` | `Art/Sprites/enemy.psd` | 4280ad884519cb54db2e051bdeed4f6d | surt, CC0 | `02_Game.unity` |
| `Assets/Art/Samples/TopDown/Sprites/health.psd` | `Art/Sprites/health.psd` | 81281d0249db2054c8b46305a9a47d2b | surt, CC0 | `HealthPickup.prefab` |
| `Assets/Art/Samples/TopDown/Sprites/player.psd` | `Art/Sprites/player.psd` | 974a9faad024a65488cc1ffe73bec8b9 | surt, CC0 | `02_Game.unity` |
| `Assets/Art/Samples/TopDown/Sprites/slime.psd` | `Art/Sprites/slime.psd` | a843ed3f8dde03f47ad24a061fdfe9f8 | surt, CC0 | `02_Game.unity` |
| `Assets/Art/Samples/TopDown/Sprites/spikeball.psd` | `Art/Sprites/spikeball.psd` | 2908cb0b01710be44aec3f07fdfc305b | surt, CC0 | `DamageZone.prefab` |
| `Assets/Art/Samples/TopDown/UI/button.psd` | `Art/UI/button.psd` | 63a6757793936b34a87d15d53dd70606 | surt, CC0 | `02_Game.unity` |
| `Assets/Audio/Samples/TopDown/Chasersgaming/music/resow.mp3.mp3` | `Audio/Chasersgaming/music/resow.mp3.mp3` | 7f3b287f958ae9f44bc934f048483537 | Chasersgaming, CC0 | `02_Game.unity` |
| `Assets/Audio/Samples/TopDown/OwlishMedia/8-Bit-Sound-Effect-Pack/collect2.wav` | `Audio/OwlishMedia/8-Bit-Sound-Effect-Pack/collect2.wav` | 16f86728e25e69848933de9d38c856e8 | OwlishMedia, CC0 | `CoinPickup.prefab` (pickupSound) |
| `Assets/Audio/Samples/TopDown/OwlishMedia/8-Bit-Sound-Effect-Pack/collect4.wav` | `Audio/OwlishMedia/8-Bit-Sound-Effect-Pack/collect4.wav` | 895230f4ed060c243aab9be7ab036e4e | OwlishMedia, CC0 | `HealthPickup.prefab` |
| `Assets/Audio/Samples/TopDown/OwlishMedia/8-Bit-Sound-Effect-Pack/ouch.wav` | `Audio/OwlishMedia/8-Bit-Sound-Effect-Pack/ouch.wav` | 67bb228e4a06b4c46b84b69e974b1d84 | OwlishMedia, CC0 | `ChaserEnemy.prefab` (damageSound) |
| `Assets/Audio/Samples/TopDown/OwlishMedia/8-Bit-Sound-Effect-Pack/plop.wav` | `Audio/OwlishMedia/8-Bit-Sound-Effect-Pack/plop.wav` | 41c81a925139a49499fe1bb8354a7807 | OwlishMedia, CC0 | `02_Game.unity` |
| `Assets/Art/Samples/TopDown/Art_info.txt` | `Art/Art_info.txt` | 원본 .meta 그대로 | 출처 글 | |
| `Assets/Audio/Samples/TopDown/Chasersgaming/Chasersgaming_info.txt` | `Audio/Chasersgaming/Chasersgaming_info.txt` | 원본 .meta 그대로 | 출처 글 | |
| `Assets/Audio/Samples/TopDown/OwlishMedia/OwlishMedia_info.txt` | `Audio/OwlishMedia/OwlishMedia_info.txt` | 원본 .meta 그대로 | 출처 글 | |
