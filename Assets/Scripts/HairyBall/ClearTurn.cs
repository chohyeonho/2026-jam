// 정리가 끝난 순간(HairyBallGoal.Cleared) 공을 스스로 돌려 꼬리 쪽이 화면을 향하게 한다. 셈은 ClearTurnLogic에 있다.
// 꼬리 자리는 얼굴의 정반대편이라, 얼굴이 화면을 본 채 끝나면 다 자란 꼬리가 공 뒤에 가려 안 보이기 때문이다.
// 도는 동안과 그 뒤에는 공 돌리기와 휠(OrbitCamera), 빗질(HairyBallBrush) 입력을 막고, 퍼즐을 닫는 기다림(HairyBallGoal)은 다 돈 뒤부터 세게 한다.
// 공 오브젝트를 돌리므로 털, 얼굴, 꼬리, 동그라미가 함께 돈다. HairyBallBootstrap이 붙인다. 값 에셋의 clearTurnEnabled를 끄면 아무것도 하지 않는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public class ClearTurn : MonoBehaviour
    {
        HairyBallSettings settings;
        HairyBallGoal goal;
        HairyBallBrush brush;
        SphereField field;
        Camera viewCamera;
        OrbitCamera orbit;
        Transform ball;
        Quaternion start;
        Quaternion target;
        float elapsed;
        bool blocked;

        /// <summary>지금 스스로 도는 중인지.</summary>
        public bool IsTurning { get; private set; }
        /// <summary>다 돌았는지(정리가 끝나 한 번 돈 뒤).</summary>
        public bool IsDone { get; private set; }

        /// <summary>host에 이 부품을 한 번만 붙이고 잇는다.</summary>
        public static ClearTurn Attach(GameObject host, HairyBallSettings settings, HairyBallGoal goal, HairyBallBrush brush, SphereField field, Camera viewCamera)
        {
            if (host == null) return null;
            ClearTurn turn = host.GetComponent<ClearTurn>();
            if (turn == null) turn = host.AddComponent<ClearTurn>();
            turn.Init(settings, goal, brush, field, viewCamera);
            return turn;
        }

        public void Init(HairyBallSettings settings, HairyBallGoal goal, HairyBallBrush brush, SphereField field, Camera viewCamera)
        {
            if (this.goal != null) this.goal.Cleared -= OnCleared;
            Release();
            this.settings = settings;
            this.goal = goal;
            this.brush = brush;
            this.field = field;
            this.viewCamera = viewCamera;
            IsTurning = false;
            IsDone = false;
            elapsed = 0f;
            if (goal != null) goal.Cleared += OnCleared;
        }

        void OnDestroy()
        {
            if (goal != null) goal.Cleared -= OnCleared;
        }

        void OnCleared()
        {
            if (settings == null || !settings.clearTurnEnabled || field == null || goal == null) return;
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null) return;
            orbit = cam.GetComponent<OrbitCamera>();
            if (orbit == null) orbit = FindFirstObjectByType<OrbitCamera>();
            // 오른쪽 끌기가 돌리는 것과 같은 오브젝트를 돌린다. 없으면 장 오브젝트다.
            ball = orbit != null && orbit.Target != null ? orbit.Target : field.transform;

            Vector3 tailWorld = field.transform.TransformDirection(goal.TailDirection);
            start = ball.rotation;
            target = ClearTurnLogic.Target(start, tailWorld, -cam.transform.forward, cam.transform.up, settings.clearTurnSideDegrees);
            elapsed = 0f;
            IsTurning = true;
            IsDone = false;

            blocked = true;
            if (orbit != null) orbit.InputBlocked = true;
            if (brush != null) brush.InputBlocked = true;
            goal.HoldFinish(true);
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>deltaSeconds만큼 돌린다. Update가 부르고, 편집기 없이 확인할 때는 직접 부른다.</summary>
        public void Tick(float deltaSeconds)
        {
            if (!IsTurning || ball == null) return;
            elapsed += Mathf.Max(0f, deltaSeconds);
            float t = ClearTurnLogic.Progress(elapsed, settings != null ? settings.clearTurnSeconds : 0f);
            ball.rotation = ClearTurnLogic.At(start, target, t, true);
            if (t < 1f) return;
            IsTurning = false;
            IsDone = true;
            // 다 돌았다: 이제부터 퍼즐을 닫는 기다림을 센다. 입력은 계속 막아 둔다.
            if (goal != null) goal.HoldFinish(false);
        }

        // 다시 이을 때(Init) 막아 둔 입력과 기다림을 푼다.
        void Release()
        {
            if (!blocked) return;
            blocked = false;
            if (orbit != null) orbit.InputBlocked = false;
            if (brush != null) brush.InputBlocked = false;
        }
    }
}
