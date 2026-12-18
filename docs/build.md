# 잼 마감 때 Windows 빌드 만들어 내기

Unity 6000.7.0f1, Windows 64비트 기준이다.

## 1. 빌드 목록

File > Build Profiles > Scene List(`ProjectSettings/EditorBuildSettings.asset`)에 아래 씬이 켜져 있어야 한다.

| 번호 | 씬 |
| --- | --- |
| 0 | `Assets/Scenes/VN/VNMain.unity` (게임이 여기서 시작한다) |
| 1 | `Assets/Scenes/VN/PuzzleStub.unity` |
| 2 | `Assets/Scenes/HairyBallSandbox.unity` (`<<puzzle 1>>`이 여는 털난 공) |
| 3 | `Assets/Scenes/Alice/VisualNovelAlice.unity` |

- VNMain이 0번이어야 한다. Esc 메뉴의 '처음으로'도 0번 씬을 연다.
- `DoNotBuild`로 옮긴 옛 Title, Game, Result는 넣지 않는다.
- ScreenFade, PauseMenu, SoundManager는 실행 때 코드가 만든다. 씬에 따로 넣을 것은 없다.

## 2. 빌드

1. File > Build Profiles를 연다.
2. 왼쪽 Platforms에서 Windows를 고르고, 지금 쓰는 프로필이 아니면 Switch Platform을 누른다.
3. Architecture를 Intel 64-bit로 둔다. Development Build는 끈다.
4. Build를 누르고, 저장소 밖의 빈 폴더(예: `C:\Users\<나>\Desktop\BeforeJam_build`)를 고르고, 이름을 `BeforeJam`으로 한다.
   - 빌드 폴더를 저장소 안에 두지 않는다. 빌드 파일은 커밋하지 않는다.

## 3. zip으로 묶기

빌드 폴더에 `BeforeJam.exe`, `BeforeJam_Data`, `UnityPlayer.dll`, `UnityCrashHandler64.exe`, `MonoBleedingEdge`, `D3D12`, 여러 dll이 생긴다. exe 하나로는 돌지 않으니 폴더 안의 것을 함께 묶는다.

- 이름이 `_DoNotShip`이나 `_ButDontShipItWithYourGame`으로 끝나는 폴더(`BeforeJam_BurstDebugInformation_DoNotShip`, `BeforeJam_BackUpThisFolder_ButDontShipItWithYourGame`)는 디버그용이니 빼고 묶는다.
- 탐색기: 빌드 폴더에서 그 폴더만 빼고 모두 고른 뒤 오른쪽 클릭 > 압축 대상 > ZIP 파일.
- PowerShell:

```powershell
cd C:\Users\<나>\Desktop\BeforeJam_build
Get-ChildItem -Exclude *_DoNotShip, *_ButDontShipItWithYourGame | Compress-Archive -DestinationPath ..\BeforeJam_win64.zip -Force
```

## 4. 내기 전 실행 확인

zip을 새 폴더에 풀어 `BeforeJam.exe`를 띄우고 아래를 본다.

1. VNMain의 대사가 뜬다.
2. 대사를 넘겨 `<<puzzle 1>>`에 닿으면 화면이 어두워졌다 밝아지며 털난 공이 열린다.
3. 털난 공을 끝내면 VN으로 돌아와 대사가 이어진다.
4. Esc로 메뉴가 뜨고, '계속'으로 돌아오고, '처음으로'로 VNMain이 다시 열린다.

## 5. 이번에 잰 값

2026-12-18, develop 3300126, 편집기 스크립트로 같은 설정(씬 넷, 개발 빌드 아님)으로 빌드했다.

- 빌드 시간: 1분 56초(115.8초). 오류 0, 경고 16.
- 빌드 폴더: 131,904,153바이트(약 126 MB), 파일 229개. 디버그용 폴더도 든 값이다.
- `-batchmode -nographics`로 띄우면 VNMain까지 뜨고 25초 동안 꺼지지 않았다. 다만 키보드가 없는 그 모드에서는 Yarn의 `LineAdvancerInput.KeyCodes.Update`가 매 프레임 NullReferenceException을 낸다(로그가 25초에 130만 줄). 화면과 키보드가 있는 실행에서 같은 줄이 나오는지는 4의 확인 때 `%USERPROFILE%\AppData\LocalLow\<회사>\<제품>\Player.log`에서 본다.

## 6. 웹

웹(WebGL) 배포는 잼 현장에서 한다.
