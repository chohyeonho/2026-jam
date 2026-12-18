# 샘플

## 비주얼노벨

대사는 [Yarn Spinner](third-party.md#yarn-spinner) 3.3.2로 쓰고, 화면에는 Yarn Spinner의 공식 Dialogue System 프리팹(Line Presenter, Options Presenter)이 그린다. Yarn Spinner는 패키지 그대로 쓰고 그 안을 고치지 않는다. 작업 방식은 [raster-game-skill](third-party.md#raster-game-skill)의 Twine 규칙을 유니티로 옮긴 것이다.

- 대본: `Assets/ScriptableObjects/Stage/VisualNovelSample.yarn`
- 장면: `Assets/Scenes/VisualNovel.unity` (아직 없음, 만든 뒤 이 줄을 고친다)

### VS Code에서 지도로 열기

1. VS Code에서 확장 **Yarn Spinner**(`SecretLab.yarn-spinner`)를 설치한다.
2. `VisualNovelSample.yarn`을 연다. 문법 색과 오류 표시가 바로 붙는다.
3. 명령 팔레트(Ctrl+Shift+P)에서 Yarn Spinner의 지도 명령(Show Graph)을 골라 지도(Graph View)를 연다. 노드가 카드로, `<<jump>>`가 카드 사이의 선으로 보이고, 카드의 자리는 노드의 `position:` 머리말이다.
4. 단추와 명령의 정확한 이름, 카드를 끌거나 두 번 누를 때 일어나는 일은 확장의 판마다 다를 수 있어 아직 확인하지 않았다. 확인되면 이 두 줄을 고친다.

### 장면 번호

- 장면마다 `#001`처럼 바뀌지 않는 번호를 붙인다. `#001`은 노드 `Scene_001`, 태그 `scene-001`이다. Yarn의 노드 제목에는 `#`과 띄어쓰기를 쓸 수 없어 Twine의 `작업실 · #001` 대신 `Scene_001`로 쓰고, 장면 이름은 노드 첫 줄의 주석(`// #001 작업실`)에 적는다.
- 한 장면에 노드가 여럿이면(선택의 갈래, 장면의 끝) `Scene_001_Take`처럼 번호 뒤에 이름을 붙이고 같은 태그 `scene-001`을 단다.
- 번호는 이야기 속 편집 주소다. 장면을 옮겨도 번호를 그대로 두고, 지운 번호는 아래 목록에 비워 둔 채 다시 쓰지 않는다. 새 장면은 지금까지 쓴 가장 큰 번호의 다음 번호를 쓴다.
- 새 장면은 말로 하나씩 청한다. 한 장면의 글, 선택지, 그 선택의 바로 뒤 결과를 다 쓰고 플레이해 본 뒤에 다음 장면을 시작한다. 셋 이상을 한 번에 청해도 처음에는 한 장면을 끝내 보여 준다.

| 번호 | 노드 | 내용 | 상태 |
| --- | --- | --- | --- |
| `#001` | `Scene_001`, `Scene_001_Take`, `Scene_001_Refuse`, `Scene_001_End` | 작업실. 미오가 하루에게 창고 열쇠를 건넨다. 받으면 `$has_key`가 참 | 씀, 플레이 확인 전 |
| `#002` | `Scene_002` | (다음 장면) | 비어 있음 |
| `#003` | `Scene_003` | (그다음 장면) | 비어 있음 |

### 말로 고치고 다시 플레이하기

1. 에이전트에게 `#001에서 미오의 대사를 더 짧게 고쳐줘`처럼 번호를 넣어 말한다. 말에 적힌 번호가 고칠 대상이다.
2. 에이전트는 `.yarn`에서 태그 `scene-001`의 노드를 찾아 아래 표의 자리를 고친다. VS Code가 파일을 열어 두고 있으면 그 사이 사람이 고친 내용을 먼저 읽고 그 위에 고친다.
3. 유니티가 `.yarn`을 다시 가져오면 `VisualNovel.unity`를 플레이해 그 장면까지 가서, 바꾼 선택지를 하나씩 열고 변수가 바뀐 경우 두 결과를 다 본다.
4. 에이전트는 바꾼 번호, 고친 자리, 확인한 선택과 결과를 짧게 알린다.

| 바꾸고 싶은 것 | 고칠 자리 |
| --- | --- |
| 문장, 대사, 선택지 문구 | 그 번호의 노드 본문 |
| 선택의 결과, 조건, 변수 | 그 선택을 처리하는 노드의 `<<set>>`, `<<if>>`와 `Scene_001`의 `<<declare>>` |
| 다음 장면 | 새 번호의 노드와, 그리로 `<<jump>>`하는 앞 장면의 선택지 |
| 배경, 초상 | 노드 본문의 `<<background>>`, `<<portrait>>` 명령 (아래) |
| 지도에서 카드의 자리 | VS Code 지도에서 카드를 끈다 (`position:` 머리말) |

### 캐릭터와 배경을 바꾸는 자리

- 배경: `<<background 이름>>`. 이름은 배경 그림의 이름이다(예: `workshop`, `workshop_night`).
- 초상: `<<portrait 캐릭터 표정>>`(예: `<<portrait Mio smile>>`), 내릴 때는 `<<portrait Mio hide>>`.
- 대사의 말하는 이는 줄 앞의 `하루:`, `미오:`다. Line Presenter가 이름 칸에 보여 준다.
- 두 명령은 `Assets/Scripts/UI/VisualNovelStage.cs`의 `VisualNovelStage` 컴포넌트가 받는다(아직 없음). Dialogue Runner의 `AddCommandHandler`로 등록해 `.yarn`에 게임 오브젝트 이름을 적지 않게 한다. 새 배경이나 표정은 그 컴포넌트가 이름으로 찾는 그림 목록에 더한다.
