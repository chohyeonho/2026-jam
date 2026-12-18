# 털난 공

털난 공 정리(hairy ball theorem)를 만지는 퍼즐 바탕이다. 구 위에 털을 빗으면 털이 서는 점(영점)이 반드시 남는다. 그 점을 꼬리 쪽 목표 자리로 옮기면 정리가 끝난다.

## 흐름: 꼬리는 달성도만큼 자란다

- 처음엔 꼬리가 없고 털이 뒤섞여 있다. 시작 때 꼬리 모양으로 그려지는 것은 없다.
- 달성도(`HairyBallGoal.Achievement`, 0 아무것도 안 됨, 1 다 됨)는 보이는 진행률이다: 아래 '진척 셈'의 날것 진행률(`RawAchievement`)을 `clearAtAchievement`(0.9)로 나눠 0~1로 자른 값이고(날것 0.45면 0.5, 0.9 이상이면 1) 정리가 끝나면 1이다. 정리는 화면에 보이는 숫자가 100이 되는 순간 끝난다: 보이는 진행률을 백분율로 반올림한 값(`HairyBallGoal.ShownPercent`)이 100이면 클리어이고(`IsClearAt`), 화면 글도 같은 함수로 숫자를 낸다. 화면에 100이 보이는데 클리어가 아닌 때는 없다. 화면 글과 꼬리 길이가 이 값 하나를 읽는다(`HairyBallGoal.AchievementOf`).
- 털이 뾰족하게 솟는 지점을 얼굴의 정반대편 '모을 곳'(`HairyBallGoal.TailOf`가 내는 방향, 아래 글에서 '꼬리 자리'나 '꼬리 목표'라 한 곳)으로 모을수록 그 자리에서 꼬리가 밖으로 자란다. 길이는 달성도에 비례한다(`BallCatLogic.TailLength`: 0이면 없음, 0.5면 절반, 1이면 다 자란 길이). 달성도가 줄면 다시 들어간다. 1층 공(HairyBallSandbox)은 귀 없이 꼬리만, 공 모양 고양이(BallCat 씬)는 귀와 꼬리다.
- 보이는 길이는 달성도를 부드럽게 따라간다(`BallCatLogic.TailFollow`, 지수 따라가기, 시간 상수 `TailFollowSeconds` 0.25초. 목표를 넘지 않는다). 그 값이 `HairyBallGoal.TailShown`이다.
- 꼬리가 다 자란 순간(보이는 길이가 끝에 닿았을 때) `HairyBallGoal.TailPopped`(꼬리 자리의 월드 좌표, 꼬리가 뻗는 월드 방향)가 한 번 울린다. 정리 끝(`Cleared`)보다 조금 늦다. 완성 이펙트는 여기에 붙인다: `goal.TailPopped += (position, direction) => { ... };`
- 퍼즐로 열렸으면 정리 끝에서 바로 닫지 않는다. `TailPopped`가 울린 뒤에, 안 울려도 정리 끝에서 1.5초(`HairyBallGoal.FinishWaitSeconds`) 뒤에는 `PuzzleFlow.Finish(true)`를 부른다. 꼬리 메시가 없는 씬에서도 같다.
- 화면 글은 '꼬리 P%'(모을수록 0에서 100으로 오른다)이고, 화살표의 뜻(털이 아직 모을 곳을 향하지 않은 자리)은 그대로다.

## 무엇을 만들었나

- 구 위의 털: `SphereField`가 아이코스피어 정점마다 접평면 위 벡터 하나를 가진다. `HairRenderer`가 그 벡터를 따라 털 다발을 한 메시로 그린다(아래 모습 절).
- 빗질: `HairyBallBrush`가 붓 반지름 안의 벡터를 끈 쪽으로 돌린다.
- 영점과 지수: `ZeroFinder`가 삼각형 둘레의 감김수로 영점을 찾고, 지수에 따라 색 구 표지를 둔다(+1 빨강, -1 파랑). 지수 합은 늘 +2다. 처음 장은 기울인 축 a에 대해 Cross(a, n)이고, 영점 둘이 축 두 끝에 지수 +1씩 나온다.
- 꼬리 목표: `HairyBallGoal`이 꼬리 자리에 초록 표지를 두고, 영점이 바뀔 때마다 꼬리까지의 각거리를 잰다. 지수가 0이 아닌 영점이 모두 목표 반경 안에 들면 정리 끝이다. 진척이 오르면 털 길이가 고르게 되고 꼬리 둘레 털이 부풀어 일어선다.
- 화면 글: `ZeroHud`가 화면 왼쪽 위에 달성도 줄 '꼬리 P%'를 보인다(달성도. 예전 글은 '모을 곳까지 P%'). 샌드박스로 혼자 열어 정리가 끝나면 '정리 끝'을 더한다. 화면 글은 이 달성도 줄과 조작 안내 줄뿐이다. 영점 수와 지수 합을 적던 줄은 없앴고 켜는 값도 없다. 씬에 저장된 ZeroLabel의 글은 비어 있고, `ZeroHud`가 시작할 때(Awake) 한 번 더 비워 잇기(`Init`) 전에도 다른 글이 보이지 않는다. 글은 `ZeroHud.Compose`(순수 함수)가 짜고, 확인은 `Assets/Editor/Tests/ZeroHudMathLineTests.cs`(EditMode)다. 조작 안내 줄(씬의 ControlsLabel)은 `ZeroHud`가 시작할 때(Awake) 화면 왼쪽 아래 구석으로 옮긴다(앵커와 피벗 왼쪽 아래, 1920x1080 기준 왼쪽과 아래 여백 24픽셀, 왼쪽 아래 맞춤). 바닥 선 아래라 공과 겹치지 않는다. 씬 파일은 그대로다.

## 조작

- 왼쪽 끌기: 빗기
- 오른쪽 끌기: 공 돌리기. 카메라는 공 정면(8도 내려다봄, 거리 3.9)에 고정이고 공과 털, 영점 표시, 꼬리 목표가 함께 돈다. 붓과 판정은 공의 로컬 좌표라 그대로 맞는다
  - 돌리기는 자유 굴리기다(`BallTurnLogic.Drag`, 순수 함수): 끌 때마다 화면(카메라)의 세로축과 가로축 둘레의 작은 돌림을 공의 지금 돌림에 덧곱한다. 손으로 공 겉을 잡고 미는 것처럼 끄는 쪽으로 보이는 면이 따라온다(오른쪽으로 끌면 오른쪽으로, 위로 끌면 위로). 좌우도 위아래도 각도 제한이 없어 끝없이 돌고, 공이 어떻게 돌아가 있든 같다. 처음 놓인 모습은 그대로다.
  - 공을 굴리는 대로 얼굴도 함께 돈다. 좌우와 위아래를 섞어 끌면 얼굴이 옆으로 기울 수 있다. 한때 이를 막으려고 돌림을 좌우와 위아래 두 값에서 새로 만들고 위아래를 60도에서 막았으나, 시키지 않은 제한이고 돌려 둔 공에서 위아래가 거꾸로 움직여 뺐다.
  - 봇과 시험은 `OrbitCamera.Turn(픽셀)`(끈 것과 같다)로 굴리거나 `SetTurn(돌림)`, `SetTurn(yaw, pitch)`로 한 모습에 바로 놓는다. 다른 코드가 공의 돌림을 직접 바꿔도 다음 끌기는 그 돌림에서 그대로 이어 굴린다. 확인은 `Assets/Editor/Tests/BallTurnLogicTests.cs`(EditMode)다.

## 장면

- 레퍼런스 영상처럼 정면 고정 시점이다. 1920x1080에서 공 몸통이 화면 너비의 약 41%, 털까지 약 42%다.
- 배경은 카메라 단색 #101325이고 스카이박스는 없다. 주변광은 낮은 남색 단색이라 오른쪽 아래가 어둡다. 빛은 왼쪽 위 앞에서 온다.
- 방 그림 배경: `HairyBallBootstrap`이 `BallBackdrop`(판 하나, 'Ball Backdrop')을 실행 때 만든다. 그림은 `Assets/Art/HairyBallBackdrop/toy_room.png`(현호님이 2026-12-19 02:25에 준 장난감 가게 방 색 그림, 1404x1120), 재질은 같은 폴더의 `HairyBallBackdrop.mat`(셰이더 `BeforeJam/HairyBall/Backdrop`, 그림 칸 `_MainTex`)이다. 판은 카메라 앞 `backdropDistance`(20)에 카메라를 마주 보고 놓여 화면을 꼭 덮고, 공의 자식이 아니라 공을 돌려도 고정이다. 그림은 늘이지 않고(가로세로 비를 지킨다) 16:9 화면에 꽉 차게 키워 놓인다: '화면 안에 다 들어오는 크기'의 `backdropZoom`(1.5)배로 키워 방의 양쪽 벽 바깥 끝이 화면 양 끝에 닿고(1920x1080에서 그림 너비의 약 95%가 보인다), 그림 높이의 3분의 2만 보여 방의 위 끝과 아래 끝이 조금씩 잘린다. 세로 자리는 `backdropOffsetY`(-0.03, 화면 가운데에 오는 그림 자리를 그림 높이의 몫으로 옮긴다. 양수면 위쪽이 더 보인다)로 맞춘다(`BallBackdrop.PictureUv`의 배율과 자리를 받는 꼴). 일그러져 그림 밖을 읽게 된 자리는 셰이더가 거울처럼 접어 그림 안을 읽어, 화면 가장자리에 빈 곳이 새로 생기지 않는다. 아래는 `backdropZoom` 1일 때의 셈이다: 그림의 가로세로 비(텍스처의 width/height, 약 1.25)로 셈해, 화면이 그림보다 넓으면 그림의 세로가 화면 세로를 채우고 좌우가 남는다(1920x1080에서는 그림이 가로 약 1354픽셀, 좌우 약 283픽셀씩 남는다). 남는 곳은 `backdropDarkColor`(그림 둘레의 어두운 회색에 맞춘 2B2A30쯤)로 채운다. `BallBackdrop.PictureUv`가 판 좌표를 그림 좌표로 옮기는 값(`_MainTex_ST`)을 낸다. 깊이를 쓰지 않고 가장 먼저 그려 공과 바닥 줄이 그 위에 온다. 셰이더는 그림의 색을 그대로 낸다(`backdropStrength` 1이면 그림 색 그대로, 줄이면 `backdropDarkColor`로 덮인다). 그 뒤 화면의 픽셀 처리(240칸, 14색 팔레트와 디더)가 다른 것과 함께 이 그림도 팔레트 색으로 옮긴다. 값 에셋의 `backdropEnabled`를 끄면 예전의 단색 배경이다.
- 바닥: `BallStageFloor`(뿌리 Stage Floor)가 공 아래 가는 수평선과 납작한 타원 그림자(검정, 알파 0.4)를 실행 때 그린다. 수평선은 값 에셋의 `stageFloorLine`이 켜져 있을 때만 보이고 기본은 끔이다(방 그림의 바닥과 어긋나서). 그림자는 늘 보인다. `HairyBallBootstrap`이 장면의 `BallStageFloor`에 값 에셋을 넘긴다. 공의 자식이 아니라 공을 돌려도 그림자는 돌지 않는다. 그림자는 `Assets/Resources/BallStageShadow.shader`(`BeforeJam/HairyBall/StageShadow`)로 그린다: 아래 그림에 곱해 어둡게만 하고 알파를 쓰지 않아(ColorMask RGB), 그림자가 덮은 칸도 아래 '배경 색 지키기'의 배경 칸으로 남아 점무늬가 아니라 바닥보다 어두운 부드러운 타원으로 보인다.
- 배경 색 지키기(`backdropKeepsColor`, 기본 켬): 켜면 배경 판이 알파 0을 남기고, 털난 공의 픽셀 처리(`HairyBallPixelCells.shader`)가 알파 0뿐인 칸은 팔레트 맞춤을 건너뛰어 칸 평균색을 그대로 낸다. 방 그림은 240칸으로 픽셀화만 되고 색은 그대로다. 배경과 그 위에 그린 것(공, 털)이 한 칸에 섞이면 두 쪽을 평균하지 않고 픽셀이 많은 쪽의 평균만 그 칸의 색으로 쓴다(공 윤곽에 방의 분홍이 섞인 점이 생기지 않는다). 알파가 픽셀 처리까지 가야 해서 켜 둔 동안 이 카메라만 HDR을 끈다(`BallBackdrop.Apply`). HDR을 끈 채와 켠 채의 털 색은 같다(2026-12-19 그림 `배경C_0.png`과 `배경C_0_hdr.png`으로 견줌). 끄면 배경도 14색 팔레트와 디더로 떨어진다.
- 배경 색 넘어감(`backdropTintByWarp`, 기본 켬): 배경의 색이 일그러짐과 같은 값(공간의 왜곡 값, `BallBackdropWarp.Level`)을 따라 털난 공의 팔레트 쪽으로 넘어간다. 왜곡 값 0(진행률 0~5%, 95~100%)에서는 방 그림의 원래 색 그대로고, 값이 커질수록 배경뿐인 칸마다 '원래 색'과 '팔레트로 맞춘 색(디더 포함)'을 왜곡 값 × `backdropTintMax`(1)만큼 섞는다(평평한 단 0.45에서 45%, 50%쯤에서 온전히 팔레트 색: 노랑 바닥, 분홍 벽, 점무늬 디더). 섞는 것이라 계단처럼 툭 바뀌지 않는다. `BallBackdropWarp`가 전역 셰이더 값 `_HairyBackdropTint`에 넣고 `HairyBallPixelCells.shader`의 CellMap이 읽는다. 공, 털, 빗이 든 칸과 섞인 칸의 규칙, 볼 분홍 후보 규칙은 그대로다.
- 배경 일그러짐(`backdropWarpEnabled`, 기본 켬): 방 그림을 읽는 좌표를 화면 칸마다 민다(`BallBackdrop.shader`의 `WarpOffset`, 같은 식이 `BackdropWarpLogic`). 방은 어느 진행률에서도 제 크기와 자리에 남고, 방 전체가 제자리에서 울퉁불퉁 휘기만 한다(공 쪽으로 오그라들지 않는다). 세기는 공간의 왜곡 값(0~1)의 제곱근이다(`BackdropWarpLogic.Strength`): 달성도 0~5%와 95~100%는 0이라 전혀 안 휘고, 평평한 단(왜곡 값 0.45)에서 0.67, 50%쯤(1.0)에서 1이라 꼭대기가 평평한 단의 1.5배쯤이고 그때도 가구가 읽힌다. 민 양(칸) = 세기 × 닿는 몫 × `backdropWarpHairCells`(16) × (잡음 덩어리로 튼 털 방향 × 잡음 덩어리 값 × 1.3(`HairSwing`) + 잡음 덩어리 × `backdropWarpNoiseShare`(0.5)) + 집는 점 둘의 엇갈린 밀기. 잡음 덩어리 값은 평균이 0이라 자리마다 털 방향의 앞으로도 뒤로도 밀리고, 한쪽으로 고르게 미는 몫이 없다: 화면 전체로 평균하면 미는 벡터가 공 쪽도 어느 쪽도 향하지 않는다(시험 `BackdropWarpLogicTests.NoNetPullTowardTheBall`). 닿는 몫은 공 반지름의 `backdropWarpReachInner`(1.15)배까지 1, `backdropWarpReachOuter`(2.6)배에서 `backdropWarpFarShare`(0.7)로 줄어 방 전체가 고르게 휜다. 잡음 덩어리는 `backdropWarpNoiseCells`(16칸) 간격의 잔 덩어리에 2.7배 간격의 큰 덩어리를 더한 것이고, 미는 방향을 `backdropWarpTurnDegrees`(50도)까지 틀어 줄이 고르게 휘지 않고 꺾이고 접힌다. 일그러짐은 시간에 따라 움직이지 않는다: 털을 빗어 왜곡 값이나 털 방향이 바뀔 때만 움직이고, 같은 진행률에서 가만히 두면 멈춰 있다(`backdropWarpWobble` 기본 끔. 값 에셋 둘은 이 칸을 따로 적지 않아 기본값을 따른다. 켜면 잡음이 초당 간격의 `backdropWarpWobbleSpeed`(0.05)배로 흘러 느리게 꿈틀거린다). 집는 점(털이 솟는 지점 쪽 윤곽 바깥 둘)은 그 점의 양옆을 털 방향으로 30칸과 22칸 폭으로 서로 반대로 밀어 그림이 거기서 꺾인다(`backdropWarpPinchScale` 1). 그 점으로 조이지는 않는다. 예전에는 집는 점이 둘레 그림을 제 쪽으로 조이고(0.8과 0.6) 털 방향 한쪽으로 고르게 미는 몫이 공 둘레에서 가장 커서, 50%쯤에서 방 전체가 공 쪽으로 오그라들었다. 공, 빗, 표시, 글자는 일그러지지 않는다. 이 문서의 다른 곳에 적힌 예전 일그러짐 값(6칸, 1.25~2.4배)보다 이 문단이 지금 코드에 맞다.
- 볼 분홍과 털: 픽셀 처리(`Assets/Art/HairyBallFur/HairyBallPixelCells.shader`)는 칸마다 팔레트에서 가까운 두 색을 골라 디더로 섞는다. 볼 분홍(F28B9B)은 털 주황(F28B53)과 파랑 값만 달라 주황 칸마다 둘째로 가까운 색이 되어 털 위에 분홍 점이 흩뿌려졌다. 그래서 분홍은 칸의 색이 분홍에 아주 가까울 때만(`HAIRY_CHEEK_NEAR` 900, 파랑 30쯤 안) 후보에 든다. 볼과 빗의 볼은 그대로 분홍이고, 털 칸의 디더는 나머지 색끼리 그대로 돈다. 배경만 있는 칸은 팔레트 맞춤을 건너뛰므로 이 후보 고르기는 공과 털, 빗이 든 칸에만 쓰인다.
- 픽셀감: Main Camera의 `RasterRendererSwitch`가 시작할 때 픽셀 렌더러(공용 RasterPixel, 가로 144칸)를 켠다. 숫자 키 전환은 끈다. 화면 뒤처리라 마우스 좌표(ScreenPointToRay)는 바뀌지 않는다.
- 휠: 가까이, 멀리
- F1(에디터에서만): 확인용 점(빨강, 파랑 영점 표지와 초록 꼬리 표지)을 보이고 숨긴다. 평소에는 숨어 있고, 빌드한 게임에서는 켤 수 없다. 조작 안내 줄에도 적지 않는다(`DebugMarkersToggle`, Bootstrap이 Ball에 붙인다). F2는 소리 설정 창이다.

## 모습

털은 세 층이다. 색은 털 팔레트 여섯 색(#FFE09B #FFBC72 #F28B53 #D85D45 #A13F50 #653149)이고 빛은 화면 왼쪽 위에서 온다고 두어 왼쪽 위가 밝고 오른쪽 아래가 어둡다. 굵은 외곽선은 없다.

- 바탕 털: 공 몸(Body)에 `HairyBallBody.mat`(`FurBody.shader`)을 입힌다. 텍스처 없이 셰이더가 다섯 띠 색에 작은 점과 짧은 획을 찍는다. `HairRenderer.ApplyBodyMaterial`이 실행 때 입히고 씬 파일은 그대로다.
- 털결 획: 뿌리 `hairCount`(4000)개를 구에 고르게 두고, 뿌리마다 획 `strandsPerBundle`(1)개가 벡터장 쪽으로 표면에 눕는다. 획은 마디 세 줄(사각형 둘, 정점 6개)인 아주 작은 휜 올이다. 가운데 마디가 법선 쪽으로 올 길이의 0.25(`HairStrandShape.Arch`)만큼 들려, 뿌리는 법선 쪽으로 서고 끝은 털결 쪽으로 눕는 호가 된다(뿌리와 끝의 자리는 곧은 올과 같다. 마디 줄 수는 `HairStrandShape.Rows` 3)(길이 0.075에 획마다 0.6~1.4배, 뿌리 너비 0.03, 끝 너비는 뿌리의 0.7배. 가로 240칸 격자에서 길이 두세 칸, 너비 한 칸쯤). 가닥 하나하나가 선으로 서지 않고 빽빽한 점 결로 보이며, 획의 방향이 장을 따라 털결이 은은하게 읽힌다. 획 넷에 셋은 털끝이 길이의 0.35(`TipLift`, 획마다 0.4~1.6배)만큼만 들려 표면에 눕는다. 넷에 하나(`FluffShare` 0.25, 획마다 고정된 값으로 고른 보송 획)는 길이의 0.9(`FluffLift`, 획마다 0.4~1.6배)만큼 서서, 가운데에서는 점 결에 묻히고 윤곽에서만 털 점이 한두 칸(많게는 서너 칸) 삐져나와 보송하다. 가장 어두운 띠(#653149) 안에서도 획과 몸의 점 칸 일부를 한 띠 밝은 색(#A13F50)으로 돌려(`_DarkMix`, 획 0.45, 몸 0.4, 가장 깊은 곳은 그 절반) 어두운 쪽이 한 색 면으로 뭉치지 않고 두 색 점묘가 된다. `FurStrand.shader`가 뿌리 법선으로 띠를 고르고 획마다 고정된 값으로 띠를 한 단계쯤 흩어, 띠 경계가 두 색 점이 섞인 점묘가 된다. 바탕 털(`FurBody.shader`)도 같은 여섯 띠를 공에 붙은 점 칸(`_DotScale` 44)의 해시로 흩는다(`_Dither` 0.4). 솟는 지점 둘레의 획은 1.5배까지 길어지고 그 지점 쪽으로 모인다. 정점은 모두 24240개(획 4000개와 솟는 가닥 자리 40개에 6개씩)이고 메시 인덱스는 32비트다. 휘는 셈의 확인은 `Assets/Editor/Tests/HairStrandShapeTests.cs`(EditMode)다.
- 솟는 털: 지수가 0이 아닌 영점(털이 뾰족하게 솟는 지점)마다 둘레 털보다 긴 가닥 `spikeStrandCount`(5)개가 한 뿌리에서 나와 한쪽으로 함께 기울어 솟는다. 색은 둘레 털과 같은 셈으로 받는 주황 띠 색이고 따로 어두운 색이 없다(예전에는 뿌리 653149, 가운데 A13F50, 끝 D85D45라 털 가운데 어두운 덩어리로 보였다). 솟는 곳은 올의 꼴로만 읽히고, 뭉친 곳은 느낌표 하나가 알린다. 한 가닥 기본 길이는 가닥 기본 길이에 `spikeLengthScale`(1.7)을 곱한 0.1275이고(일반 털 0.075의 1.7배, 가닥마다 0.85~1.15배), 0.13(`HairSpikeLogic.MaxLength`)을 넘지 않되 가닥 기본 길이의 1.25배(`MinRatio`)보다 짧아지지 않는다(`HairSpikeLogic.SpikeLength`). 여덟 지점까지 그린다. 그 지점 둘레 `swirlRadiusDegrees` 안의 털결 획을 어두운 띠 쪽으로 미는 값 `spikeDarken`은 지금 0이라 밀지 않는다(0보다 크게 두면 한가운데에서 그 값만큼, 반경 끝에서 0만큼 민다. `HairRenderer`가 정점 UV0의 x에 넣고 `FurStrand.shader`가 `_BandShift`에 더한다). 재질의 `_BandShift`와 `_DarkMix`는 그대로다. 확인은 `Assets/Editor/Tests/HairSpikeLogicTests.cs`(EditMode)다.

높이와 너비의 한도: 털결 가닥은 마디마다 표면에서 0.05(`HairRenderer`의 `MaxHeight`, 격자 두 칸쯤)보다 높이 나가지 않고, 보송 획만 0.09(`FluffMaxHeight`, 격자 네 칸쯤)까지 나가 공은 둥근 덩어리로 남는다. 솟는 가닥의 높이 한도는 0.12(`SpikeMaxHeight`)다. 털은 표면에 눕고, 털이 뾰족하게 솟는 지점 둘레 `swirlRadiusDegrees` 안에서만 벡터가 짧은 만큼 조금(`SwirlStand` 0.4까지) 일어선다. 꼬리 부풀림(`tailBulge`)과 솟는 지점 둘레 배율(`swirlWidthScale`)은 길이가 아니라 너비를 늘리고, 너비는 1.3배를 넘지 않는다(`MaxWidthScale`). `swirlHeightScale`은 털끝이 모이는 꼭짓점 높이에만 쓰이고 그 높이도 0.08 안이다. 벡터가 길 때 길이는 1.2배까지만 는다(`MaxLengthScale`). 아래 '서는 털' 설명과 값 표의 높이, 길이 배율 설명보다 이 문단이 지금 코드에 맞다. 정리가 끝나 가면(진척) 꼬리 둘레 반경 안에 든 지점의 둘레 털 세우기와 솟는 털이 진척만큼 줄어 끝나면 보이지 않고, 꼬리 둘레 털은 곧게 서지 않고 꼬리 쪽으로 눕는다.

표의 기본값은 `HairyBallSettings.cs`의 처음 값이다. 에셋에 지금 든 값은 hairCount 4000, strandsPerBundle 1, hairLength 0.075, hairWidth 0.03, bundleSpread 0.03, strandCurl 0.1, spikeStrandCount 5, spikeLengthScale 1.7, spikeWidth 0.03, spikeDarken 0, swirlWidthScale 1.3, swirlHeightScale 1.3, tailBulge 1.25다. 가닥 재질 `HairyBallFur.mat`의 `_Jitter`는 0.4다(획마다 색 띠가 한 단계쯤 어긋나 띠 경계가 점묘로 넘어간다).

## 1층 공의 색과 얼굴 (보라 고양이)

1층 공(HairyBallSandbox)은 값 에셋 `Assets/ScriptableObjects/HairyBall/BallCatSettings.asset`을 쓰고, 색과 얼굴이 위 '모습' 절의 주황 공과 다르다. 2층은 `HairyBallSettings.asset`이고 아래 값을 비워 둬 주황 그대로다. 값을 셰이더에 넘기는 곳은 `HairyBallLook.Apply`(`Assets/Scripts/HairyBall/Face/BallFaceLayer.cs`, 얼굴 겹이 매 프레임 부른다)다.

- 털 색: `furRamp` 아홉 색(밝은 쪽부터 EEE4FF, BC9CEC, 9470D4, 7652B8, 5C3E9C, 46307E, 362462, 2A1C50, 1E1640). 아홉 색이 차 있으면 `FurBody.shader`와 `FurStrand.shader`가 제 주황 여섯 색 대신 이 색에서 띠를 고른다. 띠를 고르는 셈(여섯 띠, 획마다 한 단계쯤 흩기, 끝 밝히기)은 주황과 같다. 이웃 색 사이의 밝기 간격은 주황 여섯 색의 간격에 맞췄다: 색상이 한 가지(보라)라 밝기 간격이 좁으면 밝은 획과 어두운 획이 화면 칸에서 평균돼 잔 알갱이로 뭉개지고 털의 올이 안 읽힌다(처음 값 DEC8F8부터 261E44까지가 그랬다). 색을 바꿀 때는 이웃 색의 밝기 차를 좁히지 않는다.
- 두 색 나눔: `furSplit`을 켜면 공 로컬 높이 `furSplitHeight`(-0.12)보다 아래인 털과 몸은 띠를 `furSplitBands`(3)만큼 어두운 쪽으로 밀어 받는다. 위는 앞의 여섯 색(연보라), 아래는 뒤의 여섯 색(남보라)이다. 경계는 `furSplitBump`(0.12)와 `furSplitBumpCells`(5)의 잡음으로 울퉁불퉁하다. 나눔은 공에 붙어 있어 공을 돌리면 같이 돈다. 꼬리는 늘 밝은 쪽 한 색, 귀 겉은 늘 어두운 쪽이다(`BallCatParts`가 조각마다 재질의 `_Tone`을 넣는다).
- 귀 안쪽: `earInner`를 켜면 귀 안쪽 조각이 `earInnerColor`(분홍 EE96BE) 한 색이다.
- 얼굴: `catFace`를 켜면 `BallCatFaceLogic`(같은 파일)의 고양이 꼴 얼굴이다. 세로 타원 눈 둘(그림 4x7칸, 가로 벌림 `EyeX` 0.19, 높이 `EyeY` 0.18, 반짝임 없음), 코(두 눈 한가운데 가로 0, 높이 `NoseY` 0.10, 눈과 같은 어두운 색 1A2035의 2x2칸 점), 볼 둘(분홍 F28B9B 5x4칸, `CheekX`, `CheekY`). 코가 2x1칸일 때는 세로가 화면 한 칸을 겨우 넘어 어느 칸도 다 덮지 못하고 털 색과 평균돼, 한쪽으로 치우친 얼룩으로 보였다. 얼굴 조각은 화면 칸보다 커야 또렷하다(그림 한 칸이 화면 한 칸 남짓이다).
- 리본: `ribbon`을 켜면 얼굴 밑(`RibbonY` -0.34)에 흰 리본(31x20칸, `RibbonScale` 1.25배, 그늘 E8D6EC)을 단다. 얼굴과 같은 틀에 놓여 함께 돈다.
- 화면 팔레트: 털 색을 넘기면 픽셀 처리(`HairyBallPixelCells.shader`)의 팔레트에서 주황 일곱 색 자리에 보라 아홉 색, 귀 안쪽 분홍, 리본 그늘, 체력 막대 주황이 들어간다. 뒤의 셋은 볼 분홍처럼 그 색에 아주 가까운 칸만 그 색이 된다(털 칸의 디더에 섞이지 않는다).

## 빗질 효과

빗이 털을 실제로 밀 때(`HairyBallBrush.Stroke`가 장을 바꾼 프레임, `HairyBallBrush.FieldChanges`가 는 때) 빗 앞 모서리(끄는 쪽 앞, 빗살 끝에서 3칸 앞)에 작은 스파크가 난다. 스파크는 게임에 든 pixelfx 파생본의 hit-spark(`Assets/ScriptableObjects/Effects/SideScroller/hit-spark.asset`)를 `PixelFxPlayer`로 한 번 재생한 것이고, 긴 빛줄기가 끄는 쪽을 가리키게 돌린다. `CombSpark`(`Assets/Scripts/HairyBall/Comb/`, `CombBootstrap`이 빗과 함께 붙인다)가 그리고, 낼지 말지와 간격은 `CombSparkLogic`(순수 함수)이 센다: 털을 밀며 빗이 화면에서 `combSparkEveryCells`(10칸, 가로 240칸 기준) 갈 때마다 하나, 한 프레임에 하나만, 떠 있는 것이 `combSparkMax`(2)개면 건너뛴다. 털이 안 밀린 프레임은 거리에 넣지 않고, 정리가 끝난 뒤에는 내지 않는다. 가운데 십자 빛의 굵고 밝은 속의 폭이 `combSparkCells`(10칸)이고(가는 빛줄기는 칸 평균에 묻힌다), 색은 `combSparkHueShift`(160도)로 주황에서 청록 쪽으로 돌리며, `combSparkSpeed`(1.5)로 0.36초 만에 끝난다. `combSparkEnabled`를 끄거나 `combSparkEffect`를 비우면 나지 않는다. 빗과 느낌표는 화면 위 캔버스지만 스파크는 공 앞 월드에 카메라를 보는 스프라이트로 놓여 픽셀 처리 앞에 그려진다. 그래서 240칸과 팔레트로 뭉개지고, 빗과 느낌표가 그 위에 온다. 스프라이트가 알파를 남겨 색 배경 위에서도 팔레트를 거친다. 확인은 `Assets/Editor/Tests/CombSparkLogicTests.cs`(EditMode)다.

## 털이 뾰족하게 솟는 지점

퍼즐의 목표는 털이 뾰족하게 솟는 지점(털난 공 정리의 0, 지수가 0이 아닌 영점)을 꼬리로 보내는 것이다.

- 서는 털: 벡터가 짧아져도 털 길이는 기본 길이 아래로 줄지 않는다. 짧을수록 털 끝이 법선 쪽으로 일어나 털이 뾰족하게 솟는 지점에서 곧게 선다. 그 지점 둘레 `swirlRadiusDegrees` 안의 털은 더 굵고 높게 서고, 털끝이 그 지점 바깥쪽 축 위 한 꼭짓점 쪽으로 `spikeConverge`만큼 기울어 털끝들이 모이는 뾰족한 원뿔 다발이 된다.
- 옮기기: 솟는 지점은 손으로 잡아 옮기지 않는다. 털을 빗어 장이 바뀐 결과로만 생기고 옮겨 간다. 빗질은 붓 둘레 벡터를 빗질 쪽으로 섞는다(지점 가까이에서 시작해도 같다). 빗다 보면 영점이 짝(+1과 -1)으로 더 생길 수 있다. 지수 합은 +2 그대로이고, 지수가 0이 아닌 영점이 모두 목표 반경 안에 들어야 정리가 끝난다. 코드로는 `HairyBallBrush.Stroke(앞, 뒤)`로 부른다. 빗질만으로 지점이 옮겨 가는지는 `Assets/Editor/Tests/HairyBallBrushCombTests.cs`(EditMode)가 본다.
- 꼬리 붙잡기: 꼬리 목표 반경 안의 털은 빗질 효과가 `goalHoldFactor`만큼 준다. 들어온 지점이 쉽게 빠져나가지 않는다.
- 칸마다 '너무 느슨, 너무 빡빡, 중간' 세 값을 툴팁에 적었고 에셋은 중간 값이다.

## 털을 모을 곳의 동그라미

픽셀 동그라미 하나가 털을 모을 곳(꼬리 자리, `HairyBallGoal.TailDirection`)에 고정되어 뜬다. 털이 뾰족하게 솟는 지점을 따라다니지 않는다. 공 겉에 붙어 공과 함께 돌고, 처음부터 끝까지(정리가 끝난 뒤에도) 떠 있는다. 플레이어가 솟는 지점을 어디로 모아야 하는지 한눈에 알게 하는 표시이고, 꼬리가 이 동그라미 속에서 나온다. F1로 켜고 끄는 확인용 점과는 따로다.

털을 모을 곳은 얼굴의 정반대편이다. 얼굴의 가운데 방향은 `BallFaceLogic.FaceDirection`(올리지 않은 얼굴 다섯 부분 방향의 평균, 지금 값으로 공 로컬 (0, -0.084, -0.996))이 먼저 정하고, 모을 곳은 그 반대인 `BallFaceLogic.TailDirection`(지금 값 (0, 0.084, 0.996))이다. `HairyBallGoal.TailOf(settings)`가 이 값을 내고 동그라미, 꼬리(`BallCatParts`), 끝 판정, 화살표, 붓의 꼬리 붙잡기, 꼬리 둘레 털이 모두 이 함수를 거친다. 두 씬(HairyBallSandbox, BallCatSandbox)이 같다. 값 에셋의 `tailOppositeFace`(기본 켜짐)가 켜져 있으면 `tailDirection` 칸은 쓰이지 않는다. 얼굴 겹이 없는 고양이 씬만 `HairSurface`가 값 복사본에서 `tailOppositeFace`를 끄고 제 꼬리 방향을 쓴다. 시작할 때는 얼굴이 카메라를 보니 동그라미는 공 뒤쪽이라 보이지 않고, 공을 돌려야(오른쪽 끌기) 보인다. 처음 장의 솟는 지점 둘(`fieldAxis` 두 끝)은 모을 곳에서 74도와 106도쯤 떨어져 있어 처음부터 끝난 것으로 보이지 않는다. 확인은 `Assets/Editor/Tests/TailOppositeFaceTests.cs`(EditMode)다.

- 자리 셈: `Assets/Scripts/HairyBall/Ring/SpikeRingLogic.cs`의 `Visible`이 털을 모을 곳의 방향(공의 로컬), 공의 중심과 돌림과 반지름, 카메라 자리를 받아 보이는 동그라미 목록(0개 또는 1개)을 돌려준다. 그 자리가 카메라에서 보아 공 뒤쪽이면(법선과 카메라 쪽 방향의 각이 85도 이상, 가장자리 여유 5도) 동그라미를 띄우지 않는다. 공을 돌려 앞쪽으로 오면 다시 뜬다.
- 그리기: `SpikeRingLayer`가 매 프레임 `HairyBallGoal.TailDirection`을 읽어 동그라미를 카메라를 보는 사각형으로 한 메시에 다시 놓는다. 중심은 공 겉의 그 자리다(`Lift` 0, 꼬리 뿌리가 공 겉에 있어 띄우지 않는다). 곡면에 눕지 않는다. 목표(`HairyBallGoal`)가 없는 씬에서는 뜨지 않는다.
- 그림: 코드로 만든 21x21 픽셀 Texture2D다(필터 Point). 고리 바깥 지름 19픽셀에 흰 선 한 줄(`LinePixels` 1)뿐이고 외곽선은 없으며 속은 투명하다. 그림 한 픽셀이 화면 픽셀 격자(가로 240칸, 공 지름 81칸쯤) 한 칸쯤이라 가는 선으로 보인다. 끊겨 보이면 `LinePixels`를 2까지 올린다.
- 크기: 고리 속(투명한 구멍) 지름은 공 지름의 `SpikeRingLogic.HoleDiameterPerBall`배이고 지금 값은 0.208이다. 꼬리 뿌리가 그 안에 들어가게 꼬리 뿌리 지름(`BallCatLook.tailRadius` 0.16의 두 배, 공 지름의 0.16)의 1.3배로 잡았다. 너무 느슨 0.32, 너무 빡빡 0.16, 중간 0.208이다. 선 굵기는 공 지름의 0.0122(0.208 / 17)이고, 고리 바깥 지름은 속 지름의 19/17배라 공 지름의 0.2325다(`OuterDiameterPerBall`).
- 겹: 깊이 판정을 꺼 털에 묻히지 않는다(UI/Default 셰이더에 ZTest Always). 재질 renderQueue는 Transparent+20이라 화살표 겹보다 뒤에 그려 그 위에 온다.
- 붙이기: 씬 파일에는 두지 않는다. `SpikeRingBootstrap`이 씬이 열릴 때(AfterSceneLoad와 `SceneManager.sceneLoaded`) `ZeroFinder`를 찾아 'Spike Rings' 오브젝트를 만들어 붙이고, 같은 `ZeroFinder`에 두 번 붙이지 않는다.
- 확인: `Assets/Scripts/HairyBall/Ring/Editor/SpikeRingLogicTests.cs`(EditMode)가 동그라미 자리가 털을 모을 곳의 방향과 같은지, 공을 돌려도 로컬 방향이 그대로인지, 그 자리가 앞쪽이면 보이고 뒤쪽이면 숨는지, 고리 속에 꼬리 뿌리가 들어가는지를 본다.

## 빗과 감정 반응

레퍼런스 영상(pin_gin_e 릴스 '털 난 공은 절대 못 빗는다')처럼 마우스 자리에 얼굴 달린 파란 빗이 뜨고, 작은 감정 반응을 낸다. 파일은 `Assets/Scripts/HairyBall/Comb/` 아래 다섯이고, 그림은 실행 때 코드로 그린다.

- 붙이기: `CombBootstrap`이 처음 씬이 열린 뒤와 씬이 열릴 때마다 `HairyBallBrush`를 찾아, 빗이 없는 브러시에만 화면 위 캔버스 하나를 브러시의 씬에 만든다. 퍼즐 씬이 VNMain에 덧붙어 열려도 붙고, 그 씬이 닫히면 함께 사라진다.
- 빗: `CombArt`가 가로로 넓적한 25x11 픽셀로 그린다. 남색 외곽선 1칸 안에, 위 절반(밝은 하늘색 4줄과 중간 파랑 띠 1줄)이 몸통과 얼굴이고 아래 절반(4줄)이 빗살(남색 바탕에 밝은 세로 줄 12개)이다. 색은 #74D9F5(밝은 몸통, 빗살 줄), #318BD1(중간), #244378(외곽선, 빗살 바탕), 눈과 입 #1A2035, 눈 안 흰 점, 볼 #F28B9B이다. 얼굴은 보통(네모난 눈, 가로줄 입, 분홍 볼), 당황(크게 뜬 눈), 웃음(^ ^ 눈) 셋이다. 필터는 Point다.
- 커서: `CombCursor`가 마우스 자리에 빗을 둔다(빗살 한가운데가 마우스 자리). 너비는 화면의 털공 지름의 약 40%가 되는 정수 배율이라 픽셀이 또렷하다. 빗이 있는 동안 시스템 커서를 숨기고, 빗이 사라지면 되돌린다. 털결 정돈은 `HairyBallBrush`가 하던 대로다.
- 각도: 빗은 마우스가 움직이는 방향에 맞춰 돈다(`CombAngle`, 순수 함수). 빗살 쪽이 앞서고 얼굴 쪽이 뒤따른다. 곧 그림의 '아래'(빗살)가 움직이는 방향을 향하고 긴 변은 그 방향과 직각이다. 처음(아직 움직이지 않았을 때)과 아래로 끌 때 0도(똑바로, 빗살이 아래), 오른쪽으로 끌면 반시계 90도(빗살이 오른쪽), 위로 끌면 180도, 왼쪽으로 끌면 270도다. 빗은 마우스가 움직이는 동안에만 돌고, 마우스가 멈추면 그 각도에서 멈춘다(`CombAngle.Step`, 상태는 `CombTurn`). 이동은 문턱을 넘을 때까지 모았다가 넘으면 그 방향을 목표로 잡는다(문턱은 1920x1080 기준 화면 픽셀로 너무 느슨 2, 너무 빡빡 16, 중간 6, 지금 6이고 화면 높이에 비례한다). 도는 양은 시간이 아니라 그 프레임에 마우스가 움직인 거리에 달려 있다: 한 프레임에 도는 각은 '목표까지 남은 각'과 '1픽셀에 도는 각 × 그 프레임에 움직인 픽셀' 가운데 작은 쪽이다(`DegreesPerPixel`, 1920x1080 기준 너무 느슨 1, 너무 빡빡 30, 중간 4, 지금 4라 22픽셀쯤 끌면 90도를 돈다. 화면 높이에 반비례한다). 그래서 같은 거리를 움직이면 프레임 수와 상관없이 같은 만큼 돌고, 목표를 넘지 않는다. 도는 쪽은 늘 가까운 쪽(180도 이하)이고 왼쪽이나 오른쪽 한쪽으로 정해 두지 않는다. 한 프레임 이동이 0.5픽셀 아래이면 그 프레임에는 돌지 않는다. 곧 마우스가 멈춘 프레임부터 빗은 그 순간의 각도에 서고, 목표 각도까지 마저 돌지 않는다. 멈춘 채로 0.1초가 지나면 모으던 이동과 남은 목표를 버려, 다시 문턱 넘게 움직일 때까지 작은 떨림에도 돌지 않는다. 땀방울, 느낌표, 반짝이는 빗과 함께 돌지 않고 화면 기준으로 똑바로 선다. 확인은 `Assets/Editor/Tests/CombAngleTests.cs`(EditMode)다.
- 느낌표(3x7, #FFF2CE): 이제 스스로 뜨지 않는다. 화면의 느낌표는 다음에 빗을 구역 위의 하나(아래 '다음에 빗을 구역의 느낌표')뿐이다. `CombReactions.ShowExclamation`을 부르면 그 곁에 1초 뜬다(확인용).
- 땀방울(3x5)과 당황 얼굴: 지점을 손으로 잡는 조작을 없애 이제 스스로 뜨지 않는다. `CombReactions.ShowSweat`를 부르면 0.8초 뜬다.
- 십자 반짝이(5x5, #FFF2CE)와 웃는 얼굴: `HairyBallGoal.Cleared` 때 지점 자리와 빗 둘레에 4~5개를 1.2초 띄우고, 그 뒤로 빗은 웃는다.
- 빗질 소리: `CombSound`가 공을 빗는 동안(`HairyBallBrush.IsCombing`이고 마우스가 움직이는 동안) `Assets/Audio/Stage/HairyBall/combBrush.ogg`를 되풀이해 튼다. 멈추거나 손을 떼면 짧게 줄여 끄고, 다시 빗으면 끊긴 자리부터 잇는다. 일시 정지(시간 배율 0)에는 바로 멈춘다. 크기는 설정 화면의 효과음 볼륨을 따른다. 소리, 크기, 켜고 끄는 시간, 멈춤으로 치기까지의 시간은 `Assets/Resources/HairyBall/CombSoundSettings.asset`(Create > BeforeJam > Comb Sound Settings)에서 바꾼다. 빗이 실행 때 만들어져 인스펙터로 에셋을 받을 자리가 없어 Resources에서 읽는다.
- 파티클과 화면 흔들림은 쓰지 않는다. 확인용으로 `CombReactions.ShowExclamation`, `ShowSweat`, `ShowSparkle`와 `CombCursor.PinnedScreenPosition`, `CombCursor.PlaceForCheck(자리, 움직임)`을 부를 수 있다.

## 값 에셋

`Assets/ScriptableObjects/HairyBall/HairyBallSettings.asset`. 길이와 붓 반지름은 구 반지름 1 기준이다. 화면은 1920x1080 기준이다.

| 칸 | 뜻 | 기본값 |
|---|---|---|
| hairCount | 털 다발 수(뿌리 수) | 800 |
| strandsPerBundle | 다발 하나의 가닥 수 | 3 |
| hairLength | 가닥 기본 길이 | 0.38 |
| hairWidth | 가닥 뿌리 너비. 끝 너비는 뿌리의 0.4배다 | 0.05 |
| bundleSpread | 다발 안 가닥 사이 간격 | 0.026 |
| strandCurl | 가닥 끝이 옆으로 휘는 몫(가닥 길이 비율) | 0.3 |
| spikeStrandCount | 털이 뾰족하게 솟는 지점마다 솟는, 둘레 털보다 긴 가닥 수(색은 둘레 털과 같다) | 6 |
| spikeLengthScale | 솟는 가닥 길이 배율(가닥 기본 길이에 곱한다. 0.13을 넘지 않고 기본 길이의 1.25배보다 짧아지지 않는다) | 1.7 |
| spikeDarken | 털이 뾰족하게 솟는 지점 둘레 털의 색 띠를 어두운 쪽으로 미는 값(한가운데 기준). 0이면 밀지 않는다 | 0 |
| spikeFan | 솟는 가닥이 바깥쪽 축에서 벌어지는 몫 | 0.45 |
| spikeWidth | 솟는 가닥 뿌리 너비 | 0.035 |
| bodyMaterial | 몸에 실행 때 입히는 바탕 털 재질 | HairyBallBody.mat |
| furMaterial | 털 가닥 재질 | Assets/Art/HairyBallFur의 가닥 재질 |
| standUpLength | 벡터 길이(평균 비율)가 이보다 짧을수록 털 끝이 법선 쪽으로 선다 | 0.4 |
| swirlRadiusDegrees | 털이 뾰족하게 솟는 지점 둘레 이 각도(도) 안의 털을 굵고 높게 세운다 | 7 |
| swirlWidthScale | 그 지점 둘레 털 너비 배율 | 2.5 |
| swirlHeightScale | 그 지점 둘레 털 높이 배율 | 1.8 |
| spikeConverge | 그 지점 둘레 털끝을 꼭짓점 쪽으로 모으는 몫 0~1. 너무 느슨 0.25, 너무 빡빡 1, 중간 0.6 | 0.6 |
| brushRadius | 붓 반지름(각거리 라디안) | 0.35 |
| brushStrength | 붓 세기 0~1 | 0.6 |
| icosphereSubdivisions | 아이코스피어 세분 | 3 |
| fieldAxis | 처음 장 Cross(축, 법선)의 축 | (0.28, 0.94, 0.19) |
| boundarySamplesPerEdge | 감김수를 잴 때 변마다 샘플 수 | 4 |
| refineDepth | 영점 자리를 좁히는 깊이 | 4 |
| smallVectorThreshold | 이보다 짧은 벡터가 있으면 더 나눠 본다(평균 길이 비율) | 0.05 |
| tailDirection | 꼬리 자리, 구 중심에서 본 방향 | (0, -0.2, -1)을 정규화 |
| goalRadiusDegrees | 꼬리 자리 둘레 이 각도(도) 안에서는 빗질이 덜 먹는다. 정리 끝 판정에는 쓰지 않는다 | 15 |
| gatherAngleDegrees | 털 방향이 꼬리 자리로 가는 방향과 이 각도(도) 안이면 맞는 털 | 45 |
| gatherRegionCount | 공 겉을 나누는 구역 수 | 24 |
| gatherRegionShare | 구역이 빗어졌다고 보는 맞는 털의 비율 | 0.6 |
| gatherPoleDegrees | 꼬리 자리와 정반대 점 둘레 이 각도(도) 안은 세지 않는다 | 12 |
| gatherMinLength | 털이 누워 있다고 보는 가장 짧은 길이(장 평균 길이에 대한 비율) | 0.1 |
| gatherTangleTie | 다음에 빗을 구역을 고를 때, 비율이 가장 낮은 값에서 이 폭 안인 구역들은 비슷하게 헝클어진 것으로 본다 | 0.1 |
| clearAtAchievement | 날것 진행률이 이 값에 닿으면 100%로 보이고 정리가 끝난다. 보이는 진행률은 날것을 이 값으로 나눠 자른 값이다 | 0.9 |
| goalHoldFactor | 꼬리 목표 반경 안에서 빗질 효과를 줄이는 몫 0~1 | 0.6 |
| tailBulge | 정리 끝에 꼬리 둘레 털 길이에 곱하는 배율. 솟는 지점 둘레 배율과 겹치면 큰 것 하나만 쓴다. 에셋 값은 1.25 | 2 |
| tailRadiusDegrees | 털이 부푸는 꼬리 둘레의 각도(도) | 35 |

기본 꼬리 방향은 처음 영점 두 자리(fieldAxis 두 끝)에서 약 117도와 63도 떨어져 있다.

## 진척 셈

진척(달성도)은 구역마다 털을 꼬리 쪽으로 빗었는지로 센다(`HairyBallGoal`). 셈은 영점 찾기가 다시 셀 때(빗질로 장이 바뀐 뒤)만 한다.

- 맞는 털: 장의 정점(표본)마다 털 방향이 그 점에서 꼬리 자리로 가는 겉면 위 방향과 `gatherAngleDegrees`(45도) 안이면 맞는 털이다(`IsTowardTail`). 털이 누워 있지 않은 점(길이가 장 평균 길이의 `gatherMinLength`(0.1)배 이하, 털이 솟는 곳)은 맞지 않는 털이다.
- 구역: 공 겉에 고르게 놓은 방향 `gatherRegionCount`(24)개(피보나치 나선, 공의 로컬 좌표)에 가장 가까운 표본끼리 묶는다(`BuildRegionCenters`, `AssignRegions`). 넓이가 비슷하다. 꼬리 자리와 그 정반대 점에서 `gatherPoleDegrees`(12도) 안의 표본은 어느 구역에도 세지 않는다.
- 빗어진 구역: 구역의 맞는 털 비율이 `gatherRegionShare`(0.6) 이상이다. 이 기준은 날것 진행률의 셈과 다음에 빗을 구역을 고르는 데에만 쓰고, 정리 끝을 막지 않는다.
- 날것 진행률(`RawAchievement`): 구역마다 비율을 0.6에서 자른 값의 평균을 0.6으로 나눈다(`RegionAchievement`). 기준을 넘은 구역의 수가 아니라 구역마다 찬 정도의 평균이다. 모든 구역이 기준을 넘으면 정확히 1이고, 하나라도 못 넘으면 0.999를 넘지 않는다. 흩어진 털도 넷에 하나쯤은 맞는 쪽을 보니, 처음 장의 값을 0%로 삼아 눈금을 편다(`FromStart`).
- 보이는 진행률(`Achievement`, `Progress`)과 정리 끝: 보이는 값은 날것을 `clearAtAchievement`(기본 0.9)로 나눠 0~1로 자른 값이다(`VisibleAchievement`, 날것에 10/9를 곱해 100%에서 자른 것). 화면의 '꼬리 N%', 꼬리 길이, 왜곡과 체력 곡선, 배경 일그러짐이 모두 이 값을 쓴다. 정리 끝은 이 값이 1에 닿는 때, 곧 날것이 0.9에 닿는 때다(`IsClearAt`). 기준을 못 넘은 구역이 남아 있어도 끝난다. 빗질 번짐을 켠 채로는 모든 구역을 기준 위로 올리기가 어려워 이렇게 낮췄다. '꼬리 100%'는 정리가 끝났을 때만 보이고(끝나기 전에는 반올림으로도 99%까지), 한 번 끝나면 그 뒤 털이 흐트러져도 되돌리지 않는다. 끝난 뒤에는 다음에 빗을 구역이 없다(느낌표가 뜨지 않는다).
- 다음에 빗을 구역(`NextRegion`, 셈은 `NextRegionOf`): 아직 빗어지지 않은 구역 가운데 가장 헝클어진 구역, 곧 맞는 털 비율(`RegionShare`)이 가장 낮은 구역이다. 비율이 가장 낮은 값에서 `gatherTangleTie`(0.1) 안인 구역이 여럿이면 비슷하게 헝클어진 것으로 보고 그 가운데 꼬리 자리에서 각거리가 가장 먼 구역을 고른다. 모든 구역이 기준을 넘으면 없다(-1). 느낌표가 제일 뭉친 한 곳을 가리키게 하는 데 쓴다. 예전에는 헝클어진 정도를 보지 않고 꼬리에서 가장 먼 안 빗은 구역이었다.
- 느낌표가 뜨는 자리(`TryGetNextMark`, 셈은 `MarkSpotOf`): 다음에 빗을 구역의 가운데가 아니라, 그 구역에서 아직 꼬리 쪽을 안 향한 털(맞지 않는 털)들 가운데 꼬리 자리에서 가장 먼 쪽 끝이다. 안 향한 털 가운데 꼬리에서 가장 먼 털의 자리 그대로다. 안 향한 털이 구역 전체면 구역의 꼬리에서 먼 쪽 끝이고, 먼 쪽이 빗기면 남은 털 쪽으로(옆으로도) 옮겨 온다. 한때 그 털의 각거리만큼 구역 가운데 줄 위로 간 점에 두었으나, 구역의 양옆에 남은 털에 닿지 않아 꼬리 곁 구역에 붙어 못 깼다(1200번에 0.973). 안 향한 털이 없으면 구역 가운데다. 느낌표 자리에서 꼬리 쪽으로 그은 한 획이 뭉친 털 위를 지나가게 하려는 것이다(구역 가운데에서 그으면 꼬리 쪽 절반만 빗겨 그 구역이 기준에 못 미친 채 느낌표가 붙어 있었다). 구역을 고르는 규칙은 그대로다. 게임의 느낌표(`SpikeExclaim`)와 봇 시험(`TailGatherTests`의 느낌표 봇들)이 같은 이 자리를 쓴다. 빗는 동안 자리가 조금씩 바뀌어도 느낌표는 새 자리가 0.3초 이어진 뒤에만 미끄러져 옮기므로(`SpikeExclaimLogic.Step`) 떨리지 않는다.

## 방향 획

점 결 털(바탕 털과 털결 획) 위에 짧은 픽셀 획(획 전체가 털보다 0.19, 한 단계 반쯤 밝고 뿌리와 끝이 같은 색이다)을 얹어, 털이 어디로 휘었는지를 읽히게 한다(`Assets/Scripts/HairyBall/Strokes/`). 점 결과 점묘 명암, 팔레트, 얼굴, 빗, 동그라미는 그대로이고 그 위에 한 겹을 더한 것이다.

- 헝클어짐: 획마다 값 m을 가진다. 1이면 빗지 않아 뒤섞인 획, 0이면 빗어 가지런한 획이다. 처음엔 모두 1이다. 처음의 장은 매끈한 맴돌이라 장만 따라 그리면 빗기 전에도 가지런해 보이니, 빗었는지를 획마다 따로 기억한다.
- 꼴(`DirectionStrokeLogic`, 순수 함수): 뿌리는 피보나치 격자 260곳(`DefaultCount`)이고, 획은 뿌리에서 시작하는 마디 6개(`TrunkNodes`)의 꺾은선이다. 마디마다 그 자리의 장 방향을 읽어 나아간다.
  - m = 1: 장 방향에서 획마다 고정된 각(±110도 안, `MessyTurnDegrees`)만큼 돌아가 있고, 길이는 0.14~0.22(`MessyLengthMin`, `MessyLengthMax`), 가운데 마디에서 한 번 꺾이고(20~40도, `KinkMinDegrees`, `KinkDegrees`), 셋에 하나(`BranchShare`)는 넷째 마디에서 길이 0.07(`BranchLength`)의 가지가 45도(`BranchDegrees`)로 갈라져 끝이 둘이 된다.
  - m = 0: 장을 따라 흐르는 길이 0.45~0.6(`CombedLengthMin`, `CombedLengthMax`)의 유선이고 꺾임과 가지가 없다. 뿌리 간격보다 길어 이웃 획과 이어져 줄로 읽힌다.
  - 한때 획을 가늘고 짧게(길이 0.08~0.14, 굵기 0.027, 1000곳, 가지 없음, 장은 뿌리에서 한 번) 바꿨으나 털이 잔 점으로 보여 구분되지 않아 위 값으로 되돌렸다.
  - 사이 값은 각과 길이와 솟음을 m에 비례해 섞는다.
- 솟음: 획 전체를 겉에서 0.055(`SurfaceLift`, 누운 털 획의 높이 한도 0.05 바로 위) 띄운다. m = 1인 획은 끝이 그 위로 0.05(`MessyTipRise`) 더 들려 윤곽에서 한두 칸 삐죽 나오고, m = 0인 획은 더 들리지 않아(`CombedTipRise` 0) 윤곽이 매끈하다. 그래서 `HairRenderer`의 보송 획 몫 `FluffShare`는 0으로 내렸다(윤곽의 삐죽함은 이 겹이 맡는다. 위 모습 절의 보송 획 설명은 그 몫이 0.25이던 때의 것이다).
- 굵기: 0.055(`Width`), 끝은 그 0.7배(`TipWidthRatio`)다.
- 빗질: 빗는 동안(`HairyBallBrush.IsCombing`) 빗이 닿은 자리(`HairyBallBrush.CombPoint`)에서 붓 반지름(`brushRadius`에 `DirectionStrokeLayer.CombRadiusScale`을 곱한 값) 안에 뿌리가 든 획을 빗은 것으로 적고(`Touch`), 앞 프레임의 빗 자리와 이번 자리 사이의 호도 붓 반지름의 절반 간격으로 나눠 모두 칠해 빠르게 끌어도 사이 획을 건너뛰지 않는다(`TouchArc`. 두 자리가 1.2 라디안보다 멀면 건너뛴 것으로 보고 이번 자리만 칠한다). 빗은 획의 m은 0.25초(`CombSeconds`)에 걸쳐 0이 된다(`Step`). 한 번 빗은 획은 다시 헝클어지지 않는다. 정리가 끝나면(`HairyBallGoal.IsCleared`) 남은 획도 0.6초(`ClearSeconds`)에 걸쳐 0이 된다.
- 털이 뾰족하게 솟는 지점 둘레: 가지런한 획은 유선을 따라가니 그 지점으로 저절로 모여든다. 그 지점(지수가 0이 아닌 영점)에서 5도(`EndDegrees`) 안에 든 마디에서 선을 끝낸다.
- 그리기(`DirectionStrokeLayer`): 모든 획이 한 메시(획마다 정점 16개, 모두 4160개)이고, 마디를 카메라를 보는 띠 사각형으로 편다. 장의 자식이라 공을 돌리면 같이 돈다. 깊이 판정은 털과 같아 뒤쪽 면은 공에 가려진다. 마디는 장이나 영점이나 m이 바뀐 프레임에만 다시 세고, 띠 정점은 그때와 카메라가 공에 대해 움직인 프레임에만 다시 놓는다. 배열은 한 번만 만든다.
- 색: 새 셰이더는 두지 않았다. 털 가닥 재질(`furMaterial`, `FurStrand.shader`)을 실행 때 베낀 새 재질에서 띠를 미는 값 `_BandShift`를 0.19(`BandShiftBrighter`) 밝은 쪽으로 옮기고, 끝을 밝히는 몫 `_TipLight`를 0(`StrokeTipLight`)으로 둔다. 한 띠가 0.123쯤이라 획 전체가 둘레 털보다 한 단계 반쯤 밝다. 획의 모든 정점에 뿌리 법선과 획마다 고정된 값을 넣고, 정점색 r을 마디마다 뿌리 0에서 끝 1로 넣지만(셰이더는 r에 `_TipLight`를 곱해 띠를 밝힌다. 셰이더는 고치지 않았다) `_TipLight`가 0이라 뿌리와 끝이 같은 색이다. 가장 밝은 띠의 획은 바탕과 같은 #FFE09B다(그보다 밝은 색은 팔레트와 셰이더에 없다). 한때 뿌리를 0.057 어둡게, 끝을 0.27 밝게 두었으나 기준 그림(576590e)과 달라 위 값으로 되돌렸다.
- 붙이기(`DirectionStrokeBootstrap`): 씬이 열릴 때 `HairyBallBrush`가 든 공의 장 아래에 'DirectionStrokes'를 한 번만 붙인다(HairyBallSandbox와 BallCatSandbox). 고양이용 `HairSurface`가 있는 씬에는 붙이지 않는다.
- 확인용: `DirectionStrokeLayer.CombAllForCheck()`(모두 m = 0), `MessAllForCheck()`(모두 m = 1), `AverageMess`. 셈의 확인은 `Assets/Editor/Tests/DirectionStrokeLogicTests.cs`(EditMode)다.

## 화살표 겹

화살표 겹은 기본으로 꺼져 있다(`ArrowGuideLayer.Enabled`, 기본 false). 털의 방향은 위의 방향 획이 보여 준다. 꺼져 있으면 화살표를 만들지도 그리지도 않는다. 코드는 그대로 있어, 씬이 열리기 전에 `ArrowGuideLayer.Enabled = true`로 두면 아래대로 다시 뜬다.

털이 아직 꼬리를 향하지 않은 곳에 픽셀 화살표가 떠서, 어느 쪽으로 더 빗어야 하는지 구 위에서 바로 읽힌다(`Assets/Scripts/HairyBall/Arrows/`).

- 판정(`ArrowGuideLogic`): 자리 p의 '꼬리 쪽 방향'은 p에서 꼬리로 가는 큰 원의 접선이다. 그 자리 털결(장의 접선 성분)과 꼬리 쪽 방향 사이 각이 `ShowAngleDegrees`(60도)보다 크면 켜지고, `HideAngleDegrees`(40도)보다 작으면 꺼진다. 그 사이에서는 앞 상태를 지켜 깜빡이지 않는다.
- 화살표를 두지 않는 곳: 장 벡터가 평균 길이의 0.25배보다 짧은 곳(털이 뾰족하게 솟는 지점 둘레), 꼬리와 그 맞은편에서 12도 안.
- 얼굴 둘레: 씬에 얼굴 겹(`BallFaceLayer`)이 있으면 얼굴 구역 안의 자리에는 화살표를 띄우지 않는다(`ArrowGuideLogic.InZone`). 구역은 `BallFaceLogic.Zone`이 주는 공 로컬의 원뿔로, 가운데는 얼굴 다섯 부분 방향의 평균이고 각반경은 가장 먼 부분(볼, 18도쯤)까지의 각에 여유 8도(`ZoneMarginDegrees`)를 더한 26도쯤이다. 자리 80개 가운데 너덧 개가 빠진다. 얼굴이 없는 고양이 씬에서는 전과 같다.
- 그리기(`ArrowGuideLayer`): 피보나치 격자 자리 80개에 한 변 0.2(구 반지름 1 기준)인 사각형을 구 표면에서 0.08 띄워 접해 눕히고 한 메시로 그린다. 그림은 코드로 만든 11x11 픽셀 화살표(흰 몸, #301F32 외곽선, Point 필터)다. 켜지고 꺼질 때는 0.15초 동안 크기만 바뀐다. 정리가 끝나면 모두 사라진다.
- 겹: 털(가닥 기본 길이 0.38)이 화살표 높이보다 길어, 깊이 판정을 꺼 털 위에 그린다(UI/Default 셰이더에 ZTest Always, 동그라미 겹과 같은 방식). 뒤쪽 반구는 깊이로 가려지지 않으니 자리 법선과 카메라 쪽 방향 사이 각의 코사인이 `FacingCos`(0.2) 이하인 자리는 크기를 0으로 줄여 그리지 않는다. 너무 느슨 0, 너무 빡빡 0.5, 중간 0.2다.
- 붙이기: 씬에 두지 않는다. `ArrowGuideBootstrap`이 씬이 열릴 때 `SphereField`마다 자식 `ArrowGuide`를 한 번만 붙인다.
- 값은 두 파일의 상수다. 상수마다 '너무 느슨, 너무 빡빡, 중간' 세 값을 주석에 적었다.

## 게임을 얹을 자리

- `SphereField.Vectors`: 정점마다 털 방향 벡터. `SphereField.Changed`가 장이 바뀐 것을 알린다.
- `ZeroFinder.Zeros`: 영점 목록(로컬 단위 구 위 자리 `position`, 지수 `index`). `ZeroFinder.IndexSum`은 지수 합, `ZeroFinder.Found`는 다시 센 뒤 알린다.
- `HairyBallGoal.ProgressChanged`(진척 0~1)와 `HairyBallGoal.Cleared`(정리 끝, 한 번). `Progress`, `IsCleared`, `FarthestDegrees`로 지금 값을 읽는다. `Achievement`(달성도 0~1), `TailShown`(보이는 꼬리 길이 몫), `TailPopped`(꼬리가 다 자란 순간 한 번)도 있다.
- 달성도는 '구역마다 꼬리 쪽으로 빗었는가'다. 셈은 아래 '진척 셈' 절에 있다. 화면의 '꼬리 N%', 꼬리 길이, 정리 끝 판정이 보이는 진행률(날것 / `clearAtAchievement` 0.9) 하나를 읽고, 그 값이 1이 되면(날것 0.9) 정리가 끝난다. 날것은 `RawAchievement`로 읽는다. 털이 솟는 지점과 꼬리의 각거리(`FarthestDegrees`)는 확인용일 뿐 판정에 쓰지 않는다. 확인은 `Assets/Editor/Tests/TailGatherTests.cs`(EditMode)다.
- 구역 값: `HairyBallGoal.RegionCount`(구역 수), `RegionCenter(i)`(구역 가운데 방향, 공의 로컬 좌표), `RegionShare(i)`(꼬리 쪽을 향한 털의 비율 0~1), `IsRegionCombed(i)`(빗어졌는지), `NextRegion`(다음에 빗을 구역의 번호, 없으면 -1)과 `TryGetNextRegion(out 방향)`, `RegionsChanged`(다시 센 뒤 알림). 다음에 빗을 구역은 아직 빗어지지 않은 구역 가운데 가장 헝클어진(비율이 가장 낮은) 구역이고, 비슷한 구역이 여럿이면 그 가운데 꼬리 자리에서 가장 먼 구역이다.

`HairyBallGoal`은 씬에 두지 않는다. `HairyBallBootstrap`이 실행 때 찾고, 없으면 붙여 잇는다.

## 퍼즐로 쓰는 법

VN의 `<<puzzle N>>`이 퍼즐 씬을 연다. 정리가 끝나도(달성도 100%) 바로 닫히지 않는다. 플레이어가 꼬리를 충분히 당긴 뒤(아래 '클리어 뒤 꼬리 당기기'. 꼬리는 뽑히지 않는다) 1초(`TailPullLayer.FinishDelaySeconds`) 뒤에 `HairyBallGoal`이 `PuzzleFlow.IsRunning`을 보고 `PuzzleFlow.Finish(true)`를 불러 VN으로 돌아간다. 꼬리 당기기가 꺼져 있거나(`tailPullEnabled`) 꼬리가 없는 씬에서는 예전처럼 정리가 끝나고 꼬리가 다 자란 뒤(늦어도 1.5초 뒤) 닫힌다. 퍼즐로 열리지 않았으면(샌드박스) 화면 글에 '정리 끝'만 보인다.

## 클리어 뒤 꼬리 당기기

달성도가 100%에 닿으면(`HairyBallGoal.IsCleared`) 왼쪽 끌기는 빗기가 아니라 꼬리 당기기가 된다(`Assets/Scripts/HairyBall/Cat/TailPullLayer.cs`, 셈은 `TailPullLogic.cs`). 공은 스스로 돌지 않는다. 꼬리는 얼굴 반대편에 있으니 플레이어가 오른쪽 끌기로 공을 돌려 꼬리를 찾는다. 오른쪽 끌기와 휠은 클리어 뒤에도 그대로다.

- 잡기: 화면에 보이는 꼬리의 가운데 선(뿌리에서 끝)에서 꼬리 굵기의 `tailPullGrabScale`(1.5)배 안을 왼쪽 단추로 누르면 잡힌다. 꼬리 뿌리가 공 뒤쪽이면 공의 화면 원 안은 가려진 곳이라 잡히지 않는다. 꼬리가 카메라를 똑바로 보거나 등져 화면에서 길이가 2픽셀보다 짧을 때도 잡히지 않는다.
- 당기기: 잡은 채 끌면 꼬리 끝이 포인터를 따라오고, 뿌리는 공에 붙은 채 꼬리가 그 끝까지 늘어나 이어진다. 당긴 양은 꼬리 가운데(잡은 때 쉬던 꼬리의 뿌리와 끝 사이 가운데)에서 꼬리 끝(포인터 자리)까지의 거리다. 방향은 보지 않고 어디를 잡았든 같다. 그 거리가 화면 높이의 `tailPullDistance`(0.45)에 닿으면 당긴 양이 1이다. 화면 가장자리에 닿은 것은 따로 치지 않는다.
- 충분히 당김(클리어): 당긴 양이 1에 닿은 순간이 클리어다(한 번만, `TailPullLayer.PulledOut`, `IsOut`. 코드 이름의 Out은 '충분히 당김'을 뜻한다). 꼬리는 뽑히지 않는다. 꼬리 뿌리에서 효과가 한 번 크게 터지고 `HairyBallGoal.FinishAfterPull`이 불려 1초 뒤 미니게임이 끝난다. 꼬리는 놓은 고무줄처럼 탄성으로 제자리에 돌아간다: 쉬는 자리를 조금 지나쳤다가 `tailPullReturnSeconds`(0.6초)에 걸쳐 멎는다.
- 놓기: 충분히 당기기 전에 놓으면 같은 탄성으로 약하게 제자리에 돌아가고 클리어되지 않는다. 되돌아가는 중에 다시 잡을 수 있다.
- 꼬리가 아닌 곳을 왼쪽으로 끌면 예전처럼 털이 빗긴다. 클리어는 되돌아가지 않는다. 빗질 입력은 꼬리를 잡고 있는 동안만 막는다(`HairyBallBrush.InputBlocked`).
- 알림 효과: 100% 뒤 충분히 당길 때까지 꼬리의 가운데와 끝 사이에서 픽셀 효과 `collect-burst`(`Assets/ScriptableObjects/Effects/TopDown/`)가 작게(`tailPullHintSize` 1.1), 느리게(`tailPullHintSpeed` 0.7), 0.5초씩 쉬며(`tailPullHintPause`) 되풀이된다. 꼬리와 함께 움직인다. 충분히 당긴 순간에는 같은 효과가 꼬리 뿌리에서 크게(`tailPullBurstSize` 2.6) 한 번 터진다. 둘 다 월드에 놓인 스프라이트라 픽셀 처리 앞에 그려진다. `tailPullEffect`를 끄면 둘 다 나오지 않는다.
- 조작 안내 글: 클리어 뒤 맨 아래 줄(`ControlsLabel`)이 '왼쪽 끌기: 꼬리 당기기 / 오른쪽 끌기: 돌기 / 휠: 가깝게'로 바뀐다.
- 붙이기: 씬에 두지 않는다. `BallCatBootstrap`이 꼬리(`BallCatParts`)를 붙이는 공에 함께 붙인다. 1층과 2층이 같은 코드를 쓴다.
- 입력 대신 부르기: `TailPullLayer.Begin(화면 자리)`, `Drag(화면 자리)`, `End()`. 값은 `IsActive`, `IsGrabbing`, `Pulled`, `IsOut`으로 읽는다. 셈의 확인은 `Assets/Editor/Tests/TailPullLogicTests.cs`(EditMode)다.
- 값은 `HairyBallSettings` 맨 끝 '꼬리 당기기' 덩어리에 있다.

1. 퍼즐 1번은 이제 이 씬이 아니라 `BallCatSandbox`를 연다(`PuzzleFlowSettings`의 floor1Scene, 아래 '1층과 2층 고양이'). 이 씬은 빌드 목록에 남아 있고 샌드박스로 혼자 열 수 있다. floor1Scene을 `HairyBallSandbox`로 되돌리면 다시 이 씬이 열린다.
2. 이 씬은 그때 VN 위에 더해 열리니 EventSystem은 VN 것을 쓴다.

이 씬의 뿌리는 넷이다(씬 파일 전체를 읽어 확인): Main Camera(Camera, AudioListener, URP 카메라 값, OrbitCamera), Directional Light, Ball(SphereCollider, SphereField, HairRenderer, HairyBallBrush, ZeroFinder, HairyBallBootstrap, 자식 Body), Canvas(Screen Space Overlay, CanvasScaler, GraphicRaycaster, ZeroHud, 자식 ZeroLabel과 ControlsLabel).


## 정리 끝과 꼬리 소리

`TailSounds`(`Assets/Scripts/HairyBall/Cat/TailSounds.cs`)가 정리 끝부터 꼬리를 충분히 당길 때까지 소리를 낸다(꼬리는 뽑히지 않는다). 꼬리 당기기 층과 함께 `BallCatParts.Attach`가 공에 붙인다. 값은 `Assets/Resources/HairyBall/TailSoundSettings.asset`(Create > BeforeJam > Tail Sound Settings)이다.

- 정리 끝(`HairyBallGoal.Cleared`): 배경음을 짧게 줄여 멈추고(`stopBgmOnClear`) `tailClear.ogg`를 한 번 낸다. 곡조가 있는 소리라 배경음 피아노와 겹치면 지저분해서 멈춘다(2026-12-19 사용자가 끄는 판과 4분의 1로 줄이는 판의 영상을 보고 끄는 쪽을 골랐다). VN으로 돌아가면 `PuzzleCommand`가 기본 배경음을 다시 튼다.
- 꼬리가 다 자람(`HairyBallGoal.TailPopped`): `tailPop.ogg`를 한 번 낸다. 꼬리는 얼굴 반대편이라 정면에서 안 보이므로, 이 소리가 꼬리가 나왔다고 알린다.
- 꼬리 당기기: 잡은 동안 `tailStretch.ogg`를 처음부터 틀고, 당긴 양이 `stretchStillGrace`(0.1초)보다 오래 늘지 않으면 줄여 멈췄다가 다시 당기면 잇는다. 음높이는 당긴 양 0에서 1까지 0.9배에서 1.4배로 오른다. 놓거나 충분히 당겨지면 멈춘다.
- 충분히 당긴 순간(`TailPullLayer.PulledOut`): `tailPullOut.ogg`를 크기 0.71(-3 dB)로 한 번 낸다(2026-12-19 사용자가 영상을 보고 줄이라고 했다).
- 한 번 내는 소리는 `SoundManager.PlaySfx(소리, 크기)`로 효과음 갈래에 낸다. 당기는 소리는 제 AudioSource라 효과음 볼륨과 전체 볼륨을 곱한다(믹서가 있으면 SFX 그룹).
- 소리 넷은 2026-12-19 사용자가 Freesound CC0 후보 24개의 미리듣기에서 골랐다. 출처는 `docs/third-party.md`.

## 별똥별 소리

`MeteorTangle`(별똥별, 처음 빗은 뒤 8초마다 하나)이 날아오기 시작할 때 `meteorFly.ogg`를, 공에 닿는 순간 `meteorLand.ogg`를 한 번씩 낸다. 소리와 크기는 `Assets/Resources/HairyBall/MeteorSoundSettings.asset`이고, 8초마다 나므로 날아오는 소리(0.35)를 닿는 소리(0.85)보다 작게 두었다. 닿는 소리는 처음 0.8로 넣었다가 배경음에 묻힌다는 사용자 말(2026-12-19)에 약 7 dB 키우고, 살짝 더 키우라는 말에 리미터로 평균을 약 2.5 dB 더 올렸고, 게임에서 들어 본 뒤 살짝 줄이라는 말에 크기를 1에서 0.85(약 -1.4 dB)로 내렸다. 날아오는 소리는 1.15초로 잘라 0.75초부터 잦아들게 해, 1초 비행 동안 이어지다 닿을 때쯤 사그라든다. 2026-12-19 사용자가 Freesound CC0 후보 15개의 미리듣기에서 날아오는 소리로 「Shooting Star 4」, 닿는 소리로 「Cartoon Boink」를 골랐다. 출처는 `docs/third-party.md`.

## 공간의 왜곡과 시간 제한

털난 공 화면에서 지는 길은 하나다. 시간 제한 1분(`timeLimitSeconds` 60초)이다. 처음 공을 빗은 순간(왼쪽 끌기 빗질이 공에 닿은 때)부터 시간이 흐르고, 60초가 다 되면 게임오버다. 클리어하면 시간이 멈춘다. 공간의 왜곡은 배경을 일그러뜨릴 뿐 시간을 깎지 않는다(예전에는 왜곡이 체력을 깎았다).

- 왜곡 정도(`Assets/Scripts/HairyBall/Warp/WarpLevel.cs`, 셈은 `WarpLevelLogic`): 0~1의 값 하나. 진행도(`HairyBallGoal.Achievement`)를 값 에셋의 곡선 `warpByProgress`에 넣어 얻는다. 처음 곡선은 양 끝(0~0.05, 0.95~1)이 안전 구역이라 정확히 0, 0.05와 0.95에서 계단, 평평한 단(0.05~0.3, 0.7~0.95) 0.45, 0.3에서 둥글게 올라 가운데 0.5에서 꼭대기 1, 0.7까지 둥글게 내려오는 언덕이다. 좌우가 대칭이다. 절반쯤 정돈됐을 때 가장 심하고, 다 되어 가면(0.95부터) 0이다. 곡선은 Unity에서 바꿀 수 있고, 키를 모두 지우면 처음 곡선으로 돌아간다.
- 안전 구역(진행도 0~0.05, 0.95~1): 왜곡이 0이라 배경이 전혀 휘지 않는다.
- 배경 일그러짐과 같은 값: 방 그림 배경이 일그러지는 세기(`BallBackdropWarp.WantedLevel`)는 `WarpLevel.Level`을 그대로 쓴다. 배경은 그 값을 한 번 더 늦추지 않는다. 왜곡 층이 없거나 `warpHealthEnabled`가 꺼져 있으면 배경은 옛 셈(`BackdropWarpLogic.LevelFor`, 같은 꼴을 식으로 쓴 것)으로 진행도에서 따로 센다. `backdropWarpEnabled`를 끄면 어느 쪽이든 배경은 휘지 않는다.
- 털을 한 번도 건드리지 않았으면 왜곡은 0이다. 빗질이 장을 바꾼 뒤(`SphereField.Changed`)부터 곡선 값을 쓴다. 정리가 끝나면 0으로 풀린다.
- 읽는 길: `HairyBallBootstrap.Warp.Level`(부드럽게 따라간 값, `warpFollowSeconds` 0.2초)과 `Warp.Raw`(그 전의 값). 씬에서 찾을 때는 `FindFirstObjectByType<WarpLevel>()`.
- 시간 제한(`PlayerHealth.cs`, 셈은 `PlayerHealthLogic`. 클래스 이름은 체력이던 때의 것 그대로다): 처음 빗은 뒤(`WarpLevel.Touched`: 빗질 `HairyBallBrush.Stroke`가 공에 닿아 장의 신호 `SphereField.Changed`가 울린 때. 오른쪽 끌기 돌리기나 씬이 열릴 때 장이 만들어지는 것으로는 시작하지 않는다)부터 지난 시간이 쌓인다(`Elapsed`). 빗기 전에는 흐르지 않는다. 남은 시간은 `Health`(= `timeLimitSeconds` - 흐른 시간), 그 몫은 `Fraction`이다. 한도는 값 에셋의 `timeLimitSeconds`(60초, 두 값 에셋이 같다)다.
- 60초가 다 되면 퍼즐로 열렸을 때만 `PuzzleFlow.Finish(false)`를 한 번 부른다. 혼자 연 씬에서는 0에서 멈춘다. 클리어하면(`HairyBallGoal.IsCleared`) 시간이 멈추고 실패도 부르지 않는다. 상태는 컴포넌트에만 있어, 지고 다시 열면 가득 찬 채 처음부터다.
- 이제 쓰지 않는 값: `playerHealthTotal`과 `warpDrainPerSecond`. 왜곡에 따라 체력이 줄던 때의 값이고 지금은 어디서도 읽지 않는다.
- 화면: 오른쪽 위에 '시간' 글자와 막대(남은 시간의 몫). 화면 글의 캔버스에 실행 때 만든다.
- 남은 시간 경고: 빗기 시작한 뒤 남은 시간이 `timeWarnSeconds`(10초) 이하가 되면 막대의 채움이 평소 색과 붉은 주황(#D85D45) 사이를 부드럽게(코사인) 오간다. 초당 `timeWarnBlinkHz`(1번), 남은 `timeWarnFastSeconds`(3초)부터 `timeWarnFastBlinkHz`(2번)이다. 클리어하거나 0이 되면 멈춘다. 처음에는 색을 한 프레임에 바꾸고 켜질 때 막대를 1.1배로 튀게 했는데, 경박해 보인다는 말에 부드럽게 바꾸고 크기 변화(`timeWarnPulse`)는 0으로 두었다(2026-12-19). '시간' 글자는 흰색 그대로 둔다: 붉게 바꾸면 뒤 배경과 섞여 읽히지 않았다(같은 날 캡처). 셈은 `PlayerHealthLogic.IsWarning`, `WarnPhase`다.
- 남은 시간 경고 소리: 경고 중 막대가 가장 붉어질 때마다(경고가 시작될 때와 깜빡임이 한 바퀴 돌 때) 째깍과 똑딱을 번갈아 한 번씩 낸다(`PlayerHealth`). 10초 동안 13번이다. 소리와 크기(0.8)는 `Assets/Resources/HairyBall/TimeWarnSoundSettings.asset`이다. 사용자가 2026-12-19 후보 아홉 가운데 「Tick Tock Clock 01」을 골랐다. 경고가 시작되면 배경음을 0.5초에 걸쳐 0.3배(약 -10 dB, `bgmDuck`, `bgmDuckSeconds`)로 줄이고 퍼즐 씬이 닫힐 때까지 그대로 둔다(`SoundManager.BgmDuck`, 설정의 볼륨과 따로 곱하는 배율). 1초 간격의 째깍이 곡의 박자와 맞지 않아 섞이면 어수선할 수 있다고 2026-12-19 사용자와 보았다.
- 확인: `Assets/Editor/Tests/OneMinuteLimitTests.cs`와 `WarpHealthTests.cs`(EditMode).
- 시작 전 안내(`Assets/Scripts/HairyBall/MinigameGuide.cs`): 미니게임이 열리면 화면 가운데 판(1920x1080 기준 1320x330, 잼 글꼴)에 안내 세 줄(삐죽 서는 점은 없앨 수 없으니 동그라미로 모은다, 느낌표의 뜻, 동그라미의 뜻)과 닫는 법을 띄운다. 왼쪽 클릭, Space, Enter로 닫힌다. 떠 있는 동안과 닫은 클릭을 놓을 때까지 붓이 빗지 않으므로(`HairyBallBrush.GuideBlocked`) 시간은 위 그대로 처음 빗은 순간부터 흐른다. 이번 실행에서 같은 판(같은 퍼즐 번호, 혼자 연 씬은 씬 이름)을 다시 열면 띄우지 않는다. 글과 값은 그 파일 한 곳에 있다. `HairyBallBootstrap`이 붙인다.
- 끄기: 값 에셋의 `warpHealthEnabled`. 두 층 모두 `HairyBallBootstrap`이 붙이니 HairyBallSandbox와 BallCatSandbox에서 같이 돈다.

## 1층과 2층 고양이

1층과 2층 고양이는 둘 다 `Assets/Scenes/BallCatSandbox.unity`다(`PuzzleFlowSettings`의 floor1Scene과 floor2Scene). 털난 공(HairyBallSandbox의 복사본, 값 에셋 `BallCatSettings.asset`)에 귀와 꼬리를 코드로 붙인 공 모양 고양이다. 빗질, 목표 판정, 느낌표, 동그라미, 꼬리 자라기는 털난 공과 같은 코드로 돈다.
생김새는 층 번호로 갈린다(`BallCatLook.ForFloor`, `BallCatParts`의 `BallCatBootstrap.Attach`가 `PuzzleFlow.Number`를 읽는다): 1층은 기본 고양이(Default), 2층은 날씬한 고양이(Slim: 몸이 조금 작고 귀가 길고 꼬리가 길고 가늘다). 퍼즐로 열지 않고 씬을 혼자 열면 Default다.
털난 공만 고친 것(`HairyBallSandbox.unity`, `HairyBallSettings.asset`)은 1층에 나오지 않으니 `BallCatSandbox.unity`와 `BallCatSettings.asset`에도 같이 넣는다.
Tripo 모델과 `HairyCatSandbox.unity`, `Assets/Scripts/HairyCat/`는 생김새의 본보기로만 남긴다. 아래 글은 그 본보기 씬의 설명이다.

`Assets/Scenes/HairyCatSandbox.unity`. 계산은 1층과 같은 구에서 그대로 돌리고, 털만 Tripo 고양이 몸 겉에 그린다.

- 뿌리 CatHairBall: SphereCollider(반지름 1), SphereField, HairRenderer, HairyBallBrush, ZeroFinder, HairSurface. 구 메시는 두지 않아 구는 보이지 않는다. HairyBallBootstrap 대신 `HairSurface`가 같은 차례로 잇고, HairyBallGoal과 TailFluff, 공용 RasterRendererSwitch(Pixel)를 실행 때 붙인다.
- 구 자리: 시작할 때 몸통 파트(`tripo_part_0`) 경계 상자의 가운데에 놓고, 반지름은 그 상자의 가장 긴 반쪽 길이다.
- 털 자리(`Assets/Scripts/HairyCat/HairSurface.cs`): 구 방향마다 몸 가운데에서 그 방향 먼 점에서 가운데로 광선을 쏘아 파트 MeshCollider에 처음 닿는 점과 법선을 구해 둔다. `HairRenderer`는 `surface` 칸이 있으면 세 층 털의 다발마다(뿌리 하나의 가닥 정점 모두)와 솟는 가닥마다 `surface.Place`를 불러, 구 위에서 셈한 정점과 법선을 그 점으로 옮기고 구 방향을 법선으로 돌리는 회전으로 눕힌다. 솟는 가닥은 자리가 움직이니 부를 때마다 광선을 새로 쏜다.
- 성긴 곳: 구 방향 뿌리는 겉이 몸 가운데에서 멀수록, 광선이 비스듬히 닿을수록 성기게 놓인다(귀, 꼬리). 그런 뿌리의 다발을 거리 / sqrt(cos)배로, `sparseScaleMax`(기본 1.8)까지 키워 빈 곳을 덮는다. 뿌리 수는 늘리지 않으며, 광선이 처음 닿지 않는 뒷면(꼬리 아래쪽, 귀 뒤)에는 털이 없다.
- 동그라미: `SpikeRingLayer`가 같은 오브젝트나 부모에서 `HairSurface`를 찾으면 `RingPoint`로 동그라미를 구 위가 아닌 같은 방향의 고양이 겉 위에 띄운다. `Project`는 구 위 방향을 받아 겉의 자리와 법선(월드)을 돌려준다.
- 화살표: `ArrowGuideLayer`가 장 오브젝트에서 `HairSurface`를 찾으면 화살표 사각형마다 `ArrowQuad`를 불러, 구 위가 아닌 같은 방향의 고양이 겉에서 0.08 띄워 겉의 접평면에 눕힌다. 털 없는 파트(눈, 코, 수염) 위의 화살표는 그리지 않는다. 판정은 구 위 그대로다.
- 확인용 점: `HairSurface`가 `DebugMarkersToggle`을 붙여 영점 표지와 초록 꼬리 목표 표지를 평소에 숨긴다. F1로 켠다.
- 꼬리 목표 반경: `HairSurface.goalRadiusDegrees`(기본 22)를 값 복사본에 넣는다. 0이면 값 에셋의 15를 그대로 쓴다.
- 털 없는 파트: `hairlessParts`에 이름을 적는다. 비워 두면 머리 꼭대기에 닿지 않는 작거나 가는 파트(눈, 코, 수염)를 크기로 가린다. 몸통, 꼬리, 귀에는 털을 둔다.
- 빗질: 붓의 광선은 보이지 않는 구만 맞는다. 고양이 파트는 Ignore Raycast 층에 두어 가리지 않는다. 화면에서 고양이 겉을 누른 자리와 구 위 자리는 몸이 구에서 벗어난 만큼 어긋난다.
- 꼬리 목표: `tailDirection`이 0이면 꼬리 파트(`tripo_part_1`) 메시에서 몸 가운데와 가장 먼 점 쪽을 꼬리 방향으로 잡아 값 복사본에 넣는다. 1층 값 에셋은 바뀌지 않는다.
- 정리 끝(`TailFluff.cs`): `HairyBallGoal.Cleared`가 오면 꼬리 둘레 털을 0.6초 동안 1.6배까지 부풀린다. 퍼즐을 끝내는 일은 1층과 같이 `HairyBallGoal`이 한다.
- 빌드에서 쓰려면 고양이 모델의 Read/Write가 켜져 있어야 한다(실행 때 MeshCollider를 붙이고 꼬리 끝을 메시에서 읽는다).



이 씬의 EventSystem: 이 씬에는 EventSystem이 없으니 VN 위에 열려도 둘이 되지 않고, 따로 끄는 스크립트도 두지 않는다. AudioListener는 카메라를 꺼도 켜진 채라서, VN 위에 열리면 `PuzzleCommand`가 이 씬 Main Camera의 것만 남기고 VN 쪽 것을 꺼 두었다가 닫힐 때 되돌린다. 혼자 열 때는 이 씬의 것이 그대로 들린다. 카메라는 Skybox로 화면 전체를 그린다.

## 얼굴

털난 공(HairyBallSandbox)의 공 앞면에 픽셀 얼굴이 있다. 눈 둘, 입, 볼 둘이다. 고양이 씬에는 붙지 않는다(고양이는 제 얼굴이 있다).

- 자리(`Face/BallFaceLogic.cs`, 순수 함수): 부분마다 공 로컬의 방향이 상수라 공을 돌리면 얼굴도 같이 돈다. 처음에는 카메라 쪽(로컬 -z)을 본다. 눈은 (±0.24, -0.02), 입은 (0, -0.17), 볼은 (±0.30, -0.165)이고 z는 단위 구가 되게 채운다. 왼볼 바깥 끝에서 오른볼 바깥 끝까지가 화면에 보이는 공 지름의 절반쯤(0.49, `FaceWidthPerDiameter`)이다.
- 얼굴이 먼저, 꼬리가 그 반대: 얼굴 자리는 꼬리 값에 기대지 않는다. 얼굴의 가운데 방향 `BallFaceLogic.FaceDirection`의 정반대가 털을 모을 곳(`BallFaceLogic.TailDirection`)이다. 예전에는 꼬리가 입 아래 3.8도에 있어 얼굴을 8.2도 올렸지만, 지금은 꼬리가 공 반대편이라 올리지 않는다(`RaiseDegrees`가 0). 얼굴은 기준 그림의 자리(앞면 가운데)에 그대로 있다. 꼬리를 얼굴 12도 안에 따로 줄 때 올리는 순수 함수(`RaiseDegrees`, 위 끝 15도)는 남아 있다.
- 한 덩어리(`BallFaceLogic.Frame`, `BallFaceLogic.Quad`, 순수 함수): 눈 둘(반짝이까지), 입, 볼 둘의 사각형은 모두 얼굴의 한 틀을 따른다. 틀은 공의 돌림 그대로의 오른쪽(로컬 +x), 위쪽(로컬 +y), 앞(로컬 -z)이다. 그래서 공을 어떻게 돌려도 두 눈을 잇는 줄과 입의 가로가 나란하고, 볼은 늘 눈의 아래 바깥에, 반짝이는 두 눈의 같은 구석(얼굴의 왼쪽 위)에 있다. 얼굴이 옆으로 가면 사각형들이 함께 눕혀 보여 가로가 좁아진다. 예전에는 사각형을 카메라의 오른쪽과 위쪽으로 세워(화면을 보는 사각형), 공을 돌리면 조각의 자리만 따라 돌고 조각 자체는 화면에 똑바로 선 채라 눈, 입, 볼이 따로 놀아 보였다. 처음 모습(얼굴이 앞)은 전과 같다(카메라가 8도 내려다보는 만큼 조각의 세로가 1%쯤 줄지만 한 칸에 못 미친다).
- 보이는지: 조각마다 따로가 아니라 얼굴 한 장으로 정한다. 얼굴의 앞 방향이 카메라 쪽에서 80도 넘게 벌어지면 다섯 조각을 함께 그리지 않는다(`BallFaceLogic.Place`가 주는 `visible`은 다섯 부분에서 같은 값이다).
- 그리기(`Face/BallFaceLayer.cs`): 부분마다 `BallFaceLogic.Quad`가 준 사각형(얼굴의 면에 누운 사각형)을 공 겉에서 0.14 띄워 한 메시로 매 프레임 놓는다. 그림은 코드로 만든 22x9칸 Texture2D(Point 필터)다. 눈 7x9칸(모서리를 깎은 어두운 `#1A2035` 점에 흰 반짝이 2x2칸), 입 8x3칸(양 끝이 올라간 선), 볼 5x4칸(모서리를 깎은 분홍 `#F28B9B` 점). 한 칸은 공 반지름의 0.0245배로 화면 1.2칸쯤이다. 표정이 공에서 드러나게 조각을 처음(눈 4x5칸, 입 4x1칸, 볼 3x2칸, 한 칸 0.027배)의 1.8배쯤으로 키운 값이다.
- 차례: UI/Default 셰이더에 깊이 판정을 꺼 털 위에 그린다. renderQueue는 2990이라 털, 방향 획, 솟는 털(모두 깊이 판정을 하는 불투명 차례 2000)보다 뒤에 그려 그 위에 오고, 동그라미(3020)와 화살표보다는 아래에 온다.
- 붙이기(`BallFaceBootstrap`): 씬이 열릴 때 `HairyBallBrush`(없으면 `ZeroFinder`)가 있고 형 이름이 `HairSurface`인 컴포넌트가 없으면 'Ball Face' 오브젝트를 만들어 붙인다. 같은 공에 두 번 붙이지 않는다.

## 공 모양 고양이

고양이는 털난 공 그대로에 귀 둘과 꼬리를 코드로 붙여 만든다. 뽑은 3D 모델은 쓰지 않고 본보기로만 본다. 털과 빗질은 털난 공의 것을 그대로 쓴다.

- 생김새 값(`Cat/BallCatLook.cs`): 길이는 공 반지름을 1로 본 값이다. 본보기 셋은 부를 때마다 새 묶음을 준다. `tint`(무늬 색)는 자리만 있고 아직 쓰지 않는다.

| 값 | 뜻 | Default | Chubby | Slim |
| --- | --- | --- | --- | --- |
| `bodyScale` | 몸 크기 배율 | 1 | 1.15 | 0.9 |
| `earHeight` | 귀 높이 | 0.42 | 0.32 | 0.56 |
| `earRadius` | 귀 밑면 반지름 | 0.26 | 0.24 | 0.22 |
| `earSpreadDegrees` | 두 귀가 꼭대기에서 좌우로 벌어진 각 | 32 | 38 | 26 |
| `earTiltDegrees` | 귀가 앞(-z)으로 기운 각 | 8 | 6 | 10 |
| `tailLength` | 꼬리 길이 | 0.9 | 0.6 | 1.25 |
| `tailRadius` | 꼬리 뿌리 반지름 | 0.16 | 0.22 | 0.11 |
| `tailCurl` | 꼬리 끝이 위로 말리는 정도 | 0.5 | 0.35 | 0.7 |

- 셈(`Cat/BallCatLogic.cs`, 순수 함수): 귀 방향은 꼭대기(+y)에서 좌우로 벌리고 앞으로 기울인 단위 벡터다. 귀는 원뿔이다: 밑면 둘레 12각, 끝 아래(높이의 82%)에 작은 고리 하나, 꼭짓점 하나라 귀 하나에 정점 25개, 두 귀 한 메시에 50개다. 밑면 가운데는 구 겉에서 0.08 안에 묻힌다. 꼬리의 몸통은 마디 8개, 둘레 8각의 대롱이다(정점 73개). 꼬리 방향으로 뻗다 끝이 위(+y 쪽)로 말린다. 뿌리는 구 겉에서 0.1 안에 묻힌다. 이 대롱은 털 올 속에 숨는 속심이고, 꼬리의 꼴과 겉은 아래 '털 꼬리'가 정한다.
- 털 꼬리(`Cat/TailFurLogic.cs`, 순수 함수): 꼬리는 매끈한 대롱이 아니라 털 뭉치로 보인다.
  - 굵기 윤곽(`TailFurLogic.Width(값, 길이 몫)`, `BallCatLook.tailRadius`에 곱하는 배율): 뿌리는 `tailFurRootWidth`(1.5)로 넓게 퍼져 공의 털이 동그라미 안에서 모여 솟은 것처럼 공과 이어지고(퍼짐은 길이 몫 0.22에서 사라진다, `FlareLength`), 길이 몫 `tailFurMidAt`(0.45)에서 `tailFurMidWidth`(1.2)로 복슬하게 굵고, 끝은 `tailFurTipWidth`(0)로 뾰족하게 모인다(가운데에서 끝으로는 지수 1.4의 곡선, `TipPower`). 굵기가 같은 대롱과 둥근 끝은 없다.
  - 속심: 몸통 대롱의 굵기는 윤곽의 `tailFurCoreShare`(0.6)배라(`CoreWidth`) 올에 가려 윤곽으로 드러나지 않는다. 끝 고리는 윤곽 배율 0.08(`CoreTipFloor`) 아래로 줄지 않고, 끝 점은 그 고리 반지름의 2.5배(`BallCatLogic.TailTipReach`)만큼 나가 뾰족하다.
  - 올: 꼬리 겉에 올 `tailFurStrandCount`(420)개를 세운다. 올은 공의 털 획과 같은 짜임(마디 세 줄, 정점 6개)이고 길이 `tailFurStrandLength`(0.2, 올마다 0.7~1.3배), 뿌리 너비 `tailFurStrandWidth`(0.035, 끝은 그 절반)다. 올 뿌리는 윤곽의 0.8배 자리(`RootInset`)에서 나고, 꼬리 뿌리에서 끝 쪽으로 `tailFurLay`(0.7)만큼 누워(0이면 곧게 서고 1이면 꼬리에 붙는다) 올 끝이 윤곽 밖으로 두세 칸 삐죽 나온다. 끝으로 갈수록 꼬리 방향으로 더 모여(`TipGather` 0.8) 올 끝들이 뾰족한 털 뭉치가 된다. 어떤 올도 꼬리 뿌리 쪽으로 눕지 않는다(`MinLay` 0.05).
  - 들쭉날쭉함(`tailFurJitter` 0.5): 올마다 길이, 누운 정도, 옆으로 틀어진 정도, 둘레 각이 다르다. 무작위가 아니라 올 번호로 정해지는 셈(`Hash01(번호, 갈래)`)이라 같은 입력이면 늘 같은 꼴이다. 올의 길이 쪽 자리와 둘레 각은 고르게 퍼지는 수열이라, 앞 번호 몇 개만 세워도 꼬리 전체에 고르게 선다.
  - 자라기: 꼬리가 0만큼 나왔으면 올이 없다(`StrandCount`). 조금이라도 나오면 올의 0.35(`ShortShare`)에서 시작해 길이 몫에 비례해 늘고 다 자라면 모두 선다. 올 길이도 짧은 꼬리에서는 0.45배(`ShortLength`)에서 시작해 길이 몫 0.5부터 제 길이다. 올은 꼬리 곡선(마디 사슬)을 따라 놓이니 꼬리와 함께 흔들린다.
  - 색: 올은 공의 털 가닥 재질(`furMaterial`, `FurStrand.shader`) 그대로다. 법선에 꼬리 겉의 바깥쪽을, 정점 색에 뿌리 0 ~ 끝 1과 올마다 고정된 값을 넣어, 공의 털과 같은 팔레트 여섯 색의 점묘가 된다. 새 셰이더와 재질은 없다.
  - 값은 `HairyBallSettings`의 '털 꼬리' 칸(에셋에 값이 없으면 위 기본값, 에셋이 없으면 `TailFurTuning.Default`)이다. 확인은 `Assets/Editor/Tests/TailFurLogicTests.cs`(EditMode): 끝 굵기가 0에 가까운지, 뿌리가 가운데보다 좁지 않은지, 속심이 윤곽보다 가는지, 올이 뿌리에서 끝 쪽으로 눕는지(올 방향과 꼬리 진행 방향의 내적이 양수), 같은 입력에 같은 결과인지, 꼬리가 0일 때 올이 없는지, 올이 꼬리와 함께 느는지, 올 끝이 윤곽 밖으로 나오는지를 본다.
- 꼬리가 자라기: 꼬리는 처음에 없다. `BallCatParts`가 매 프레임 `HairyBallGoal.TailShown`(보이는 길이 몫 0~1)을 읽어, 꼬리 방향(`HairyBallGoal.TailDirection`)의 뿌리에서 그 몫만큼의 길이로 대롱 메시의 정점을 다시 놓는다(쉬는 모양은 `BallCatLogic.TailMesh(look, 방향, 몫)`과 같다). 굵기는 위 굵기 윤곽 그대로이되 아주 짧을 때만 가늘다(`TailThickness`: 몫 0에서 0.6배, 0.3부터 제 굵기). 겉의 올도 같은 프레임에 다시 놓는다. 끝이 말리는 각도 몫에 비례해 짧을 때는 곧다. 한 번에 튀어나오던 연출(TailPop)은 없앴다.
- 꼬리가 흔들리기(`Cat/TailChainLogic.cs`, 순수 함수): 꼬리는 길이가 고정된 마디 7개의 사슬이다. 로프가 아니라 탄성 있는 가는 막대에 가깝다. 물리 엔진 관절이 아니라 스크립트 셈이고 중력은 없다. 상태는 마디마다 단위 방향과 각속도뿐이고(`TailChainState`), 마디 자리는 뿌리에서부터 방향 x 마디 길이(자란 길이를 마디 수로 나눈 값)를 차례로 더해 조립하니 길이는 늘 고정이다. 첫 마디는 꼬리 자리의 바깥 방향(공 겉 법선)에 고정이라 공과 함께 바로 돈다. 나머지 마디는 월드 좌표에 방향을 기억했다가, 부모 마디를 따라 도는 쉬는 꼴(`BallCatLogic.TailRestPoints`의 이웃 마디 사이 꺾임: 끝이 말리는 자세)로 당기는 스프링 댐퍼로 따라온다. 진동수와 감쇠비는 뿌리 쪽 값에서 끝 값으로 마디를 따라 고르게 바뀐다. 이웃 마디 사이 각도가 제한을 넘으면 방향을 제한 안으로 되돌리고 그쪽으로 나가던 각속도를 죽인다. 마디 끝이 공 안이면 방향에서 공 쪽 몫을 빼 마디가 공을 파고들지 않게 한다(각도 제한과 다투면 이쪽이 이긴다). 셈은 고정 걸음 1/120초로만 하고 남는 시간은 다음 프레임으로 넘긴다. 한 프레임에 여덟 걸음까지만 밟고 그보다 밀린 시간은 버린다. 쉬는 꼴과의 각도 차가 0.001라디안, 각속도가 초당 0.03라디안 아래면 쉬는 꼴에 놓고 재운다(잔떨림 없음). 꼬리가 길이 0에서 자라기 시작할 때는 방향을 쉬는 꼴로, 각속도를 0으로 초기화한다. `BallCatParts`가 `LateUpdate`에서 월드 좌표로 셈하고, 마디 자리를 부드러운 곡선으로 이어 속심 대롱의 정점(`BallCatLogic.WriteTailAlong`)과 겉의 올(`TailFurLogic.Frames`, `WriteStrands`)을 매 프레임 다시 놓는다. 속심의 재질은 몸(Body)의 것, 올의 재질은 공의 털 가닥 재질이라 색과 픽셀화가 공과 같다.
- 흔들림 값(`HairyBallSettings`의 '꼬리 흔들림' 칸. `HairyBallSettings.asset`과 `BallCatSettings.asset`이 같은 값이고, 에셋이 없으면 `TailChainTuning.Default`): 마디 수 `tailSwayNodes` 7, 뿌리 쪽 진동수 `tailSwayRootHz` 6.5 Hz, 끝 진동수 `tailSwayTipHz` 3.5 Hz, 뿌리 쪽 감쇠비 `tailSwayRootDamping` 0.75, 끝 감쇠비 `tailSwayTipDamping` 0.55, 뿌리 쪽 각도 제한 `tailSwayRootLimitDegrees` 18도, 끝 쪽 각도 제한 `tailSwayTipLimitDegrees` 32도, 초당 걸음 수 `tailSwayStepsPerSecond` 120, 프레임당 걸음 한도 `tailSwayMaxSteps` 8. 너무 흐물거리면 진동수를 올리고 각도 제한을 줄인다. 여러 번 출렁이면 감쇠비를 올린다. 값은 웹 검색 답의 시작값이고 화면에서 맞춘 값이 아니다. 꼬리 길이(`BallCatLook.tailLength`)는 공 반지름의 0.9배 그대로다. 확인은 `Assets/Editor/Tests/TailChainLogicTests.cs`(EditMode): 마디 길이가 늘 지켜지는지, 첫 마디가 법선에서 벗어나지 않는지, 이웃 각도가 제한을 넘지 않는지, 공을 급히 돌리고 멈추면 끝이 0.5초 안에 쉬는 꼴을 한 번 넘어갔다가 1초 안에 가라앉아 자는지, 어떤 마디도 공 안으로 들어가지 않는지, 길이 0에서 자랄 때 쉬는 꼴과 각속도 0인지, 프레임이 0.2초여도 값이 온전한지를 본다.
- 붙이기(`Cat/BallCatParts.cs`): 공(Ball)의 자식으로 'Cat Ears'와 'Cat Tail'을 만들고 몸(Body)의 재질을 그대로 쓴다. 꼬리 겉의 올은 'Cat Tail'의 자식 'Cat Tail Fur'(메시 하나, 올 420개에 정점 2520개)이고 털 가닥 재질을 쓴다(값 에셋의 `furMaterial`, 없으면 공의 'Hair'가 쓰는 재질). 1층 공(HairyBallSandbox), 공 모양 고양이(BallCatSandbox), 2층의 날씬한 모습이 모두 이 코드라 꼬리가 같이 바뀐다. 자식이라 공을 돌리면 같이 돈다. `look`을 바꾸고 `Rebuild()`를 부르면 다시 만든다. `bodyScale`은 공 transform의 처음 크기에 곱한다(`scaleBall`을 끄면 곱하지 않는다). 붓은 맞은 점을 공 로컬로 바꿔 쓰고 얼굴은 공 크기를 읽으니 공이 커져도 따라온다. 카메라 거리는 그대로라 화면에서 공이 그만큼 크거나 작게 보인다. 확인용으로 `ShowTailForCheck()`가 달성도와 상관없이 꼬리를 끝까지 자라게 한다.
- 씬(`BallCatBootstrap`): 씬이 열릴 때 `HairyBallBrush`가 있고 그 씬(아니면 활성 씬)의 이름이 'BallCat'으로 시작하면 그 공에 `BallCatParts`를 붙인다. 이름이 그렇지 않은 털난 공 씬(HairyBallSandbox)에는 귀를 끈 본보기 `BallCatLook.Ball`로 붙여 꼬리만 두고, 형 이름이 `HairSurface`인 컴포넌트가 있는 씬(HairyCatSandbox)에는 붙이지 않는다. 두 번 붙이지 않는다. 이름 끝이 'Chubby'면 Chubby, 'Slim'이면 Slim, 그 밖(BallCatSandbox)은 Default다.
- 확인: `Assets/Editor/Tests/BallCatLogicTests.cs`(EditMode).

## 다음에 빗을 구역의 느낌표

느낌표는 '다음에 빗을 구역' 하나 위에 계속 떠 있는 표시다. 하나뿐이고, 아직 밀지 않은 곳으로 계속 이끈다. 잠깐 떴다 사라지는 표시가 아니다.

- 어디에: 목표 판정(`HairyBallGoal`)이 주는 다음에 빗을 구역(`HairyBallGoal.TryGetNextRegion`, 번호는 `NextRegion`) 위다. 아직 빗지 않은 구역 가운데 가장 헝클어진 구역(꼬리 쪽을 향한 털의 비율이 가장 낮은 구역)이라, 제일 뭉친 한 곳을 가리킨다. 비율이 비슷한(가장 낮은 값에서 `gatherTangleTie` 0.1 안) 구역이 여럿이면 그 가운데 꼬리 자리에서 가장 먼 구역이다. 아무것도 빗지 않은 처음에도 가장 헝클어진 구역 위에 하나 떠 있다.
- 얼굴 위도 똑같이: 얼굴과 겹치는 구역도 다른 구역과 똑같이 다룬다. 제일 헝클어진 곳이면 느낌표가 바로 그 구역을 가리킨다. 한때 얼굴 구역을 맨 나중으로 미뤘으나(`FaceRegions`, `FaceMarkMarginDegrees`) 뺐다. 확인은 `Assets/Editor/Tests/TailGatherTests.cs`다. 아래 두 줄은 그때 본 것이다.
  - 까닭 하나(처음부터 얼굴 곁에 뜬 것): 꼬리 자리가 얼굴의 정반대라 '비슷하게 헝클어졌으면 꼬리에서 가장 먼 구역'은 곧 '얼굴에 가장 가까운 구역'이다. 처음 장에서는 비율이 0인 구역이 여럿이고, 그 가운데 얼굴에 가장 가까운 10번(오른쪽 눈 바로 곁)이 뽑혀 느낌표가 눈 곁에 떴다.
  - 까닭 둘(얼굴에서 떠나지 않는 것): 얼굴 한가운데의 15번은 꼬리 정반대 점을 둘러싸고 있어 '꼬리 쪽'이 구역 안에서 사방으로(얼굴 가운데에서 바깥으로) 갈라진다. 털을 어느 한 방향으로 다 눕혀도 맞는 털의 비율은 0.52까지만 오르고(기준 0.6), 얼굴 가운데에서 바깥으로 여러 방향으로 빗어야 찬다. 그래서 다른 구역이 풀릴수록 이 구역이 가장 헝클어진 곳으로 남아 느낌표가 얼굴 위에 머문다.
- 안 뜨는 곳: 털이 솟는 지점이나 빙 도는 지점에는 띄우지 않는다. 영점 목록은 읽지 않는다. 정리가 끝났거나(`IsCleared`) 다음 구역이 없으면(`NextRegion`이 -1) 없다.
- 몇 개: 언제나 하나를 넘지 않는다. 예전에는 빗의 반응(`CombReactions`)이 털이 솟는 지점이 새로 생기거나 옮겨 갈 때 그 곁에 작은 느낌표를 1초씩(한 번에 셋까지) 따로 띄워 느낌표가 둘 넘게 보일 수 있었다. 그 반응은 없앴다.
- 공 뒤쪽일 때: 다음 구역이 카메라에서 안 보이는 쪽이면 숨기지 않고, 화면에서 그 구역 쪽에 가장 가까운 공 테두리 바로 밖에 띄워 공을 돌리라고 알린다. 공을 돌려 그 자리가 앞으로 오면 느낌표가 테두리 밖에서 그 자리 위로 들어온다(테두리를 넘는 순간 그림이 털 길이와 그림 높이쯤 안쪽으로 옮겨 앉는다).
- 옮기는 규칙(`SpikeExclaimLogic.Step`, 순수 함수): 빗는 동안 다음 구역이 자주 바뀌어도 정신없지 않게, 새 다음 구역이 0.3초(`HoldSeconds`) 이어진 뒤에 옮긴다. 그 전에 원래 구역으로 돌아오거나 또 다른 구역으로 바뀌면 0.3초를 처음부터 센다. 옮길 때는 0.15초(`SlideSeconds`) 동안 전 구역 방향에서 새 구역 방향으로 공 겉을 따라 미끄러진다(`Current`, 처음과 끝이 느린 Slerp). 다음 구역이 없어지면 기다리지 않고 바로 사라지고, 없다가 생기면 바로 나타난다. 빗의 반응 그림(`CombReactions`의 땀방울과 반짝이)이 떠 있어도 그대로 떠 있다.
- 자리 셈(`SpikeExclaimLogic.MarkSpot`, 순수 함수): 구역 가운데 방향 d(월드 단위 벡터), 공 가운데 C, 공 반지름 R, 카메라 자리 E를 받는다. v = (E - C)의 단위 벡터, h = R / |E - C|(테두리의 코사인, `RimCos`)라 할 때, d·v >= h면(보이는 쪽) 바깥 방향 n = d다. 아니면(뒤쪽) p = (d - (d·v)v)의 단위 벡터로 n = h v + sqrt(1 - h²) p, 곧 화면에서 그 방향에 가장 가까운 테두리 점이다. 느낌표가 가리키는 자리는 C + n R다(공 겉에서 띄우지 않는다). d가 딱 테두리에 있으면 두 식이 같은 점이라 앞과 뒤의 경계에서 자리가 튀지 않는다. d가 카메라 정반대라 p가 없으면 카메라의 위쪽 테두리다. 직교 카메라는 아주 먼 곳에서 보는 것으로 셈한다(h가 0에 가깝다).
- 그림(`Reactions/SpikeExclaim.cs`): 가는 세로 막대와 그 아래 점으로 된 3x8칸 픽셀 느낌표다. 흰 몸은 폭 1칸(높이 4칸 막대, 1칸 띄고, 1칸 점)이고 어두운 테두리(#301F32) 1칸을 두른다. Point 필터로 ScreenSpaceOverlay에 띄운다. 한 칸은 화면의 픽셀 격자 한 칸에 맞춘다(`SpikeExclaimLogic.MarkScale`: 화면 너비 / 카메라의 `RasterRendererSwitch`가 든 픽셀 재질의 `_GridWidth`, 1920 너비에 240칸이면 8픽셀). 격자를 알 수 없으면 빗 배율(`CombCursor.ScaleFor`)의 절반(올림, 최소 1)이다. 그림 오브젝트는 하나를 미리 만들어 두고 켜고 끄기만 한다. 처음 나타날 때 한 번만 0.25초에 3칸 튀어 올랐다 내려온다(다른 구역으로 옮길 때는 튀지 않는다).
- 화면 자리(`SpikeExclaimLogic.MarkFoot`, 순수 함수): 그림의 기준점은 아래 가운데(점이 있는 아래 끝)다.
  - 보이는 면: 아래 끝이 위에서 센 자리(가리키는 털)의 화면 자리에 온다. 그림이 그 자리 바로 위에 선다. 사람은 느낌표의 점이 찍힌 곳에서 꼬리 쪽으로 빗으면 된다. 제일 뭉친 곳이 눈 위면 눈 위에 겹쳐 뜬다.
  - 뒤쪽: 공 가운데의 화면 자리에서 그쪽 테두리 점 방향으로, 공의 화면 테두리 반지름 + 그림 높이 x `exclaimRimGap`(값 에셋, 0.5)인 곳에 그림의 가운데가 온다. 테두리 반지름은 털 길이(`hairLength`)까지 든 공의 윤곽을 그때의 카메라로 잰 것이라(`SilhouetteRadius`), 카메라가 다가가 공이 커져도 테두리에서 그림 가운데까지의 거리는 그림 높이의 절반 한 값이다.
  - 뒤쪽인데 그 자리가 화면 밖이면(`SpikeExclaimLogic.PullIntoScreen`, 순수 함수): 고양이가 커진 막바지에는 테두리 밖이 화면 밖일 수 있다. 그때는 공 가운데의 화면 자리에서 그림 가운데로 가는 방향을 지킨 채, 그림 전체(너비와 높이)가 화면 안에 들어올 때까지 공 쪽으로 끌어들인다. 공에 겹쳐도 된다. 화면 맨 위의 띠(꼬리 %와 시간 막대, `TopBandAt1080` 96픽셀)와 맨 아래의 띠(조작 안내 글, `BottomBandAt1080` 72픽셀)에는 들어가지 않는다. 두 값은 화면 높이 1080 기준이고 화면 높이에 비례한다(`BandPixels`). 그림이 이미 그 안에 다 들어와 있으면 자리는 그대로다. 보이는 면일 때는 끌어들이지 않는다. 칸에 맞추다 다시 나가면 한 칸 안쪽으로 들이고, 처음 튀어 오르는 것도 위 띠 아래까지만 한다.
  - 왼쪽 아래 모서리를 칸의 배수 자리에 맞춰 화면의 픽셀 격자와 줄이 맞는다(그래서 아래 끝은 가리키는 자리에서 반 칸까지 어긋날 수 있다).
  - 예전 셈(`MarkCenter`: 가리키는 자리에서 공 밖 쪽으로 공 화면 지름의 0.06 + 그림 높이의 절반만큼 민 곳이 그림 가운데, 기준점은 왼쪽 아래)은 그림이 가리키는 자리에서 80픽셀쯤 떨어져 엉뚱한 곳에서 빗기 시작하게 해서 쓰지 않는다. 함수는 남아 있다.
- 붙이기(`SpikeExclaimBootstrap`): 씬이 열릴 때 `HairyBallBrush`가 든 공이 있으면 스스로 붙는다. 고양이용 `HairSurface`가 있는 씬에는 붙지 않는다. 씬 파일은 그대로다.
- 확인: `Assets/Editor/Tests/SpikeExclaimLogicTests.cs`, 화면 자리는 `Assets/Editor/Tests/SpikeExclaimSpotTests.cs`(EditMode).

## 고양이 커지기 (진행률이 오를수록 고양이만 화면에서 커진다)

1층 고양이(`BallCatSandbox`, 값 에셋 `BallCatSettings`)에서만 켠다. 2층(`HairyBallSettings`)은 꺼져 있어 그대로다.

- 무엇이 커지나: 고양이뿐이다. 공, 털, 얼굴, 귀, 꼬리, 꼬리 효과, 바닥 그림자, 느낌표. 고양이는 그대로이고 카메라가 다가가는 느낌이다.
- 무엇이 그대로인가: 배경 방(크기와 자리. 일그러짐과 색은 전처럼 진행률을 따른다), 화면 글, 시간 막대, 빗 그림(마우스 포인터).
- 곡선(`CatGrowLogic.Scale`, 순수 함수): 배율 = 1 + (`catGrowFullScale` - 1) x 보이는 진행률^`catGrowSteepness`. 값은 1.58과 6이다. 0%에서 1.000배, 50%에서 1.009배, 90%에서 1.308배, 100%에서 1.580배(공이 화면 높이를 거의 채운다). 진행률은 화면에 보이는 값(`HairyBallGoal.Achievement`)이다. 진행률이 내려가면 같은 곡선으로 작아지고, 정리가 끝난 뒤(꼬리 당기기 동안)에는 100%의 크기에 머문다.
- 길(`OrbitCamera`): 고양이 오브젝트는 키우지 않고, 카메라가 휠로 정한 거리를 배율로 나눈 거리에 선다(`CatGrowLogic.Distance`, `OrbitCamera.GrowScale`). 휠 줌은 그 위에 전처럼 곱해진다. 털 획, 얼굴, 귀, 꼬리가 다가간 만큼 크게 보이고 픽셀 칸의 화면 크기는 그대로다. 배경 판(`BallBackdrop`)은 카메라 앞에 화면을 덮게 놓이므로 다가가도 확대되지 않는다.
- 빗 그림(`CombCursor.ScaleFor`): 빗 너비는 공의 화면 지름의 40%로 정하는데, 그 지름을 배율로 나눠 커지기 전의 지름으로 셈한다. 그래서 진행률이 올라도 빗 그림은 화면에서 같은 크기다(휠 줌에는 전처럼 따라간다).
- 빗이 미는 범위(`HairyBallBrush.Stroke`): 붓 반지름 `brushRadius`와 번짐은 공 겉의 각도(라디안)라 화면 크기와 무관하다. 고양이가 화면에서 커지면 밀리는 자리도 화면에서 그만큼 크게 보일 뿐 몸의 같은 넓이를 민다. 바꾼 것이 없다.
- 스파크 간격(`CombSpark`): 빗이 화면에서 간 칸 수를 배율로 나눠 세어, 몸 기준으로 같은 간격마다 하나가 난다.
- 느낌표(`SpikeExclaim`): 한 칸의 화면 크기에 배율을 곱해(정수로 반올림) 함께 커진다.
- 값(`HairyBallSettings`): `catGrowEnabled`(켬/끔), `catGrowFullScale`(100%에서의 배율), `catGrowSteepness`(곡선의 가파름).
- 확인: `Assets/Editor/Tests/CatGrowLogicTests.cs`(EditMode).

