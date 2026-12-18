# 소리

소리 관리자 `BeforeJam.Core.SoundManager`(Assets/Scripts/Core/SoundManager.cs)는 씬에 두지 않는다. 플레이가 시작되면 코드가 스스로 `[SoundManager]` 물체를 만들고 `DontDestroyOnLoad`로 둔다. 그래서 씬이 바뀌어도 배경음이 이어진다.

## 배경음과 효과음을 내는 법

```csharp
using BeforeJam.Core;

SoundManager.PlayBgm(clip);   // 같은 곡이 돌고 있으면 그대로 잇고, 다른 곡이면 짧게 넘긴다
SoundManager.StopBgm();       // 짧게 줄여 멈춘다
SoundManager.PlaySfx(clip);   // 효과음을 한 번 낸다
```

- 넘기는 시간은 값 에셋의 `bgmCrossfadeSeconds`(처음 0.6초)다. DOTween으로 돌고, 시간 배율과 무관하다(일시 정지 중에도 넘어간다).
- VNMain이 열리면 관리자가 값 에셋의 `vnDefaultBgm`을 튼다. 퍼즐 씬이 Additive로 열릴 때는 `PuzzleCommand`가 도전 횟수에 맞는 퍼즐 곡으로 넘기고(곡이 비면 그대로 잇는다), 닫힌 뒤 기본 배경음으로 돌아간다(docs/vn.md '퍼즐 부르기'). VNMain이 다시 열려도 같은 곡이면 잇는다.
- 씬 이름은 값 에셋의 `vnSceneName`(처음 VNMain)이다.

## 값 에셋

`Assets/Resources/Audio/SoundConfig.asset`(`SoundConfig`)에서 읽는다. 칸: 믹서, 넘기는 시간, VNMain 씬 이름, VNMain 기본 배경음, 막대 보기 효과음, 사인파 보기 소리를 만들지, 처음 볼륨 셋(전체 1, 배경음 0.7, 효과음 0.8), 볼륨 0일 때의 dB(-80).

## 소리 크기 막대

- F2로 소리 설정 창(`SoundSettingsPanel`)을 열고 닫는다. 코드로 만드는 창이고(1920x1080 기준, TMP, Galmuri11 글꼴, 없으면 TMP 기본 글꼴), 막대가 셋이다: 전체, 배경음, 효과음.
- 볼륨은 0~1이다. 믹서가 있으면 dB로 바꿔 넣고(0은 -80 dB, 1은 0 dB), 없으면 AudioSource 볼륨으로 곱한다. 값은 PlayerPrefs(`sound.volume.Master`, `sound.volume.Bgm`, `sound.volume.Sfx`)에 적고, 창을 닫거나 게임을 끌 때 디스크에 쓴다. 켤 때 읽는다.
- 코드에서는 `SoundManager.GetVolume(SoundChannel.Bgm)`, `SoundManager.SetVolume(SoundChannel.Bgm, 0.5f)`.
- 장면에 EventSystem이 없으면 창이 열릴 때만 자기 EventSystem을 만들고 닫을 때 지운다.

### 일시 정지 메뉴에 붙이는 법

일시 정지 메뉴의 "소리" 단추에서 `SoundSettingsPanel.Open()`을 부른다. 닫기는 `SoundSettingsPanel.Close()`, 열림 여부는 `SoundSettingsPanel.IsOpen`이다. 창은 정렬 순서 500의 Overlay 캔버스라 메뉴 위에 뜬다. 메뉴 쪽 코드만 이 한 줄을 부르면 되고, 씬이나 프리팹을 고칠 일은 없다.

## 믹서 자리

- 자리: `Assets/Resources/Audio/GameMixer.mixer`. 지금은 없다. AudioMixer 에셋을 코드로 만드는 공개 기능이 Unity에 없어서, 믹서 없이 AudioSource 볼륨으로 전체, 배경음, 효과음을 나눈다.
- 믹서를 쓰려면 편집기에서 위 자리에 Audio Mixer를 만들고, Master 아래 `BGM`, `SFX` 그룹을 두고, 세 그룹의 Volume을 노출해 이름을 `MasterVolume`, `BGMVolume`, `SFXVolume`으로 바꾼다. 코드는 고치지 않는다: 관리자가 켤 때 그 믹서를 찾아 배경음은 BGM 그룹으로, 효과음은 SFX 그룹으로 내고, 막대 값을 dB로 넣는다. 값 에셋의 `mixer` 칸에 다른 믹서를 넣어도 된다.

## 소리 파일 출처

- VNMain 기본 배경음(`vnDefaultBgm`)은 `Assets/Audio/Stage/VN/bgmCalmPiano.ogg`다. 메뉴 단추 소리(`uiClickSfx`)는 대본 선택지 소리(`VnSoundSettings`의 choice)와 같은 파일이고, 메인화면·일시 정지·설정 닫기·게임 오버 단추를 누를 때(메인화면은 Enter와 Space도) `SoundManager.PlayUiClick()`으로 난다(2026-12-19 사용자 요청). 막대 보기 효과음(`previewSfx`)은 비어 있어 코드로 만든 0.12초 삑 소리(`ToneClips`)가 난다. 칸이 비면 배경음도 코드로 만든 4초짜리 여덟 음 고리가 대신 난다.
- 진짜 곡과 효과음은 현장에서 넣는다. 넣을 때는 CC0이나 쓸 수 있는 허가의 파일만 쓰고, 출처(주소, 지은이, 허가)를 `docs/third-party.md`에 적은 뒤, 값 에셋의 `vnDefaultBgm`, `previewSfx` 칸에 끌어 넣는다.
