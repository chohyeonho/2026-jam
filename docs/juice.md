# 연출 (juice)

코드 없이 인스펙터에서 움직임, 크기, 색, 흔들림, 소리를 차례로 쌓고, 플레이를 누르지 않고 에디터에서 바로 미리 본다.
쓰는 도구는 둘이다.

- [DOTween](https://dotween.demigiant.com/) 무료판: 트윈 엔진. OpenUPM의 `com.demigiant.dotween`으로 들어온다.
- [Animation Sequencer](https://github.com/brunomikoski/Animation-Sequencer): DOTween 트윈을 인스펙터에서 단계로 쌓는 컴포넌트. MIT.

둘 다 `Packages/manifest.json`에 들어 있으니 따로 설치할 것은 없다.

## 1. 붙이기

1. 연출할 오브젝트(또는 그 부모)를 고른다.
2. Add Component에서 `Animation Sequencer`를 붙인다.

## 2. 단계 쌓기

`Animation Steps` 아래 <kbd>+</kbd>로 단계를 더한다. 단계는 위에서 아래로 차례로 돈다. 단계마다 Flow Type을 `Join`으로 두면 바로 위 단계와 함께 돈다.

| 하고 싶은 것 | 단계 | 동작 (Add Actions) |
| --- | --- | --- |
| 움직임 | Tween Target | DOMove, UI면 DOAnchoredPosition, 회전은 DORotate |
| 크기 | Tween Target | DOScale |
| 색 | Tween Target | Color Graphic (UI Image, Text), 투명도는 DOFade |
| 흔들림 | Tween Target | DOShake (Position, Rotation, Scale), 툭 치기는 DOPunch |
| 소리 | Invoke Callback | 칸에 AudioSource를 끌어 넣고 `AudioSource.Play` 또는 `PlayOneShot` |

Tween Target 단계는 대상(Target)을 고른 뒤 <kbd>Add Actions</kbd>로 동작을 하나 이상 더한다. 시간(Duration), 늦춤(Delay), 곡선(Ease)은 단계와 동작마다 인스펙터에서 바꾼다.

SpriteRenderer의 색은 기본 동작에 없다. Invoke Callback 단계로 색을 바꾸는 메서드를 부르거나, UI Image로 만든다.

## 3. 플레이 없이 미리 보기

Animation Sequencer 인스펙터 위쪽의 미리보기 막대에서 재생을 누르면 에디터에서 바로 돈다. 막대로 앞뒤로 훑을 수도 있다. 미리보기가 끝나면 값은 처음으로 돌아간다.

## 4. 틀기

- 버튼: Button의 `OnClick ()`에 <kbd>+</kbd>, Animation Sequencer가 붙은 오브젝트를 끌어 넣고 `AnimationSequencerController.Play`를 고른다.
- 다른 UnityEvent도 같다: 이벤트 칸에 끌어 넣고 `Play`.
- Autoplay Mode는 처음에 Awake라 씬이 켜지면 저절로 돈다. 버튼이나 이벤트로만 틀려면 Nothing으로 바꾼다. 켜질 때마다 틀려면 OnEnable.
- 코드에서는 `animationSequencer.Play();`

## 5. 카메라 흔들림

카메라는 Animation Sequencer의 DOShake로 흔들지 않는다. Cinemachine 카메라가 위치를 덮어쓰기 때문이다. Cinemachine Impulse를 쓴다.

1. Cinemachine 카메라에 `Cinemachine Impulse Listener`를 붙인다.
2. 흔들림을 낼 오브젝트에 `Cinemachine Impulse Source`를 붙이고 세기와 모양을 고른다.
3. Animation Sequencer의 Invoke Callback 단계에 그 Impulse Source를 끌어 넣고 `GenerateImpulse`를 고른다.

## 문제가 나면

- `No DOTween found, animation sequencer will be disabled` 경고나 `'CanvasGroup' does not contain a definition for 'DOFade'` 같은 오류: DOTween 모듈 어셈블리 `DOTween.Modules`를 찾지 못한 것이다. 패키지를 다시 받으려면 Package Manager에서 DOTween을 다시 들이거나 Library 폴더를 지운다.
