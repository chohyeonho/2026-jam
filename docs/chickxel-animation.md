# 칙셀 규격 2D 캐릭터 애니메이션 샘플 (JamHero)

잼에서 칙셀로 그린 32x32 캐릭터를 Unity에 넣어 걷고, 뛰고, 공격하게 하는 길을 한 장에 적는다.
샘플 씬은 `Assets/Scenes/Samples/ChickxelAnimationSample.unity`다.

출처: 칙셀 안내서 https://chickxel.com/guide

> 이 샘플의 그림은 칙셀로 그린 것이 아니다. 이 PC에서 칙셀을 조작할 길이 없어서(바깥 AI 연결은 기본으로 꺼져 있고, 명령줄 내보내기 문법은 문서에 없다),
> 아래와 같은 규격(32x32, 한 줄 12칸, 칸 사이 1px, PPU 32, 피벗 0.5, 0.125)의 PNG, .meta, .anim을 Unity 편집기 스크립트로 찍었다(정할 일 0d2b의 추천).
> 칙셀로 다시 그리면 아래 내보내기 값으로 같은 경로에 덮어쓰면 된다.

## 1. 칙셀에서 그리기

- 새 문서: 32x32, 배경 투명.
- 캐릭터는 오른쪽을 보는 자세로만 그린다. 왼쪽은 Unity에서 `SpriteRenderer.flipX`로 뒤집는다.
- 발은 모든 장에서 같은 자리(아래에서 4px 위 줄)에 둔다.
- 태그와 장:

| 태그 | 장 수 | 한 장 시간 | 반복 |
|---|---|---|---|
| idle | 2 | 250ms | 반복 |
| walk | 4 | 125ms | 반복 |
| jump | 2 | 100ms, 150ms | 한 번 |
| attack | 4 | 100ms | 한 번 |

- 피벗: 가로 가운데, 아래에서 4px, 곧 (0.5, 0.125).

## 2. 내보내기 (Ctrl+E)

고를 것:

- 형식: PNG 프레임 시트
- 배치: 격자
- 배율: 1배
- 칸 사이: 1px
- 투명 테두리 자르기: 끔
- Unity .meta: 켬
- 애니메이션 클립: 켬(태그마다 .anim 하나)
- Animator controller: 쓰지 않는다. controller는 Unity에서 만든 `JamHero.controller`를 그대로 쓴다.

## 3. Unity에 두는 자리

- `Assets/Art/Samples/ChickxelHero/`
  - `JamHero.png`와 `JamHero.png.meta`(늘 함께 둔다)
  - `idle.anim`, `walk.anim`, `jump.anim`, `attack.anim`(각 .meta와 함께)
  - `JamHero.controller`

## 4. 임포트 값 (JamHero.png)

| 항목 | 값 |
|---|---|
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | Multiple |
| Pixels Per Unit | 32 |
| Mesh Type | Full Rect |
| Filter Mode | Point (no filter) |
| Compression | None |
| Generate Mip Maps | 끔 |
| Wrap Mode | Clamp |

칸 나누기(스프라이트 12개, 이름 idle_0 ... attack_3, 피벗 0.5, 0.125)는 .meta에 들어 있다.

## 5. JamHero.controller (Unity에서 만든 것)

- 상태: Idle(기본), Walk, Jump, Attack. 각 상태의 Motion은 같은 이름의 .anim이다.
- 파라미터: `IsMoving`(Bool), `Grounded`(Bool), `Attack`(Trigger).
- 전이: 모두 전이 시간 0. Attack이 끝나 돌아가는 전이만 Exit Time 1을 쓰고, 나머지는 Exit Time 없이 조건으로만 간다.
  - 땅에서: Grounded이고 IsMoving이면 Walk, Grounded이고 IsMoving이 아니면 Idle.
  - Grounded가 꺼지면 Jump.
  - 땅에서 Attack 트리거면 Attack. Attack에서 Grounded가 꺼지면 Jump.
- `ChickxelHeroController`가 매 프레임 IsMoving(가로 속도 0.1 넘음)과 Grounded를 넣고, 공격 때 Attack 트리거를 당긴다.

## 6. 한 장 고쳐 다시 내보내기

1. 칙셀에서 그 장만 고친다.
2. 같은 이름, 같은 경로(`Assets/Art/Samples/ChickxelHero/JamHero.png`)로 다시 내보낸다.
3. `JamHero.png.meta`는 그대로 둔다. .meta가 그대로면 GUID와 스프라이트의 fileID가 지켜져, .anim 넷과 controller의 연결이 끊기지 않는다.

이 샘플에서 walk_1의 부리 픽셀 5개만 바꿔 PNG를 덮어쓰고 확인했다. GUID, .meta, 스프라이트 12개의 이름과 fileID와 피벗, .anim 넷의 참조가 모두 그대로였다.

## 7. 지킬 규칙

- 한 장은 32x32.
- PPU 32.
- 모든 장에서 같은 발 자리, 피벗 (0.5, 0.125).
- PNG와 .meta를 늘 함께 옮기고 함께 커밋한다. .meta를 지우면 GUID가 바뀌어 클립 연결이 끊긴다.

## 8. 씬 열기와 조작

- `Assets/Scenes/Samples/ChickxelAnimationSample.unity`를 열고 Play.
- A/D: 왼쪽, 오른쪽 걷기
- Space: 점프
- J: 공격(땅에서만). 0.2초 뒤 타격 장에서, 보는 쪽 1.0 안의 표적(x 6)이 반짝인다.
- 씬: 바닥, 떠 있는 발판(x 0..4, 윗면이 바닥보다 1.25 높고 양끝이 트임), 표적. 충돌은 렌더러를 끈 Tilemap이다.

## 9. 카메라

- Orthographic Size 4.21875 = 1080 / (2 x 32 x 4). 1080p에서 원본 1px이 화면 4px이 된다.
- 렌더러: 2D 렌더러, 렌더러 목록 index 1.
- 픽셀 퍼펙트 카메라는 두지 않는다.

## 10. 조명

- Global Light 2D 세기 0.35.
- 오른쪽에 Spot Light 2D 하나.
- 노멀 맵은 없다. 캐릭터 머티리얼은 Sprite-Lit-Default.

## 11. 겹치는 것

- `Assets/Settings/Renderer2D.asset`을 `PC_RPAsset`과 `Mobile_RPAsset`의 렌더러 목록 끝(index 1)에 더했다. 기본 0번은 그대로다.
- 이 줄은 주문 202(2D 렌더러)와 겹친다. 202는 이 위에서 하거나 이 Renderer2D를 쓴다.
