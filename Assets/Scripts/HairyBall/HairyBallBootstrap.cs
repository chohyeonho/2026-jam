// 털난 공 씬의 시작점. 값 에셋을 받아 벡터장, 털 메시, 영점 찾기, 붓, 꼬리 목표, 화면 글을 차례로 잇는다.
// 씬에서 부를 길은 이 한 곳에 모은다. 비워 둔 칸은 자기와 자식에서 찾는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public class HairyBallBootstrap : MonoBehaviour
    {
        [SerializeField] HairyBallSettings settings;
        [SerializeField] SphereField field;
        [SerializeField] HairRenderer hair;
        [SerializeField] ZeroFinder zeroFinder;
        [SerializeField] HairyBallBrush brush;
        [SerializeField] ZeroHud hud;
        [Tooltip("비워 두면 자기와 자식에서 찾고, 없으면 실행 때 이 오브젝트에 붙인다.")]
        [SerializeField] HairyBallGoal goal;
        [Tooltip("붓 광선이 닿을 구의 콜라이더. 장 transform의 로컬 단위 구(반지름 1)와 겹쳐야 한다.")]
        [SerializeField] SphereCollider sphereCollider;
        [SerializeField] Camera viewCamera;

        BallBackdrop backdrop;

        public SphereField Field => field;
        public BallBackdrop Backdrop => backdrop;
        public ZeroFinder ZeroFinder => zeroFinder;
        public HairyBallGoal Goal => goal;
        /// <summary>공간의 왜곡 정도 층. Build 뒤에 있다.</summary>
        public WarpLevel Warp { get; private set; }
        /// <summary>플레이어 체력 층. Build 뒤에 있다.</summary>
        public PlayerHealth Health { get; private set; }
        /// <summary>조작 안내 대화창. Build 뒤에 있다.</summary>
        public MinigameHelp Help { get; private set; }

        void Start()
        {
            Build();
        }

        public void Build()
        {
            if (settings == null)
            {
                Debug.LogError("HairyBallBootstrap: settings가 비어 있다.", this);
                return;
            }
            if (field == null) field = GetComponentInChildren<SphereField>();
            if (hair == null) hair = GetComponentInChildren<HairRenderer>();
            if (zeroFinder == null) zeroFinder = GetComponentInChildren<ZeroFinder>();
            if (brush == null) brush = GetComponentInChildren<HairyBallBrush>();
            if (hud == null) hud = GetComponentInChildren<ZeroHud>();
            if (sphereCollider == null && field != null) sphereCollider = field.GetComponentInChildren<SphereCollider>();
            if (field == null)
            {
                Debug.LogError("HairyBallBootstrap: SphereField를 찾지 못했다.", this);
                return;
            }

            // 방 그림 배경 판. 공의 자식이 아니라 공을 돌려도 화면에 고정되어 있다. 한 번만 만든다.
            if (backdrop == null)
            {
                Camera backdropCamera = viewCamera != null ? viewCamera : Camera.main;
                backdrop = BallBackdrop.Create(settings, backdropCamera, gameObject.scene);
            }

            field.Init(settings);
            if (hair != null) hair.Init(field, settings);
            if (zeroFinder != null) zeroFinder.Init(field, settings);
            if (brush != null) brush.Init(field, settings, sphereCollider, viewCamera);
            if (zeroFinder != null)
            {
                if (goal == null) goal = GetComponentInChildren<HairyBallGoal>();
                if (goal == null) goal = gameObject.AddComponent<HairyBallGoal>();
                goal.Init(field, zeroFinder, hair, settings);
            }
            if (hud != null) hud.Init(zeroFinder, goal);
            // 공간의 왜곡 정도와 플레이어 체력. 다른 코드는 Warp.Level을 읽는다. 배경 일그러짐보다 먼저 만든다(배경이 이 값을 읽는다).
            Warp = WarpLevel.Attach(gameObject, settings, field, goal);
            Health = PlayerHealth.Attach(gameObject, settings, Warp, goal, hud != null ? hud.transform : null);
            // 조작 안내 대화창(화자 이름표 없음). 들어올 때마다 띄우고, 떠 있는 동안 붓이 빗지 않고, 시간은 안내를 닫은 그 순간부터 흐른다(PlayerHealth.Tick).
            Help = MinigameHelp.Attach(gameObject, brush, hud != null ? hud.transform : null);
            // 방 그림 배경이 털 방향대로 일그러지게 값을 넘기는 부품. 배경 판에 한 번만 붙인다.
            if (backdrop != null)
            {
                BallBackdropWarp warp = backdrop.GetComponent<BallBackdropWarp>();
                if (warp == null) warp = backdrop.gameObject.AddComponent<BallBackdropWarp>();
                warp.Init(backdrop, field, zeroFinder, goal, settings, viewCamera);
                // 배경이 일그러지는 세기와 체력이 줄어드는 빠르기가 같은 값(Warp.Level)이 되게 잇는다.
                warp.UseWarpLevel(Warp);
            }
            // 바닥(가로 줄과 그림자)에 값 에셋을 넘긴다. 가로 줄은 stageFloorLine이 켜져 있을 때만 보인다.
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (BallStageFloor floor in root.GetComponentsInChildren<BallStageFloor>(true)) floor.Init(settings);
            }
            // 확인용 점은 평소에 숨기고 F1로 켜고 끈다. 표지는 장 오브젝트 아래에 생긴다.
            if (field.GetComponent<DebugMarkersToggle>() == null) field.gameObject.AddComponent<DebugMarkersToggle>();
        }
    }
}
