# 제삼자 자산

이 저장소에 들인 남의 자산과 그 출처, 판, 라이선스를 적는다.

## Yarn Spinner

- 패키지: `dev.yarnspinner.unity` 3.3.2, 태그 `v3.3.2` (`Packages/manifest.json`에서 `https://github.com/YarnSpinnerTool/YarnSpinner-Unity.git#v3.3.2`로 받는다)
- 주소: https://github.com/YarnSpinnerTool/YarnSpinner-Unity
- 라이선스: MIT License, Copyright (c) 2025 Yarn Spinner Pty. Ltd.
- 쓰는 곳: [비주얼노벨 샘플](samples.md#비주얼노벨)의 대사와 공식 Dialogue System 프리팹(`Prefabs/Dialogue System.prefab`의 Line Presenter, Options Presenter). 패키지 안은 고치지 않는다.

## raster-game-skill

- 주소: https://github.com/hyun2xyz/raster-game-skill
- 커밋: `be07fc8e0475634a31b303401facd0dfa9280a9c` (main)
- 라이선스: MIT License, Copyright (c) 2026 hyun2xyz (전문은 아래)
- 쓰는 곳 (비주얼노벨): 코드나 글을 옮겨 오지 않았다. `AGENTS.md`의 Twine scene pacing, Live Twine edits 절과 `docs/twine-workflow.md`, `docs/twine-live.md`의 작업 방식(장면마다 고정 번호와 `scene-001` 태그, 지운 번호는 비워 둠, 한 장면을 끝내고 플레이한 뒤 다음 장면, 번호로 말해 고치고 다시 플레이, 바꿀 것마다 고칠 자리 표)을 [비주얼노벨 샘플](samples.md#비주얼노벨)의 Yarn 대본에 맞게 옮겨 적었다.
- 가져온 것 (렌더러): `src/renderers.js`의 세 렌더러(디더, 픽셀, 클레이 아스키)의 방식과 값. 표(BAYER, INKS, PIXEL_PALETTE, CLAY_COLORS, GLYPHS)와 셈을 URP 풀스크린 셰이더로 한 줄씩 옮겼다.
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

## Kenney RPG Audio (문 소리, 발소리)

- 주소: https://kenney.nl/assets/rpg-audio
- 받은 파일: `kenney_rpg-audio.zip`, 964,837바이트, SHA-256 6dbeaf8544da958d8f2adcb4a4a4b76c1ade34a05f8ab9edccd327da7375f38b
- 받은 날: 2026-12-18
- 지은이: Kenney Vleugels (Kenney.nl)
- 라이선스: CC0 1.0 (http://creativecommons.org/publicdomain/zero/1.0/). 팩의 `License.txt`에 적혀 있다. 출처 표기는 의무가 아니다.
- 우리 파일: `Assets/Audio/Stage/VN/doorOpen_1.ogg`, `footstep00.ogg`, `footstep01.ogg`, `footstep03.ogg`, `footstep07.ogg`. 팩의 `Audio/` 아래 같은 이름 파일을 그대로 옮겼다. 문 소리는 doorOpen_1과 doorOpen_2를 들어 보고 사용자가 골랐다. 발소리는 열 개 가운데 RMS 최대값이 -15~-11 dB로 비슷한 넷을 골랐다. 남은 태그는 트랙 번호와 그 번호를 쓴 제목뿐이다. 다시 담으면 풀어 낸 소리가 달라져 떼지 않았다.
- 쓰는 곳: VN의 `<<move>>` 문 소리와 발소리(`VnMoveSettings`).

## Kenney Casino Audio (선택지 소리)

- 주소: https://kenney.nl/assets/casino-audio
- 받은 파일: `casino-audio.zip`(사이트가 준 받기 링크로 받아 이름을 붙였다), 876,839바이트, SHA-256 f36250766ac5bc378c13708ddf12a23a8e54a3251f8d482c7536e51b5dbafa18
- 받은 날: 2026-12-19
- 지은이: Kenney Vleugels (Kenney.nl)
- 라이선스: CC0 1.0 (http://creativecommons.org/publicdomain/zero/1.0/). 팩의 `License.txt`에 적혀 있다. 출처 표기는 의무가 아니다.
- 우리 파일: `Assets/Audio/Stage/VN/choiceCard.ogg`. 팩의 `Audio/card-place-2.ogg`(8,046바이트)를 ffmpeg 8.1.1로 1.3dB 키워 다시 담았다. 더 키우면 피크가 0dB을 넘는다. 제목 태그는 담을 때 뗐다(`-map_metadata -1`). 0.46초, 피크 -0.9dB. Kenney Interface Sounds의 전자음 후보는 사용자가 「전자음같아」라 하여 빼고, 물건 소리 후보 가운데 사용자가 고른 둘(card-place-2, card-place-3)에서 짧은 쪽을 골랐다.
- 쓰는 곳: VN `Start`의 두 선택지 아래 `<<sfx choice>>`(`VnSoundSettings`).

## Freesound 전화 소리 (연결음, 펑 소리)

둘 다 2026-12-19 Freesound에서 받았다. 라이선스는 CC0 1.0(http://creativecommons.org/publicdomain/zero/1.0/)이고 출처 표기는 의무가 아니다. 쓰는 곳은 VN 엔딩의 `<<sfx ringback>>`, `<<sfx explosion>>`(`VnSoundSettings`)이다. 가공은 ffmpeg 8.1.1로 했고, 태그는 담을 때 모두 뗐다(`-map_metadata -1`). 아래에 적은 크기를 지키려고 Unity 가져오기 설정의 Normalize는 껐다.

- 연결음 `Assets/Audio/Stage/VN/phoneRingback.ogg`
  - 원본: 「cell_phone_tone_ringback_3_times.wav」, 지은이 daboy291, https://freesound.org/people/daboy291/sounds/138042/
  - 받은 파일: `138042__daboy291__cell_phone_tone_ringback_3_times.wav`, 5,592,842바이트, SHA-256 7eeb2972dd7c9194637bee6839f4b2b6083039b54ad66e9bc2469499aca89f30
  - 가공: 2초 울리고 4초 쉬는 원본에서 0~3.5초와 6.0~8.3초를 이어 두 번 울리게 하고, 모노로 합치고, 잡음을 줄이고(`afftdn=nf=-45`), 끝 0.3초를 줄이고, 12.7 dB 키웠다. 5.8초, -20.0 LUFS.
- 펑 소리 `Assets/Audio/Stage/VN/phoneExplosion.ogg`
  - 원본: 「Distant Explosion」, 지은이 Mr_KeybOred, https://freesound.org/people/Mr_KeybOred/sounds/372086/ (지은이는 설명에 출처 표기를 바란다고 적었다)
  - 받은 파일: `372086__mr_keybored__distant-explosion.wav`, 773,036바이트, SHA-256 a5ee35f2c29f86ceea70c2b51c713923fd79bb338476104b26140ae862a6ed7b
  - 가공: 전화 너머로 들리게, 모노로 합치고 300~3400 Hz만 남기고(`highpass`, `lowpass`), 거칠게 하고(`acrusher=bits=10:mode=log:aa=1:mix=0.25`), 18.5 dB 키워 0.7로 눌렀고(`alimiter`), 끝 0.45초를 줄였다. 4.4초, -16.9 LUFS.

## Freesound 포털 소리

2026-12-19 Freesound에서 받았다. 라이선스는 CC0 1.0(http://creativecommons.org/publicdomain/zero/1.0/)이고 출처 표기는 의무가 아니다. 쓰는 곳은 VN 1층 퍼즐 뒤 고양이 포털 그림의 `<<sfx portal>>`(`VnSoundSettings`)이다.

- 포털 소리 `Assets/Audio/Stage/VN/portalOpen.mp3`
  - 원본: 「teleport.mp3」, 지은이 outroelison, https://freesound.org/people/outroelison/sounds/150950/
  - 받은 파일: `150950__outroelison__teleport.mp3`, 20,479바이트, SHA-256 532d520fc26b2ca625766c10092e57b5e9fbe7fe198ddc38b85ac2d1f5594d58
  - 가공하지 않고 이름만 바꿔 옮겼다. ID3 태그는 처음부터 없었다. 1.2초, 스테레오, -16.0 LUFS. Unity 가져오기 설정의 Normalize는 전화 소리와 같이 껐다.

## Freesound 빗질 소리

2026-12-19 Freesound에서 받았다. 라이선스는 CC0 1.0(http://creativecommons.org/publicdomain/zero/1.0/)이고 출처 표기는 의무가 아니다. 쓰는 곳은 털난 공 퍼즐의 빗질 소리(`CombSound`, `CombSoundSettings`)다.

- 빗질 소리 `Assets/Audio/Stage/HairyBall/combBrush.ogg`
  - 원본: 「hair brush」, 지은이 sangtao, https://freesound.org/people/sangtao/sounds/189677/
  - 받은 파일: `189677__sangtao__hair-brush.wav`, 755,760바이트, SHA-256 2c591faa04c679ab05a1fc288c55ba9d5275df1b14f41362835aa2be09c51e50
  - 가공: ffmpeg 8.1.1로 되풀이해 틀기 좋게 앞뒤 조용한 데를 잘라 0.2~4.15초만 남기고, 이음새가 튀지 않게 앞뒤 0.03초를 페이드하고, 8.0 dB 키웠다. 태그는 담을 때 모두 뗐다(`-map_metadata -1`). 3.95초, 스테레오, -20.0 LUFS. Unity 가져오기 설정의 Normalize는 전화 소리와 같이 껐다.

## Freesound VN 배경음

2026-12-19 Freesound에서 받았다. 라이선스는 CC0 1.0(http://creativecommons.org/publicdomain/zero/1.0/)이고 출처 표기는 의무가 아니다. 쓰는 곳은 VNMain 기본 배경음(`SoundConfig`의 `vnDefaultBgm`)이다.

- 배경음 `Assets/Audio/Stage/VN/bgmCalmPiano.ogg`
  - 원본: 「Calming Piano Loop 60bpm」, 지은이 Seth_Makes_Sounds, https://freesound.org/people/Seth_Makes_Sounds/sounds/679738/
  - 받은 파일: `679738__seth_makes_sounds__calming-piano-loop-60bpm.wav`, 28,842,136바이트, SHA-256 058d0598db304744663b60cb1495b98387d3401cd33a70158b1e17990aee0b97
  - 가공: 원본은 48초 악절을 두 번 치고 96초에 첫 화음을 한 번 더 친 뒤 11초 동안 잦아든다. 96초 지점이 0초와 같은 소리라(1초 구간 상관 0.991) 0~96초(4,233,600샘플)만 남겨 되풀이할 때 이음새가 없게 했고, 6 dB 줄였다. ffmpeg 8.1.1로 했고 태그는 담을 때 모두 뗐다(`-map_metadata -1`). 96.0초, 스테레오, -18.0 LUFS. Unity 가져오기 설정은 Normalize를 끄고 Streaming으로 읽는다.

## Freesound 게임 오버 소리

2026-12-19 Freesound에서 받았다. 라이선스는 CC0 1.0(http://creativecommons.org/publicdomain/zero/1.0/)이고 출처 표기는 의무가 아니다. 쓰는 곳은 VN `LoseLife`의 `<<sfx gameover>>`(`VnSoundSettings`)이다.

- 게임 오버 소리 `Assets/Audio/Stage/VN/gameOverPiano.ogg`
  - 원본: 「Piano Song Loop #6 Game Over by KLEBER KGF」, 지은이 Kleber_KGF, https://freesound.org/people/Kleber_KGF/sounds/360295/ (지은이는 설명에 'Kleber KGF'로 출처 표기를 바란다고 적었다)
  - 받은 파일: `360295__kleber_kgf__piano-song-loop-6-game-over-by-kleber-kgf.wav`, 1,489,696바이트, SHA-256 db05beb5c0f2bd1019455fc4857a5220231185181c377a4bc542c3ae495bc4d8
  - 가공: ffmpeg 8.1.1로 7.0초 뒤 조용해진 끝을 잘라 7.6초만 남기고 끝 0.3초를 페이드했다. 크기는 바꾸지 않았다. 태그는 담을 때 모두 뗐다(`-map_metadata -1`). 7.6초, 스테레오, -18.6 LUFS. Unity 가져오기 설정의 Normalize는 전화 소리와 같이 껐다.

## Freesound 고양이 소리

2026-12-19 Freesound에서 받았다. 라이선스는 CC0 1.0(http://creativecommons.org/publicdomain/zero/1.0/)이고 출처 표기는 의무가 아니다. 쓰는 곳은 VN `Floor2`의 `<<sfx cat>>`(`VnSoundSettings`)이다.

- 고양이 울음 `Assets/Audio/Stage/VN/catMeow.ogg`
  - 원본: 「cat meow」, 지은이 tuberatanka, https://freesound.org/people/tuberatanka/sounds/110011/
  - 받은 파일: `110011__tuberatanka__cat-meow.wav`, 272,496바이트, SHA-256 56156f06313e1e5fb834a68313d668f3b7282ae137e9d8770c75b18619517e39
  - 가공: ffmpeg 8.1.1로 -10.5dB 줄이고 앞 0.005초, 끝 0.034초를 페이드했다. 길이는 그대로다. 태그는 담을 때 모두 뗐다(`-map_metadata -1`). 1.5초, 스테레오, -16.0 LUFS. Unity 가져오기 설정의 Normalize는 전화 소리와 같이 껐다.

## VN 임시 배경과 엔딩

- `Assets/Art/Stage/VN/Bg_Floor1Sketch.png`: 팀 에셋 담당이 그린 1층 시안 스케치. 2026-12-18 카카오톡으로 받은 그대로이고 2048x1633이다. 아래 채색판의 밑그림이고, 배경 목록에서는 쓰지 않는다.
- `Assets/Art/Stage/VN/Bg_Floor1.png`: 1층 배경(`floor1`). 위 1층 스케치를 AI 서비스로 채색한 판이다. 어느 서비스인지는 아직 확인하지 못했다. 2026-12-19 카카오톡으로 받은 그대로이고 1402x1122이며, PNG에 글 태그는 없다.
- `Assets/Art/Stage/VN/Bg_OpeningSketch.jpg`: 팀 에셋 담당이 그린 오프닝(첫 장면) 시안 스케치. 2026-12-19 카카오톡으로 받은 「2026 오프닝 화면.jpg」 그대로이고 7768x6195다. 간판에 실제 백화점 이름(La Samaritaine)이 적혀 있다. 아래 오프닝 배경의 밑그림이고, 배경 목록에서는 쓰지 않는다.
- `Assets/Art/Stage/VN/Bg_Opening.png`: 오프닝 배경(`opening`). 위 스케치를 바탕으로 AI 서비스로 만든 그림이다. 어느 서비스인지는 아직 확인하지 못했다. 2026-12-19 카카오톡으로 받은 「KakaoTalk_20261219_042722076.png」 그대로이고 1672x941이며, PNG에 글 태그는 없다. 가게 앞면 전체와 고양이 인형 진열창이 보이는 판이다. 간판에 「DE LA SAMARITAINE」이 적혀 있다.
- `Assets/Art/Stage/VN/End_MainSketch.jpg`: 팀 에셋 담당이 그린 엔딩 시안 스케치. 2026-12-19 카카오톡으로 받은 「2026 엔딩 화면.jpg」 그대로이고 7768x6195다. 아래 엔딩 그림의 밑그림이고, 엔딩 목록에서는 쓰지 않는다.
- `Assets/Art/Stage/VN/End_Main.png`: 엔딩 그림(엔딩 목록의 `main`). 위 스케치를 바탕으로 AI 서비스로 만든 그림이고, 왼쪽 위에 「END...」 글자가 있다. 어느 서비스인지는 아직 확인하지 못했다. 2026-12-19 카카오톡으로 받은 그대로이고 1402x1122이며, PNG에 글 태그는 없다.
- `Assets/Art/Stage/VN/End_GameOverSketch.jpg`: 팀 에셋 담당이 그린 게임 오버 시안 스케치. 2026-12-19 카카오톡으로 받은 「2026 게임오버 화면.jpg」 그대로이고 7768x6195다. 아래 게임 오버 그림의 밑그림이고, 엔딩 목록에서는 쓰지 않는다.
- `Assets/Art/Stage/VN/End_GameOver.png`: 게임 오버 그림(엔딩 목록의 `gameover`). 위 스케치를 바탕으로 AI 서비스로 만든 전체화면 그림이다. 어느 서비스인지는 아직 확인하지 못했다. 2026-12-19 카카오톡으로 받은 그대로이고 1672x941이며, PNG에 글 태그는 없다.
- `Assets/Art/Stage/VN/Bg_Floor2Temp.png`: Claude가 ffmpeg로 만든 1920x1080 단색(#5a7d9a). 2층에서 배경이 바뀌는지 보려고 둔 자리 채움이다.
- 시안 그림이 오면 VNMain의 VisualNovelStage 배경 목록에서 그림을 바꾼다.

## 털공 고양이 모델

- Assets/Art/Models/HairyCat/: 현호님이 Tripo3D로 생성하고 부분으로 나눔(2026-12-18). 파트마다 Blender 5.1 Decimate로 줄여 합쳐 16996면, 텍스처는 2048 이하.

## Freesound 꼬리 소리

2026-12-19 Freesound에서 받았다. 라이선스는 CC0 1.0(http://creativecommons.org/publicdomain/zero/1.0/)이고 출처 표기는 의무가 아니다. 소리마다 그 페이지에서 라이선스를 확인했다. 쓰는 곳은 털난 공 퍼즐의 정리 끝과 꼬리 소리(`TailSounds`, `TailSoundSettings`)다. 원본 파일이 아니라 소리 페이지의 미리듣기(HQ mp3)를 받았다. 가공은 ffmpeg 8.1.1로 평균 크기를 -20 dB에 맞추는 만큼 키우고 Ogg Vorbis(품질 6)로 다시 담았으며, 태그는 담을 때 모두 뗐다(`-map_metadata -1`). Unity 가져오기 설정의 Normalize는 빗질 소리와 같이 껐다.

- 클리어 소리 `Assets/Audio/Stage/HairyBall/tailClear.ogg`
  - 원본: 「Congrats」, 지은이 Fupicat, https://freesound.org/people/Fupicat/sounds/607207/
  - 받은 파일: `607207_7724198-hq.mp3`(미리듣기), 32,592바이트, SHA-256 8539f4e456ae0d51b0e7e6badf6ee16c1d24523011b7f5283248a09d1fb1474c
  - 가공: 5.5 dB 키움.
- 꼬리가 다 자란 소리 `Assets/Audio/Stage/HairyBall/tailPop.ogg`
  - 원본: 「Pop Sound」, 지은이 ConarB13, https://freesound.org/people/ConarB13/sounds/401542/
  - 받은 파일: `401542_2331641-hq.mp3`(미리듣기), 7,540바이트, SHA-256 5b4a3031388c6c74b3699f072dbb2fe8c89e86b51a1dc35b561d3585d5116a73
  - 가공: 3.7 dB 키움.
- 꼬리 당기는 소리 `Assets/Audio/Stage/HairyBall/tailStretch.ogg`
  - 원본: 「Stretch - Short」, 지은이 NearTheAtmoshphere, https://freesound.org/people/NearTheAtmoshphere/sounds/676988/
  - 받은 파일: `676988_2578040-hq.mp3`(미리듣기), 35,136바이트, SHA-256 e7dbbbbabfc5f412f243154c8c94ed06c79197ba9213259dececbc6a35677803
  - 가공: 5.4 dB 키움.
- 꼬리가 뽑히는 소리 `Assets/Audio/Stage/HairyBall/tailPullOut.ogg`
  - 원본: 「S24-24 Comedy cartoon cork pop.wav」, 지은이 craigsmith, https://freesound.org/people/craigsmith/sounds/676000/
  - 받은 파일: `676000_2524442-hq.mp3`(미리듣기), 27,744바이트, SHA-256 e5c59577d00fcd31046657af55b95e02e057e7876fc4974ceeb7d7b0f5168069
  - 가공: 4.1 dB 키움.
- 남은 시간 경고의 째깍과 똑딱 `Assets/Audio/Stage/HairyBall/timeWarnTick.ogg`, `timeWarnTock.ogg` (쓰는 곳: `PlayerHealth`, `TimeWarnSoundSettings`)
  - 원본: 「Tick Tock Clock 01」, 지은이 aglinder, https://freesound.org/people/aglinder/sounds/265577/
  - 받은 파일: `265577_1042839-hq.mp3`(미리듣기), 49,344바이트, SHA-256 65525ef0714cf2aceeabd63240b22495de6e45c9a98905dcb55cc66a9d4d4ab6
  - 가공: 2초짜리 째깍-똑딱 두 번 가운데 첫 째깍(0~0.40초)과 첫 똑딱(0.46~0.86초)을 잘라, 끝 0.1초를 줄여 끄고 가장 큰 소리가 -6 dB가 되게 키웠다(째깍 33.4 dB, 똑딱 41.7 dB).

## Freesound 첫 장면 배경음

2026-12-19 Freesound에서 받았다. 라이선스는 CC0 1.0이고 페이지에서 확인했다. 쓰는 곳은 VN 씬이 열릴 때(메인화면과 백화점에 들어가기 전 첫 장면) 트는 곡 `SoundConfig.vnOpeningBgm`이다. 원본 파일이 아니라 미리듣기(HQ mp3)를 받았다.

- `Assets/Audio/Stage/VN/bgmOpening.ogg`
  - 원본: 「Normal Melody 1」, 지은이 MirMaximus, https://freesound.org/people/MirMaximus/sounds/865575/
  - 받은 파일: `865575_19091374-hq.mp3`(미리듣기), 606,816바이트, SHA-256 6f5fbf40371d265300f7fb284d8989f08ccc6116932cb56d67b4cbfac025a631
  - 가공(ffmpeg 8.1.1): 120 BPM 12마디(24초)를 고리로 잘랐다. 0.05초(인코더 앞 빈칸)부터 24초를 남기고, 24.05초 뒤 끝의 울림을 고리 앞머리에 겹쳐 이음매에서 끊기지 않게 했다. 크기는 지금 배경음 `bgmCalmPiano.ogg`와 같은 -18 LUFS로 6 dB 줄였다. Ogg Vorbis(품질 6)로 담고 태그를 뗐다. 가져오기 설정은 `bgmCalmPiano.ogg.meta`를 따랐다.

## Freesound 퍼즐 배경음

2026-12-19 Freesound에서 받았다. 라이선스는 셋 다 CC0 1.0이고 페이지에서 확인했다. 쓰는 곳은 도전 횟수마다 트는 퍼즐 곡 `PuzzleFlowSettings.attemptBgms`다. 원본 파일이 아니라 미리듣기(HQ mp3)를 받았다. 가공(ffmpeg 8.1.1)은 길이를 그대로 두고 크기만 지금 배경음 `bgmCalmPiano.ogg`와 같은 -18 LUFS로 맞춘 것이다. Ogg Vorbis(품질 6)로 담고 태그를 뗐다. 가져오기 설정은 `bgmCalmPiano.ogg.meta`를 따랐다.

- 첫 도전 `Assets/Audio/Stage/VN/bgmPuzzleTry1.ogg`
  - 원본: 「Joyful Game Loop - Kitty Yarn Play」, 지은이 Venus17, https://freesound.org/people/Venus17/sounds/840648/
  - 받은 파일: `840648_18297633-hq.mp3`(미리듣기), 1,699,606바이트, SHA-256 8f3bfa345acc6a3e429f97b11b2c8717ab70ad588b23bbbd629cda24b79a662a
  - 가공: 3.6 dB 줄임.
- 두 번째 도전 `Assets/Audio/Stage/VN/bgmPuzzleTry2.ogg`
  - 원본: 「Trotting Along」, 지은이 code_box, https://freesound.org/people/code_box/sounds/614726/
  - 받은 파일: `614726_10962806-hq.mp3`(미리듣기), 828,245바이트, SHA-256 fcec1c2c31f14a3c52c2dc05f84adc297525e0a5db67df4450aacd4997bd13a3
  - 가공: 1.7 dB 줄임.
- 세 번째 도전 `Assets/Audio/Stage/VN/bgmPuzzleTry3.ogg`
  - 원본: 「Rabbit Bop」, 지은이 code_box, https://freesound.org/people/code_box/sounds/575759/
  - 받은 파일: `575759_10962806-hq.mp3`(미리듣기), 919,483바이트, SHA-256 6745d58d67b08e45d7cab77c259f1ce78ad71008a9906bb76a42598d6663aec4
  - 가공: 0.5 dB 줄임.

## Freesound 별똥별 소리

2026-12-19 Freesound에서 받았다. 라이선스는 둘 다 CC0 1.0이고 페이지에서 확인했다. 쓰는 곳은 `MeteorSoundSettings`(별똥별이 날아올 때와 닿을 때)다. 원본 파일이 아니라 미리듣기(HQ mp3)를 받았다. 가공(ffmpeg 8.1.1)한 뒤 가장 큰 소리를 맞추고(날아오는 소리 -6 dB, 닿는 소리 -1 dB) Ogg Vorbis(품질 6)로 담았으며 태그를 뗐다. 가져오기 설정은 `timeWarnTick.ogg.meta`를 따랐다.

- `Assets/Audio/Stage/HairyBall/meteorFly.ogg`
  - 원본: 「Shooting Star 4」, 지은이 plasterbrain, https://freesound.org/people/plasterbrain/sounds/351810/
  - 받은 파일: `351810_4284968-hq.mp3`(미리듣기), 47,798바이트, SHA-256 cdb921c78ba8e19c278154631057d714fda69d67da258d3dc5bdd46190ab107d
  - 가공: 앞 1.15초만 남기고 0.75초부터 0.4초 동안 줄여 껐다. 1.7 dB 키움.
- `Assets/Audio/Stage/HairyBall/meteorLand.ogg`
  - 원본: 「Cartoon Boink」, 지은이 Qvantor, https://freesound.org/people/Qvantor/sounds/882275/
  - 받은 파일: `882275_19512113-hq.mp3`(미리듣기), 16,512바이트, SHA-256 7b3ee998541df5622937ba2dda04b9faa29cebf1f33471b6a27dd72e47edf165
  - 가공: 끝 0.1초(0.55초부터)를 줄여 껐다. 14 dB 키우고 리미터(alimiter, 한계 -1 dB, attack 1 ms, release 30 ms)로 봉우리를 눌렀다.
