# 외부 코드와 에셋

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
