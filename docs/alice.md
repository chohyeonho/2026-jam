# 예시: 앨리스

앨리스 공터 장면(비주얼 노벨 예시)을 여는 법이다. feature/sample-vn-alice-play 2684fe2에서 가져왔다.

## 자리

- 씬: Assets/Scenes/Alice/VisualNovelAlice.unity (빌드 목록에서 VNMain, PuzzleStub 뒤)
- 대본: Assets/Dialogue/Alice/Alice_Scene01_Clearing.yarn, 프로젝트 Assets/Dialogue/Alice/Alice.yarnproject. 노드 Alice_001_A, B, C, C1, C2, D, 태그 alice-001. VNMain.yarnproject는 excludeFiles의 Alice/**로 이 대본을 모으지 않는다.
- 그림: Assets/Art/Stage/Alice/ (Alice_normal, WhiteRabbit_normal, Bg_clearing)
- 과녁 값 에셋: Assets/ScriptableObjects/Stage/Alice/AliceClearingAim.asset
- 코드: Assets/Scripts/Bootstrap/AliceSampleBootstrap.cs, Assets/Scripts/Core/AimChoice/, Assets/Scripts/UI/AimChoice/. 배경과 초상 명령은 Assets/Scripts/VN/VisualNovelStage.cs(BeforeJam.VN)가 받는다.

## 여는 법

1. Unity에서 Assets/Scenes/Alice/VisualNovelAlice.unity를 연다.
2. Play를 누른다. 대화는 AliceSampleBootstrap이 Alice_001_A부터 시작한다.
3. 줄은 클릭이나 키로 넘기고, 선택지는 과녁을 겨눠 고른다. C에서 시간이 끝나면 Alice_001_A 처음으로 돌아간다.
