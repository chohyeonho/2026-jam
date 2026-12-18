// 2층 고양이의 정리 끝 연출. HairyBallGoal.Cleared가 오면 꼬리 둘레 털을 duration초 동안 scale배까지 부풀린다.
// 퍼즐을 끝내는 일(PuzzleFlow.Finish)은 HairyBallGoal이 하는 대로 두고, 여기서는 털만 부풀린다.
using System.Collections;
using BeforeJam.HairyBall;
using UnityEngine;

namespace BeforeJam.HairyCat
{
    public class TailFluff : MonoBehaviour
    {
        [SerializeField] float duration = 0.6f;
        [SerializeField] float scale = 1.3f;

        HairyBallGoal goal;
        HairRenderer hair;
        HairSurface surface;

        /// <summary>부풀리기가 시작됐는지.</summary>
        public bool Started { get; private set; }

        public void Init(HairyBallGoal goal, HairRenderer hair, HairSurface surface)
        {
            if (this.goal != null) this.goal.Cleared -= OnCleared;
            this.goal = goal;
            this.hair = hair;
            this.surface = surface;
            Started = false;
            if (goal != null) goal.Cleared += OnCleared;
        }

        void OnDestroy()
        {
            if (goal != null) goal.Cleared -= OnCleared;
        }

        void OnCleared()
        {
            if (Started || surface == null || hair == null || !isActiveAndEnabled) return;
            Started = true;
            StartCoroutine(Fluff());
        }

        IEnumerator Fluff()
        {
            float time = 0f;
            float length = Mathf.Max(0.01f, duration);
            while (time < length)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / length);
                surface.SetTailFluff(Mathf.Lerp(1f, scale, t * t * (3f - 2f * t)));
                hair.UpdateHair();
                yield return null;
            }
            surface.SetTailFluff(scale);
            hair.UpdateHair();
        }
    }
}
