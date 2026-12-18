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

## 털이 뾰족하게 솟는 지점과 그 지점 끌기

퍼즐의 목표는 털이 뾰족하게 솟는 지점(털난 공 정리의 0, 지수가 0이 아닌 영점)을 꼬리로 보내는 것이다.

- 서는 털: 벡터가 짧아져도 털 길이는 기본 길이 아래로 줄지 않는다. 짧을수록 털 끝이 법선 쪽으로 일어나 털이 뾰족하게 솟는 지점에서 곧게 선다. 그 지점 둘레 `swirlRadiusDegrees` 안의 털은 더 굵고 높게 서고, 털끝이 그 지점 바깥쪽 축 위 한 꼭짓점 쪽으로 `spikeConverge`만큼 기울어 털끝들이 모이는 뾰족한 원뿔 다발이 된다.
- 끌기: 빗질을 털이 뾰족하게 솟는 지점에서 `grabRadius` 안에서 시작하면 그 지점을 잡는다. 끄는 동안은 빗지 않고, 그 지점을 빗질만큼 옮긴 자리 둘레(붓 반지름)의 장을 돌려 실어 섞어 영점이 따라오게 한다. 단추를 놓으면 놓는다. 코드로는 `HairyBallBrush.BeginStroke(자리)`, `Stroke(앞, 뒤)`, `EndStroke()`로 부른다.
- 꼬리 붙잡기: 꼬리 목표 반경 안의 털은 빗질과 끌기 효과가 `goalHoldFactor`만큼 준다. 들어온 지점이 쉽게 빠져나가지 않는다.
- 칸마다 '너무 느슨, 너무 빡빡, 중간' 세 값을 툴팁에 적었고 에셋은 중간 값이다.

## 빗과 감정 반응

레퍼런스 영상(pin_gin_e 릴스 '털 난 공은 절대 못 빗는다')처럼 마우스 자리에 얼굴 달린 파란 빗이 뜨고, 작은 감정 반응을 낸다. 파일은 `Assets/Scripts/HairyBall/Comb/` 아래 넷이고, 그림은 실행 때 코드로 그린다.

- 붙이기: `CombBootstrap`이 처음 씬이 열린 뒤와 씬이 열릴 때마다 `HairyBallBrush`를 찾아, 빗이 없는 브러시에만 화면 위 캔버스 하나를 브러시의 씬에 만든다. 퍼즐 씬이 VNMain에 덧붙어 열려도 붙고, 그 씬이 닫히면 함께 사라진다.
- 빗: `CombArt`가 320x180 기준 40x18 픽셀로 그린다. 위 10줄이 몸, 아래 8줄이 빗살이다. 색은 #74D9F5(밝은 면), #318BD1(몸), #244378(테두리, 눈, 입, 빗살)이다. 얼굴은 보통, 당황(동그랗게 뜬 눈), 웃음(^ ^ 눈) 셋이다. 필터는 Point다.
- 커서: `CombCursor`가 마우스 자리에 빗을 둔다. 너비는 화면의 털공 지름의 약 40%가 되는 정수 배율이라 픽셀이 또렷하다. 빗이 있는 동안 시스템 커서를 숨기고, 빗이 사라지면 되돌린다. 왼쪽 단추로 빗는 동안 살짝 기울고 끄는 쪽으로 흔들린다. 털결 정돈은 `HairyBallBrush`가 하던 대로다.
- 느낌표(3x7, #FFF2CE): 영점 찾기가 다시 셀 때, 지수가 0이 아닌 털이 뾰족하게 솟는 지점이 새로 생기거나 20도 넘게 옮겨 갔으면 그 곁에 1초 뜬다. 공 뒤쪽이면 뜨지 않고, 한 번에 셋까지다.
- 땀방울(3x5)과 당황 얼굴: 지점에서 `grabRadius`의 2.5배 안에서 빗질을 시작했는데 잡지 못했거나, 잡은 지점을 꼬리 목표 반경 밖에서 놓쳤을 때 0.8초.
- 십자 반짝이(5x5, #FFF2CE)와 웃는 얼굴: `HairyBallGoal.Cleared` 때 지점 자리와 빗 둘레에 4~5개를 1.2초 띄우고, 그 뒤로 빗은 웃는다.
- 파티클과 화면 흔들림은 쓰지 않는다. 확인용으로 `CombReactions.ShowExclamation`, `ShowSweat`, `ShowSparkle`와 `CombCursor.PinnedScreenPosition`을 부를 수 있다.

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

이 씬의 EventSystem: 이 씬에는 EventSystem이 없으니 VN 위에 열려도 둘이 되지 않고, 따로 끄는 스크립트도 두지 않는다. AudioListener는 VN 카메라가 꺼지니 하나다. 카메라는 Skybox로 화면 전체를 그린다.
