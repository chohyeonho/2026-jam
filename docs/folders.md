# 코드와 에셋 폴더

잼에서 처음 만난 팀원이 플레이어, 적, 아이템처럼 익숙한 갈래로 코드와 프리팹과 값 에셋을 바로 찾아 두게 하려고 정해 둔 폴더다. 먼저 종류로 가르고, 종류 폴더마다 같은 갈래로 가른다. 어셈블리 정의(.asmdef) 없이 폴더로만 가른다.

## 종류

- `Assets/Scripts/`: C# 코드
- `Assets/Prefabs/`: 프리팹
- `Assets/ScriptableObjects/`: 체력, 속도 같은 값을 담은 ScriptableObject 에셋
- `Assets/Art/`: 모델, 텍스처, 머티리얼, 스프라이트, 글꼴
- `Assets/Animations/`: 애니메이션 클립과 애니메이터
- `Assets/Audio/`: 소리
- `Assets/Scenes/`: 씬. 갈래로 가르지 않는다

## 갈래

종류 폴더마다 같은 이름으로 둔다. 예: 플레이어 코드는 `Assets/Scripts/Player/`, 플레이어 프리팹은 `Assets/Prefabs/Player/`, 플레이어 값은 `Assets/ScriptableObjects/Player/`.

- `Player/`: 플레이어
- `Enemy/`: 적
- `Item/`: 아이템과 줍는 것
- `UI/`: 화면
- `Stage/`: 맵, 진행, 점수, 라운드
- `Core/`: 여러 갈래가 함께 쓰는 바탕. 저장 키, 씬 넘기기, 공용 도구 같은 것
- `Scripts/Bootstrap/`: 씬마다 부품을 만들고 잇는 시작 스크립트. Scripts에만 있다

어느 갈래인지 헷갈리면 그것을 가장 많이 쓰는 갈래에 두고, 둘 이상이 똑같이 쓰면 `Core`에 둔다. 에셋 스토어에서 받은 팩은 받은 그대로 `Assets` 바로 아래에 두고, 우리 폴더 안에 섞지 않는다.

Player, Enemy, Item, Stage 코드는 되도록 UI 코드를 부르지 않는다. 화면에 보일 값은 event로 알리고 UI 쪽이 받아 그린다. 그래야 화면을 바꿔도 게임 규칙이 깨지지 않는다.
