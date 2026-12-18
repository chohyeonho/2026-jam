using UnityEngine;

namespace BeforeJam.Flow
{
    /// <summary>
    /// 퍼즐 번호(1, 2, 3)마다 열 퍼즐 씬의 이름과, 도전 횟수마다 틀 배경음. 씬은 EditorBuildSettings에 들어 있어야 열린다.
    /// 퍼즐 쪽이 제 씬을 만들면 이 에셋의 이름만 바꾼다.
    /// </summary>
    [CreateAssetMenu(fileName = "PuzzleFlowSettings", menuName = "BeforeJam/Puzzle Flow Settings")]
    public sealed class PuzzleFlowSettings : ScriptableObject
    {
        [Tooltip("1번 퍼즐 씬 이름")]
        [SerializeField] string floor1Scene = "PuzzleStub";
        [Tooltip("2번 퍼즐 씬 이름")]
        [SerializeField] string floor2Scene = "PuzzleStub";
        [Tooltip("3번 퍼즐 씬 이름")]
        [SerializeField] string floor3Scene = "PuzzleStub";

        [Tooltip("퍼즐 동안 틀 배경음. 첫 도전은 0번, 두 번째는 1번 곡이고, 목록보다 많이 도전하면 처음 곡부터 다시 돈다. 비우면 VN 배경음이 이어진다")]
        [SerializeField] AudioClip[] attemptBgms;

        /// <summary>퍼즐 번호의 씬 이름. 1, 2, 3 밖의 번호면 null.</summary>
        public string SceneFor(int number)
        {
            switch (number)
            {
                case 1: return floor1Scene;
                case 2: return floor2Scene;
                case 3: return floor3Scene;
                default: return null;
            }
        }

        /// <summary>몇 번째 도전(1부터)의 배경음. 목록을 다 쓰면 처음 곡부터 다시 돈다. 목록이 비었으면 null.</summary>
        public AudioClip BgmForAttempt(int attempt)
        {
            if (attemptBgms == null || attemptBgms.Length == 0) return null;
            int i = (Mathf.Max(attempt, 1) - 1) % attemptBgms.Length;
            return attemptBgms[i];
        }
    }
}
