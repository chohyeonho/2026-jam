using UnityEngine;

namespace BeforeJam.Flow
{
    /// <summary>
    /// 퍼즐 번호(1, 2, 3)마다 열 퍼즐 씬의 이름과 그동안 틀 배경음. 씬은 EditorBuildSettings에 들어 있어야 열린다.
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

        [Tooltip("1번 퍼즐 동안 틀 배경음. 비우면 VN 배경음이 이어진다")]
        [SerializeField] AudioClip floor1Bgm;
        [Tooltip("2번 퍼즐 동안 틀 배경음. 비우면 VN 배경음이 이어진다")]
        [SerializeField] AudioClip floor2Bgm;
        [Tooltip("3번 퍼즐 동안 틀 배경음. 비우면 VN 배경음이 이어진다")]
        [SerializeField] AudioClip floor3Bgm;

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

        /// <summary>퍼즐 번호의 배경음. 비었거나 1, 2, 3 밖의 번호면 null.</summary>
        public AudioClip BgmFor(int number)
        {
            switch (number)
            {
                case 1: return floor1Bgm;
                case 2: return floor2Bgm;
                case 3: return floor3Bgm;
                default: return null;
            }
        }
    }
}
