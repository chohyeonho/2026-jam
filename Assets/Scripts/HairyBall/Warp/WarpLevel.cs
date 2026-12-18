// 공간의 왜곡 정도 층. 값 하나(0~1)를 내고, 배경 일그러짐과 플레이어 체력이 이 값을 읽는다.
// 값은 진행도(HairyBallGoal.Achievement)를 값 에셋의 곡선(warpByProgress)에 넣은 것이다(WarpLevelLogic).
// 털을 한 번도 건드리지 않았으면 0이다. 빗질이 장을 한 번이라도 바꾼 뒤(SphereField.Changed)부터 곡선 값을 쓴다.
// 정리가 끝나면(HairyBallGoal.IsCleared) 0으로 풀린다. Level은 Raw를 warpFollowSeconds쯤 걸려 부드럽게 따라간다.
// 상태는 모두 이 컴포넌트의 칸에 둔다(static 없음). 씬이 다시 열리면 새로 만들어져 처음부터다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public class WarpLevel : MonoBehaviour
    {
        HairyBallSettings settings;
        SphereField field;
        HairyBallGoal goal;
        // 장이 새로 만들어질 때(SphereField.Init)도 Changed가 울린다. 그때는 벡터 배열이 새것이라, 배열이 같을 때의 Changed만 빗질로 센다.
        IReadOnlyList<Vector3> seenVectors;

        /// <summary>왜곡 정도 0~1, 부드럽게 따라간 값. 다른 코드는 이 값을 읽는다.</summary>
        public float Level { get; private set; }
        /// <summary>왜곡 정도 0~1, 부드럽게 하기 전의 값.</summary>
        public float Raw { get; private set; }
        /// <summary>털을 한 번이라도 빗어 장이 바뀌었는지.</summary>
        public bool Touched { get; private set; }

        /// <summary>host에 왜곡 층을 붙이고(이미 있으면 그것을) 처음 상태로 돌린다.</summary>
        public static WarpLevel Attach(GameObject host, HairyBallSettings settings, SphereField field, HairyBallGoal goal)
        {
            if (host == null) return null;
            var warp = host.GetComponent<WarpLevel>();
            if (warp == null) warp = host.AddComponent<WarpLevel>();
            warp.Init(settings, field, goal);
            return warp;
        }

        public void Init(HairyBallSettings settings, SphereField field, HairyBallGoal goal)
        {
            if (this.field != null) this.field.Changed -= OnFieldChanged;
            this.settings = settings;
            this.field = field;
            this.goal = goal;
            Level = 0f;
            Raw = 0f;
            Touched = false;
            seenVectors = field != null ? field.Vectors : null;
            if (field != null) field.Changed += OnFieldChanged;
        }

        void OnDestroy()
        {
            if (field != null) field.Changed -= OnFieldChanged;
        }

        void OnFieldChanged()
        {
            if (field == null) return;
            if (!ReferenceEquals(field.Vectors, seenVectors))
            {
                seenVectors = field.Vectors; // 장이 새로 만들어졌다. 빗질이 아니다.
                return;
            }
            Touched = true;
        }

        /// <summary>털을 건드린 것으로 친다. 장의 신호 없이 확인할 때 쓴다.</summary>
        public void MarkTouched() => Touched = true;

        void Update() => Tick(Time.deltaTime);

        /// <summary>deltaSeconds만큼 시간을 보낸다. 진행도와 정리 끝은 꼬리 목표에서 읽는다. Update가 부르고, 편집기 없이 확인할 때는 직접 부른다.</summary>
        public void Tick(float deltaSeconds)
        {
            Step(deltaSeconds, goal != null ? goal.Achievement : 0f, goal != null && goal.IsCleared);
        }

        /// <summary>Tick과 같고, 진행도와 정리 끝을 직접 준다.</summary>
        public void Step(float deltaSeconds, float progress, bool cleared)
        {
            if (settings == null)
            {
                Raw = 0f;
                Level = 0f;
                return;
            }
            Raw = WarpLevelLogic.Raw(settings.warpByProgress, progress, Touched, cleared, settings.warpHealthEnabled);
            Level = WarpLevelLogic.Follow(Level, Raw, settings.warpFollowSeconds, deltaSeconds);
        }
    }
}
