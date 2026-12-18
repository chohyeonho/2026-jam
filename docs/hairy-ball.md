# 털난 공

털난 공 정리(hairy ball theorem)를 만지는 퍼즐 바탕이다. 구 위에 털을 빗으면 털이 서는 점(영점)이 반드시 남는다. 그 점을 꼬리 쪽 목표 자리로 옮기면 정리가 끝난다.

## 무엇을 만들었나

- 구 위의 털: `SphereField`가 아이코스피어 정점마다 접평면 위 벡터 하나를 가진다. `HairRenderer`가 그 벡터를 따라 털 리본을 한 메시로 그린다.
- 빗질: `HairyBallBrush`가 붓 반지름 안의 벡터를 끈 쪽으로 돌린다.
- 영점과 지수: `ZeroFinder`가 삼각형 둘레의 감김수로 영점을 찾고, 지수에 따라 색 구 표지를 둔다(+1 빨강, -1 파랑). 지수 합은 늘 +2다. 처음 장은 기울인 축 a에 대해 Cross(a, n)이고, 영점 둘이 축 두 끝에 지수 +1씩 나온다.
- 꼬리 목표: `HairyBallGoal`이 꼬리 자리에 초록 표지를 두고, 영점이 바뀔 때마다 꼬리까지의 각거리를 잰다. 지수가 0이 아닌 영점이 모두 목표 반경 안에 들면 정리 끝이다. 진척이 오르면 털 길이가 고르게 되고 꼬리 둘레 털이 부풀어 일어선다.
- 화면 글: `ZeroHud`가 '영점 N개, 지수 합 +S'와 그 아래 '꼬리까지 P%'를 보인다. 샌드박스로 혼자 열어 정리가 끝나면 '정리 끝'을 더한다.

## 조작

- 왼쪽 끌기: 빗기
- 오른쪽 끌기: 공 둘레로 돌기
- 휠: 가까이, 멀리
- F1: 확인용 점(빨강, 파랑 영점 표지와 초록 꼬리 표지)을 보이고 숨긴다. 평소에는 숨어 있다(`DebugMarkersToggle`, Bootstrap이 Ball에 붙인다). F2는 소리 설정 창이다.

## 털이 뾰족하게 솟는 지점과 그 지점 끌기

퍼즐의 목표는 털이 뾰족하게 솟는 지점(털난 공 정리의 0, 지수가 0이 아닌 영점)을 꼬리로 보내는 것이다.

- 서는 털: 벡터가 짧아져도 털 길이는 기본 길이 아래로 줄지 않는다. 짧을수록 털 끝이 법선 쪽으로 일어나 털이 뾰족하게 솟는 지점에서 곧게 선다. 그 지점 둘레 `swirlRadiusDegrees` 안의 털은 더 굵고 높게 서고, 털끝이 그 지점 바깥쪽 축 위 한 꼭짓점 쪽으로 `spikeConverge`만큼 기울어 털끝들이 모이는 뾰족한 원뿔 다발이 된다.
- 끌기: 빗질을 털이 뾰족하게 솟는 지점에서 `grabRadius` 안에서 시작하면 그 지점을 잡는다. 끄는 동안은 빗지 않고, 그 지점을 빗질만큼 옮긴 자리 둘레(붓 반지름)의 장을 돌려 실어 섞어 영점이 따라오게 한다. 단추를 놓으면 놓는다. 코드로는 `HairyBallBrush.BeginStroke(자리)`, `Stroke(앞, 뒤)`, `EndStroke()`로 부른다.
- 꼬리 붙잡기: 꼬리 목표 반경 안의 털은 빗질과 끌기 효과가 `goalHoldFactor`만큼 준다. 들어온 지점이 쉽게 빠져나가지 않는다.
- 칸마다 '너무 느슨, 너무 빡빡, 중간' 세 값을 툴팁에 적었고 에셋은 중간 값이다.

## 값 에셋

`Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset`. 길이와 붓 반지름은 구 반지름 1 기준이다. 화면은 1920x1080 기준이다.

| 칸 | 뜻 | 기본값 |
|---|---|---|
| hairCount | 털 수 | 2000 |
| hairLength | 털 기본 길이 | 0.12 |
| hairWidth | 털 리본 너비. 픽셀화 격자 한 칸보다 굵어야 보인다 | 0.025 |
| standUpLength | 벡터 길이(평균 비율)가 이보다 짧을수록 털 끝이 법선 쪽으로 선다 | 0.4 |
| swirlRadiusDegrees | 털이 뾰족하게 솟는 지점 둘레 이 각도(도) 안의 털을 굵고 높게 세운다 | 7 |
| swirlWidthScale | 그 지점 둘레 털 너비 배율 | 2.5 |
| swirlHeightScale | 그 지점 둘레 털 높이 배율 | 1.8 |
| spikeConverge | 그 지점 둘레 털끝을 꼭짓점 쪽으로 모으는 몫 0~1. 너무 느슨 0.25, 너무 빡빡 1, 중간 0.6 | 0.6 |
| brushRadius | 붓 반지름(각거리 라디안) | 0.35 |
| brushStrength | 붓 세기 0~1 | 0.6 |
| grabRadius | 빗질을 털이 뾰족하게 솟는 지점에서 이 각도(도) 안에서 시작하면 그 지점을 잡는다 | 12 |
| grabStrength | 잡은 지점이 빗질을 따라가는 세기 0~1 | 0.7 |
| icosphereSubdivisions | 아이코스피어 세분 | 3 |
| fieldAxis | 처음 장 Cross(축, 법선)의 축 | (0.28, 0.94, 0.19) |
| boundarySamplesPerEdge | 감김수를 잴 때 변마다 샘플 수 | 4 |
| refineDepth | 영점 자리를 좁히는 깊이 | 4 |
| smallVectorThreshold | 이보다 짧은 벡터가 있으면 더 나눠 본다(평균 길이 비율) | 0.05 |
| tailDirection | 꼬리 자리, 구 중심에서 본 방향 | (0, -0.2, -1)을 정규화 |
| goalRadiusDegrees | 영점이 꼬리에서 이 각도(도) 안이면 닿은 것 | 15 |
| goalHoldFactor | 꼬리 목표 반경 안에서 빗질과 끌기 효과를 줄이는 몫 0~1 | 0.6 |
| tailBulge | 정리 끝에 꼬리 둘레 털 길이에 곱하는 배율 | 2 |
| tailRadiusDegrees | 털이 부푸는 꼬리 둘레의 각도(도) | 35 |

기본 꼬리 방향은 처음 영점 두 자리(fieldAxis 두 끝)에서 약 117도와 63도 떨어져 있다.

## 진척 셈

처음 영점을 셀 때 꼬리에서 가장 먼 영점의 각거리를 D0로 둔다. 지금 가장 먼 각거리를 D, 목표 반경을 r이라 하면 진척은 (D0 - D) / (D0 - r)을 0~1로 자른 값이다. D가 r 이하이면 1이고 정리 끝이다. 셈은 영점 찾기가 다시 셀 때(빗질로 장이 바뀐 뒤)만 한다.

## 화살표 겹

털이 아직 꼬리를 향하지 않은 곳에 픽셀 화살표가 떠서, 어느 쪽으로 더 빗어야 하는지 구 위에서 바로 읽힌다(`Assets/Scripts/HairyBall/Arrows/`).

- 판정(`ArrowGuideLogic`): 자리 p의 '꼬리 쪽 방향'은 p에서 꼬리로 가는 큰 원의 접선이다. 그 자리 털결(장의 접선 성분)과 꼬리 쪽 방향 사이 각이 `ShowAngleDegrees`(60도)보다 크면 켜지고, `HideAngleDegrees`(40도)보다 작으면 꺼진다. 그 사이에서는 앞 상태를 지켜 깜빡이지 않는다.
- 화살표를 두지 않는 곳: 장 벡터가 평균 길이의 0.25배보다 짧은 곳(털이 뾰족하게 솟는 지점 둘레), 꼬리와 그 맞은편에서 12도 안.
- 그리기(`ArrowGuideLayer`): 피보나치 격자 자리 80개에 한 변 0.2(구 반지름 1 기준)인 사각형을 구 표면에서 0.08 띄워 접해 눕히고 한 메시로 그린다. 그림은 코드로 만든 11x11 픽셀 화살표(흰 몸, #301F32 외곽선, Point 필터)다. 켜지고 꺼질 때는 0.15초 동안 크기만 바뀐다. 정리가 끝나면 모두 사라진다.
- 붙이기: 씬에 두지 않는다. `ArrowGuideBootstrap`이 씬이 열릴 때 `SphereField`마다 자식 `ArrowGuide`를 한 번만 붙인다.
- 값은 두 파일의 상수다. 상수마다 '너무 느슨, 너무 빡빡, 중간' 세 값을 주석에 적었다.

## 게임을 얹을 자리

- `SphereField.Vectors`: 정점마다 털 방향 벡터. `SphereField.Changed`가 장이 바뀐 것을 알린다.
- `ZeroFinder.Zeros`: 영점 목록(로컬 단위 구 위 자리 `position`, 지수 `index`). `ZeroFinder.IndexSum`은 지수 합, `ZeroFinder.Found`는 다시 센 뒤 알린다.
- `HairyBallGoal.ProgressChanged`(진척 0~1)와 `HairyBallGoal.Cleared`(정리 끝, 한 번). `Progress`, `IsCleared`, `FarthestDegrees`로 지금 값을 읽는다.

`HairyBallGoal`은 씬에 두지 않는다. `HairyBallBootstrap`이 실행 때 찾고, 없으면 붙여 잇는다.

## 퍼즐로 쓰는 법

VN의 `<<puzzle N>>`이 퍼즐 씬을 연다. 정리가 끝나면 `HairyBallGoal`이 `PuzzleFlow.IsRunning`을 보고 `PuzzleFlow.Finish(true)`를 불러 VN으로 돌아간다. 퍼즐로 열리지 않았으면(샌드박스) 화면 글에 '정리 끝'만 보인다.

1. 지금 퍼즐 1번이 이 씬을 연다(`PuzzleFlowSettings`의 floor1Scene, 빌드 목록에 들어 있다).
2. 이 씬은 그때 VN 위에 더해 열리니 EventSystem은 VN 것을 쓴다.

이 씬의 뿌리는 넷이다(씬 파일 전체를 읽어 확인): Main Camera(Camera, AudioListener, URP 카메라 값, OrbitCamera), Directional Light, Ball(SphereCollider, SphereField, HairRenderer, HairyBallBrush, ZeroFinder, HairyBallBootstrap, 자식 Body), Canvas(Screen Space Overlay, CanvasScaler, GraphicRaycaster, ZeroHud, 자식 ZeroLabel과 ControlsLabel).

이 씬의 EventSystem: 이 씬에는 EventSystem이 없으니 VN 위에 열려도 둘이 되지 않고, 따로 끄는 스크립트도 두지 않는다. AudioListener는 카메라를 꺼도 켜진 채라서, VN 위에 열리면 `PuzzleCommand`가 이 씬 Main Camera의 것만 남기고 VN 쪽 것을 꺼 두었다가 닫힐 때 되돌린다. 혼자 열 때는 이 씬의 것이 그대로 들린다. 카메라는 Skybox로 화면 전체를 그린다.
