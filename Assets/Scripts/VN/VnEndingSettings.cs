using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대본의 &lt;&lt;ending 이름&gt;&gt;과 &lt;&lt;gameover 노드&gt;&gt;가 띄우는 화면. 그림은 VisualNovelStage의 엔딩 목록에
    /// 이름으로 둔다(게임 오버는 gameover). 목록에 없으면 바탕색 위에 임시 글만 띄운다.
    /// </summary>
    [CreateAssetMenu(fileName = "VnEndingSettings", menuName = "BeforeJam/VN Ending Settings")]
    public sealed class VnEndingSettings : ScriptableObject
    {
        [Tooltip("그림이 없을 때 띄우는 글. 비우면 아무 글도 띄우지 않는다")]
        [SerializeField] string placeholderText = "끝";
        [Tooltip("게임 오버 그림이 없을 때 띄우는 글. 비우면 아무 글도 띄우지 않는다")]
        [SerializeField] string gameOverText = "게임 오버";
        [Tooltip("엔딩 화면 바탕색. 그림이 화면 비율과 다르면 남는 자리에 보인다")]
        [SerializeField] Color backgroundColor = Color.black;
        [Tooltip("엔딩 화면이 다 밝아진 뒤 입력을 받기 시작할 때까지(초, 실제 시간). 마지막 대사를 넘긴 키가 바로 처음으로 보내지 않게 한다")]
        [Min(0f)]
        [SerializeField] float inputDelay = 0.5f;
        [Tooltip("엔딩 화면 캔버스 순서. 일시 정지 메뉴(31000)보다 아래, 대화창보다 위")]
        [SerializeField] int sortingOrder = 30000;

        public string PlaceholderText => placeholderText;
        public string GameOverText => gameOverText;
        public Color BackgroundColor => backgroundColor;
        public float InputDelay => inputDelay;
        public int SortingOrder => sortingOrder;
    }
}
