# 샘플

## 픽셀 효과

장르와 따로 둔 FX 쇼케이스다. 잼 주제가 나오면 장르에 맞는 효과를 여기서 골라 붙인다. 출처와 라이선스는 [third-party.md](third-party.md)에 있다.

### 여는 법

- 씬: `Assets/Scenes/Samples/PixelFxShowcase.unity` (2단계에서 만든다).
- Play를 누르고 Tab으로 장르(횡스크롤, 탑다운, 비주얼노벨)를 바꾸고, 1~4로 그 장르의 효과를 재생한다. Space는 마지막 효과를 다시, H는 히트스톱을 켜고 끈다.
- 코드: `Assets/Scripts/Core/Effects/` 의 PixelFxPlayer(재생), PixelFxAsset(효과 하나의 프레임과 맞는 순간), PixelFxSettings(기본값 에셋, `Assets/ScriptableObjects/Effects/PixelFxSettings.asset`).

### 효과를 더 가져오는 법

1. 원본을 받는다: nst clone https://github.com/BaronCyrus/PixelEffects 로 Home의 tmp/clones/PixelEffects 에 둔다.
2. 원본 `Packages/com.baroncyrus.pixelfx/Effects/<category>/<name>.png` 와 그 `.meta` 를 함께 `Assets/Art/Core/Effects/<장르>/` 로 옮긴다. `.meta` 를 그대로 옮겨야 PPU 16, Point 필터, 프레임 슬라이스, GUID가 지켜진다.
3. 원본 `<name>.asset` 은 원본 스크립트를 가리키므로 옮기지 않는다. 우리 PixelFxAsset을 새로 만들고(Create > Jam > Effects > Pixel Fx Asset) 원본 .asset의 frames 순서, frameRate, loop, size, origin, hits 값을 옮겨 적는다. material은 `Assets/Art/Core/Effects/Shaders/PixelFxSprite.mat` 이다.
4. 효과 목록 전체(원본 PixelFxLibrary)를 실행 중에 잡지 않는다. 모든 텍스처가 빌드에 실린다. 쓰는 효과의 에셋만 잡는다.
5. third-party.md 효과 목록에 한 줄 더한다.

### 장르 씬에 붙이는 법

1. `Assets/Prefabs/Effects/<장르>/` 의 효과 프리팹을 캐릭터의 앵커(Hit, Feet, Overhead) 아래 넣거나, 코드에서 그 자리에 둔다.
2. 프리팹의 PixelFxPlayer는 Play On Enable이 꺼져 있다. 맞는 때에 `Play()` 를 부른다. 다른 효과는 `Play(asset)`.
3. Sorting Layer: 바닥 효과는 FX_Back, 나머지는 FX_Front. 순서는 Background, FX_Back, Characters, FX_Front, Foreground.
4. Pixel Perfect Camera는 두지 않는다(현호님 결정). 스프라이트는 PPU 16, Point 필터로 둔다.

### OnHit에 잇는 자리

- 맞는 순간은 둘로 나온다: 인스펙터의 UnityEvent `OnHit`(PixelFxHit을 넘긴다)와 C# event `Hit`(플레이어와 PixelFxHit). 같은 때에 함께 난다.
- Impulse: 프리팹의 OnHit에 같은 오브젝트의 CinemachineImpulseSource.GenerateImpulse가 이어져 있다. 카메라 쪽 CinemachineImpulseListener가 받는다. 세기를 맞는 순간마다 바꾸려면 C# `Hit` 에서 `hit.amplitude` 로 GenerateImpulse(Vector3)를 부른다.
- Animation Sequencer: 아직 develop에 없다. 들어오면 OnHit에 시퀀서의 Play를 잇는다(맞은 캐릭터의 깜박임, 밀려남은 hit.push로).
