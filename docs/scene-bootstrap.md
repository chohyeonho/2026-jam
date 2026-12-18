# 씬 시작 스크립트로 부품 잇기

점수 관리, 적 생성기, 체력바처럼 서로를 써야 하는 부품을 쉽게 잇고, 누가 누구를 쓰는지 한곳에서 보려고 둔 방식이다.

- 씬마다 `SceneBootstrap`을 붙인 오브젝트를 하나 둔다.
- 게임이 시작될 때 `SceneBootstrap`이 부품을 만들거나 인스펙터로 받아서, 부품마다 쓸 것을 `Init(...)`으로 넘겨 준다.
- 부품끼리는 `FindObjectOfType`이나 싱글턴으로 서로를 찾지 않는다. 쓸 것은 `Init`으로만 받는다.

본보기는 `Assets/Scripts/Bootstrap/`에 있다. `ScoreKeeper`는 점수를 들고 있는 일반 C# 클래스이고, `ScoreText`는 그것을 받아 점수를 글자로 보여 준다.

샘플 씬(`Assets/Scenes/DoNotBuild/SampleScene.unity`)에 이 본보기가 이어져 있다. `SceneBootstrap` 오브젝트의 `Score Text` 칸에 `Canvas` 아래 `ScoreText` 글자가 들어가 있으니, 새 부품도 같은 꼴로 끌어다 넣으면 된다.

## 새 부품을 잇는 세 단계

1. 부품 스크립트에 쓸 것을 받는 `public void Init(...)` 메서드를 둔다. 예: `public void Init(ScoreKeeper score)`
2. `SceneBootstrap`에 그 부품을 담을 칸을 한 줄 더하고(`[SerializeField] EnemySpawner enemySpawner;`), 인스펙터에서 씬의 부품을 끌어다 넣는다. 씬에 붙지 않는 일반 C# 클래스라면 칸 대신 `Awake`에서 `new`로 만든다.
3. `SceneBootstrap`의 `Awake`에서 Init 줄 아래에 한 줄을 더한다. 예: `enemySpawner.Init(score);`
