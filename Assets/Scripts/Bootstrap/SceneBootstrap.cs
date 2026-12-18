using UnityEngine;

// 씬마다 하나 둔다. 게임이 시작될 때 부품을 만들고, 서로 쓸 것을 Init으로 넘겨 준다.
// 부품끼리는 FindObjectOfType이나 싱글턴으로 서로를 찾지 않는다.
// 다른 스크립트의 Awake보다 먼저 돌도록 실행 순서를 앞당겨 둔다.
[DefaultExecutionOrder(-100)]
public class SceneBootstrap : MonoBehaviour
{
    // 씬에 놓인 부품은 여기에 칸을 한 줄 더하고, 인스펙터에서 끌어다 넣는다.
    [SerializeField] ScoreText scoreText;

    void Awake()
    {
        // 씬에 붙지 않는 부품(일반 C# 클래스)은 여기서 만든다.
        var score = new ScoreKeeper();

        // 부품마다 쓸 것을 넘겨 준다. 새 부품을 이을 때는 이 아래에 Init 한 줄을 더한다.
        scoreText.Init(score);
    }
}
