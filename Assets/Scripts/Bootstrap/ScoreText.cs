using TMPro;
using UnityEngine;

// 점수를 글자로 보여 주는 본보기 부품이다.
// ScoreKeeper를 직접 찾지 않는다. SceneBootstrap이 Init으로 넘겨 준다.
public class ScoreText : MonoBehaviour
{
    [SerializeField] TMP_Text label;

    ScoreKeeper score;

    public void Init(ScoreKeeper score)
    {
        this.score = score;
        score.Changed += Show;
        Show(score.Score);
    }

    void OnDestroy()
    {
        if (score != null) score.Changed -= Show;
    }

    void Show(int value) => label.text = value.ToString();
}
