# 코드 폴더

잼에서 처음 만난 팀원이 따로 묻지 않고 코드를 둘 곳을 바로 알게 하려고 정해 둔 폴더다. 어셈블리 정의(.asmdef) 없이 폴더로만 가른다.

- `Assets/Scripts/Game/`: 게임 규칙, 점수, 적, 값 같은 코드
- `Assets/Scripts/UI/`: 화면과 입력 코드
- `Assets/Scripts/Bootstrap/`: 씬마다 부품을 만들고 잇는 시작 스크립트

Game 코드는 되도록 UI 코드를 부르지 않는다. 화면에 보일 값은 Game 쪽이 event로 알리고 UI 쪽이 받아 그린다. 그래야 화면을 바꿔도 게임 규칙이 깨지지 않는다.
