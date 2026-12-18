using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.Flow
{
    /// <summary>
    /// 퍼즐 씬이 오기 전의 자리 표시. 성공과 실패 단추로 PuzzleFlow.Finish를 부른다.
    /// 진짜 퍼즐 씬도 끝날 때 같은 한 줄 PuzzleFlow.Finish(cleared)만 부르면 된다.
    /// </summary>
    public sealed class PuzzleStub : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] Button winButton;
        [SerializeField] Button loseButton;

        void Awake()
        {
            if (winButton != null) winButton.onClick.AddListener(Clear);
            if (loseButton != null) loseButton.onClick.AddListener(Fail);
        }

        void Start()
        {
            if (label != null) label.text = $"퍼즐 자리 ({PuzzleFlow.Number})";
        }

        void OnDestroy()
        {
            if (winButton != null) winButton.onClick.RemoveListener(Clear);
            if (loseButton != null) loseButton.onClick.RemoveListener(Fail);
        }

        public void Clear() => PuzzleFlow.Finish(true);

        public void Fail() => PuzzleFlow.Finish(false);
    }
}
