using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.Flow
{
    /// <summary>
    /// 전투 씬이 오기 전의 자리 표시. 이기기와 지기 단추로 BattleFlow.Finish를 부른다.
    /// 진짜 전투 씬도 끝날 때 같은 한 줄 BattleFlow.Finish(won)만 부르면 된다.
    /// </summary>
    public sealed class BattleStub : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] Button winButton;
        [SerializeField] Button loseButton;

        void Awake()
        {
            if (winButton != null) winButton.onClick.AddListener(Win);
            if (loseButton != null) loseButton.onClick.AddListener(Lose);
        }

        void Start()
        {
            if (label != null) label.text = $"전투 자리 (층 {BattleFlow.Floor})";
        }

        void OnDestroy()
        {
            if (winButton != null) winButton.onClick.RemoveListener(Win);
            if (loseButton != null) loseButton.onClick.RemoveListener(Lose);
        }

        public void Win() => BattleFlow.Finish(true);

        public void Lose() => BattleFlow.Finish(false);
    }
}
