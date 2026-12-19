using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>
    /// 털 빗기 미니게임에 들어올 때 화자 이름표 없는 대화창으로 띄우는 조작 안내(MinigameHelp)의 글. 안내 글은 이 한 곳에 둔다(대본이 아니다).
    /// Resources/HairyBall/MinigameHelpSettings 에셋이 있으면 그것을 읽고, 없으면 아래 기본 글을 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "MinigameHelpSettings", menuName = "BeforeJam/Minigame Help Settings")]
    public sealed class MinigameHelpSettings : ScriptableObject
    {
        /// <summary>Resources 아래 에셋 자리.</summary>
        public const string ResourcePath = "HairyBall/MinigameHelpSettings";

        [Tooltip("대화창 한 화면에 한 칸. Space 또는 Enter 한 번에 다음 칸(마우스 클릭으로는 넘기지 않는다), 마지막 칸을 넘기면 닫히고 미니게임이 시작된다. 줄은 \\n으로 나눈다")]
        [SerializeField, TextArea(2, 4)] string[] pages =
        {
            "좌클릭: 드래그하는 방향으로 털을 빗습니다.\n우클릭: 드래그하는 방향으로 고양이를 굴립니다.",
            "느낌표: 아직 안 빗은 털이 가장 많이 남은 곳입니다.\n동그라미: 꼬리가 나올 자리입니다. 아무리 빗어도 솟는 털은 남으니, 그 털을 여기로 모읍니다.",
        };

        public string[] Pages => pages;

        static MinigameHelpSettings current;

        /// <summary>Resources의 에셋, 없으면 기본 글을 든 새 인스턴스.</summary>
        public static MinigameHelpSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<MinigameHelpSettings>(ResourcePath);
                    if (current == null)
                    {
                        current = CreateInstance<MinigameHelpSettings>();
                        current.hideFlags = HideFlags.DontSave;
                    }
                }

                return current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
        }
    }
}
