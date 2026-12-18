# 연출: 코드 없이 인스펙터에서 쌓기

움직임, 크기, 색, 흔들림, 소리를 인스펙터에서 차례로 쌓고, 플레이를 누르지 않고 에디터에서 바로 본다.
쓰는 도구는 무료 DOTween과 그 위에 얹은 Animation Sequencer다.

## 넣은 판

| 도구 | 판 | 어디에 |
|---|---|---|
| DOTween(무료) | 1.3.030 | `Assets/Plugins/Demigiant/DOTween`. 공식 저장소 https://github.com/Demigiant/dotween 의 커밋 bfb02b05 의 `UnityTests.Unity6000.3`에서 옮겼다. 판은 편집기에서 읽은 `DOTween.Version` 값이다. 같은 커밋의 소스 `_DOTween.Assembly/DOTween/DOTween.cs:37`은 1.3.045를 적지만, 거기 든 dll은 그보다 앞서 빌드된 1.3.030이다. OpenUPM은 라이선스 문제로 이 패키지를 막아 두어 `manifest.json`으로는 받을 수 없다. |
| DOTween.Modules | 위와 같음 | `Assets/Plugins/Demigiant/DOTween/Modules/DOTween.Modules.asmdef`. DOTween Utility Panel의 Create ASMDEF가 만드는 것과 같은 내용이다. |
| Animation Sequencer(MIT) | develop 26d5395(`package.json` 판 0.5.5) | `Assets/Plugins/BrunoMikoski/AnimationSequencer`. 원본 저장소 https://github.com/brunomikoski/Animation-Sequencer 의 develop 커밋 26d5395855eff17671788a7740496d320345308f 에서 `Scripts` 폴더와 `LICENSE`를 `.meta`와 함께 바이트 그대로 옮겼다. `package.json` 판은 0.5.5이지만 v0.5.5 태그(1ed78c4c69ccf295d02098da2ae31e44a5dd16fa)보다 13커밋 뒤라, 태그에 없는 `TMP_FadeDOTweenAction.cs` 같은 파일이 더 들어 있다. `manifest.json`의 Git 줄로는 패키지는 받아졌지만 그 어셈블리가 컴파일 목록에 생기지 않았다. 원본과 다른 곳은 한 줄이다: 6000.7에서 오류(CS0619)인 `AdvancedDropdownItem.children`을 Unity 안내(UnityUpgradable)대로 `childList`로 바꿈(`Scripts/Editor/Core/DOTweenActions/DOTweenActionsAdvancedDropdown.cs:45`). 새 판으로 덮어쓸 때 원본이 아직 `children`이면 다시 바꾼다. |
| Cinemachine | 6.7.0 | `Packages/manifest.json` |

DOTween을 새 판으로 바꿀 때는 `Assets/Plugins/Demigiant/DOTween` 폴더를 새 판으로 덮어쓰고, `Modules/DOTween.Modules.asmdef`는 남긴다.
`DOTWEEN_ENABLED` 정의는 Player Settings의 Standalone, Android, WebGL에 이미 켜 두었다. Animation Sequencer의 DOTween 동작은 이 정의가 있어야 컴파일된다.
Setup 결과가 저장소에 들어 있어 따로 누를 필요가 없다. 모듈 Audio, Physics, Physics2D, Sprites, UI가 켜져 있다(`Assets/Resources/DOTweenSettings.asset`, 정의 `DOTWEEN`).
새 모듈을 켤 때는 Tools > Demigiant > DOTween Utility Panel > Setup DOTween에서 고르고 Apply한 뒤 바뀐 파일을 커밋한다.
Animation Sequencer를 새 판으로 바꿀 때는 `Assets/Plugins/BrunoMikoski/AnimationSequencer` 아래를 원본의 `Scripts`와 `LICENSE`로 덮어쓰고, 이 표의 커밋을 고친다.

## 1. 붙이기

1. 움직일 오브젝트를 고른다.
2. Add Component에서 `Animation Sequencer Controller`를 붙인다.
3. `Autoplay Mode`로 언제 틀지 고른다. 처음부터는 `Awake`, 켜질 때마다는 `OnEnable`, 버튼이나 사건에서만은 `Nothing`.

## 2. 단계 쌓기

`Animation Steps` 아래 `+`로 단계를 더한다. 단계는 위에서 아래로 차례로 돈다. `Flow Type`을 `Join`으로 두면 바로 앞 단계와 함께 돈다.

움직임, 크기, 색, 흔들림은 `Tween Target` 단계에 `Target`을 넣고 `Add Actions`로 고른다. 한 단계 안의 동작은 함께 돈다.

| 하고 싶은 것 | 고를 것 |
|---|---|
| 움직임 | `Move To Position`, UI는 `Move To Anchored Position` |
| 크기 | `Scale to Size`, 튀는 느낌은 `Punch Scale` |
| 색 | UI는 `Color Graphic`, 사라지기는 `Fade Graphic`, `Fade Canvas Group` |
| 흔들림 | `Shake Scale`, `Shake Rotation`, `Punch Position` |
| 소리 | `Invoke Callback` 단계에 `AudioSource.Play`를 건다 |
| 쉬기 | `Wait for Interval` 단계 |

단계마다 `Duration`과 `Delay`를, 동작마다 `Ease`와 `Direction`(`To`는 지금 값에서 목표로, `From`은 목표에서 지금 값으로)을 정한다.

## 3. 미리보기 막대

컴포넌트 위쪽 미리보기 막대의 재생 단추를 누르면 플레이 없이 씬 뷰에서 돈다. 진행 막대로 원하는 때를 보고, 시간 배율로 느리게 본다.
멈춤을 누르면 미리보기 전 값으로 돌아간다. 저장하기 전에 멈춤을 누른다.

## 4. 버튼이나 사건에서 틀기

- 버튼: `On Click ()`의 `+`를 누르고, 컨트롤러가 붙은 오브젝트를 끌어 놓은 뒤 `AnimationSequencerController > Play ()`를 고른다.
- 다른 UnityEvent도 같다. 되감아 틀기는 `PlayBackwards`.
- 끝난 뒤 할 일은 `On Finished Event`에 건다.

## 5. 카메라 흔들림은 Cinemachine Impulse로

카메라 흔들림은 Animation Sequencer가 아니라 Cinemachine Impulse로 건다.

1. CinemachineCamera에 `Cinemachine Impulse Listener`를 붙인다.
2. 흔들림을 낼 오브젝트에 `Cinemachine Impulse Source`를 붙이고 세기와 모양을 정한다.
3. `CinemachineImpulseSource > GenerateImpulse ()`를 `Invoke Callback` 단계나 버튼의 `On Click ()`에 건다.
