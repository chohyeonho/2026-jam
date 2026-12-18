using TMPro;
using UnityEngine;

// 점수를 글자로 보여 주는 본보기 부품이다.
// ScoreKeeper를 직접 찾지 않는다. SceneBootstrap이 Init으로 넘겨 준다.
// 켜질 때(OnEnable) 구독하고 꺼질 때(OnDisable) 반드시 푼다.
public class ScoreText : MonoBehaviour
{
    [SerializeField] TMP_Text label;

    ScoreKeeper score;

    public void Init(ScoreKeeper score)
    {
        this.score = score;
        // 이미 켜져 있으면 바로 구독한다. 아직 꺼져 있으면 OnEnable이 구독한다.
        if (isActiveAndEnabled) Subscribe();
    }

    void OnEnable()
    {
        if (score != null) Subscribe();
    }

    void OnDisable()
    {
        if (score != null) score.Changed -= Show;
    }

    void Subscribe()
    {
        score.Changed += Show;
        Show(score.Score);
    }

    void Show(int value) => label.text = value.ToString();
}
