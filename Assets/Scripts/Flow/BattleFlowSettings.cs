using UnityEngine;

namespace BeforeJam.Flow
{
    /// <summary>
    /// 층(1, 2, 3)마다 열 전투 씬의 이름. 씬은 EditorBuildSettings에 들어 있어야 열린다.
    /// 전투 쪽이 제 씬을 만들면 이 에셋의 이름만 바꾼다.
    /// </summary>
    [CreateAssetMenu(fileName = "BattleFlowSettings", menuName = "BeforeJam/Battle Flow Settings")]
    public sealed class BattleFlowSettings : ScriptableObject
    {
        [Tooltip("1층 전투 씬 이름")]
        [SerializeField] string floor1Scene = "BattleStub";
        [Tooltip("2층 전투 씬 이름")]
        [SerializeField] string floor2Scene = "BattleStub";
        [Tooltip("3층 전투 씬 이름")]
        [SerializeField] string floor3Scene = "BattleStub";

        /// <summary>층의 전투 씬 이름. 1, 2, 3 밖의 층이면 null.</summary>
        public string SceneFor(int floor)
        {
            switch (floor)
            {
                case 1: return floor1Scene;
                case 2: return floor2Scene;
                case 3: return floor3Scene;
                default: return null;
            }
        }
    }
}
