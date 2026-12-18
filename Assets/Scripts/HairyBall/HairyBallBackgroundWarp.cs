// 털난 공의 배경(바닥 줄과 그림자, 뒤에 배경 그림이 생기면 그 그림)을 털 방향대로 휘게 한다.
// 매 프레임 공 둘레(윤곽 바로 안쪽)의 표본 몇 곳에서 SphereField의 털 방향을 읽어 화면에 투영하고, 셰이더 전역 값으로 넘긴다.
// 배경을 그리는 재질(HairyBallBackgroundWarp.shader)이 그 값으로 자기 정점(또는 그림 좌표)을 민다. 공, 털, 얼굴, 빗, 글자는 이 재질을 쓰지 않아 휘지 않는다.
// 배경은 보통 장면 물체로 그려지므로 픽셀 처리(240칸) 앞에서 밀리고, 밀린 결과가 픽셀 처리를 거친다.
// 씬 파일은 고치지 않는다. HairyBallBootstrap이 실행 때 공에 붙이고, 씬의 BallStageFloor에 재질을 건넨다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // 빗질과 카메라 돌리기가 끝난 뒤에 읽어, 빗은 그 프레임에 배경이 따라 휜다
    public class HairyBallBackgroundWarp : MonoBehaviour
    {
        public const int MaxSamples = 32;
        public const string ShaderName = "BeforeJam/HairyBallBackgroundWarp";

        [Tooltip("공 둘레에서 털 방향을 읽는 곳의 수(16~32).")]
        [Range(8, MaxSamples)] public int sampleCount = 24;
        [Tooltip("윤곽에서 보이는 쪽으로 들인 몫. 0이면 윤곽 바로 위라 털이 옆으로 누워 화면에서 거의 안 보이는 방향만 읽힌다.")]
        [Range(0f, 0.5f)] public float rimInset = 0.12f;

        static readonly int SamplesId = Shader.PropertyToID("_HairWarpSamples");
        static readonly int CountId = Shader.PropertyToID("_HairWarpCount");
        static readonly int BallId = Shader.PropertyToID("_HairWarpBall");
        static readonly int ParamsId = Shader.PropertyToID("_HairWarpParams");

        SphereField field;
        HairyBallGoal goal;
        HairyBallSettings settings;
        Camera viewCamera;
        Material material;
        bool ownsMaterial;
        readonly Vector4[] packed = new Vector4[MaxSamples];
        readonly HairWarpSample[] samples = new HairWarpSample[MaxSamples];

        /// <summary>마지막으로 읽은 표본(화면 자리와 미는 방향). 확인용.</summary>
        public HairWarpSample[] Samples => samples;
        /// <summary>마지막으로 넘긴 밀림의 크기(공 반지름 배). 꺼져 있으면 0.</summary>
        public float Amount { get; private set; }
        /// <summary>배경에 입힌 재질. 못 찾았으면 null.</summary>
        public Material Material => material;

        public void Init(SphereField field, HairyBallGoal goal, HairyBallSettings settings, Camera viewCamera)
        {
            this.field = field;
            this.goal = goal;
            this.settings = settings;
            this.viewCamera = viewCamera;

            if (material == null)
            {
                if (settings != null && settings.backgroundWarpMaterial != null) material = settings.backgroundWarpMaterial;
                else
                {
                    Shader shader = Shader.Find(ShaderName);
                    if (shader != null)
                    {
                        material = new Material(shader) { name = "HairyBallBackgroundWarp (runtime)" };
                        ownsMaterial = true;
                    }
                }
            }
            if (material == null)
            {
                Debug.LogWarning("HairyBallBackgroundWarp: 배경 휨 재질을 찾지 못했다. 배경은 휘지 않는다.", this);
                return;
            }
            // 씬에 이미 있는 배경 요소(바닥 줄과 공 그림자)에 미는 재질을 입힌다.
            BallStageFloor[] floors = Object.FindObjectsByType<BallStageFloor>(FindObjectsSortMode.None);
            for (int i = 0; i < floors.Length; i++)
                if (floors[i] != null) floors[i].UseMaterial(material);
        }

        void LateUpdate() => Push();

        void OnDisable() => Clear();

        void OnDestroy()
        {
            Clear();
            if (ownsMaterial && material != null) Destroy(material);
        }

        void Clear()
        {
            Amount = 0f;
            Shader.SetGlobalVector(ParamsId, Vector4.zero);
            Shader.SetGlobalFloat(CountId, 0f);
        }

        /// <summary>둘레 표본을 다시 읽어 셰이더에 넘긴다. LateUpdate가 부른다.</summary>
        public void Push()
        {
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            if (field == null || !field.IsReady || settings == null || cam == null)
            {
                Clear();
                return;
            }

            float achievement = goal != null ? goal.Achievement : 0f;
            Amount = HairWarpLogic.Amount(settings.backgroundWarp, settings.backgroundWarpStrength, achievement);
            if (Amount <= 0f)
            {
                Clear();
                return;
            }

            Transform ball = field.transform;
            Vector3 center = ball.position;
            float radius = Mathf.Abs(ball.lossyScale.x);
            Vector3 offset = cam.transform.position - center;
            float distance = offset.magnitude;
            if (radius <= 1e-5f || distance <= radius * 1.001f)
            {
                Clear(); // 카메라가 공 안에 있으면 윤곽이 없다
                return;
            }

            float aspect = cam.aspect;
            Vector3 toCamera = offset / distance;
            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, toCamera).normalized;
            Vector3 up = Vector3.Cross(right, toCamera);
            float ratio = radius / distance;

            // 화면 위 공의 가운데와 반지름: 윤곽 위 한 점을 투영해 잰다.
            Vector2 screenCenter = ToScreen(cam, center, aspect);
            Vector3 silhouette = center + toCamera * (radius * ratio) + up * (radius * Mathf.Sqrt(1f - ratio * ratio));
            float screenRadius = (ToScreen(cam, silhouette, aspect) - screenCenter).magnitude;
            if (screenRadius <= 1e-5f)
            {
                Clear();
                return;
            }

            int count = Mathf.Clamp(sampleCount, 1, MaxSamples);
            float mean = field.MeanLength();
            const float step = 0.05f; // 털 방향으로 조금 옮기는 거리(공 반지름 배)
            for (int i = 0; i < count; i++)
            {
                Vector3 normal = HairWarpLogic.RimNormal(i, count, toCamera, right, up, ratio, rimInset);
                Vector3 p = center + normal * radius;
                Vector2 at = ToScreen(cam, p, aspect);

                Vector2 push = Vector2.zero;
                Vector3 hair = field.Evaluate(ball.InverseTransformDirection(normal).normalized);
                float length = mean > 1e-6f ? Mathf.Clamp01(hair.magnitude / mean) : 0f;
                if (length > 0f)
                {
                    // 표본 위치 p와, p에 털 방향을 조금 더한 점을 각각 화면에 투영한 차이가 화면에서 보이는 털 방향이다.
                    Vector3 hairWorld = ball.TransformDirection(hair).normalized;
                    Vector2 moved = ToScreen(cam, p + hairWorld * (step * radius), aspect);
                    push = Vector2.ClampMagnitude((moved - at) / (step * screenRadius), 1f) * length;
                    float facing = Vector3.Dot(normal, (cam.transform.position - p).normalized);
                    push *= HairWarpLogic.FacingWeight(facing, rimInset);
                }
                samples[i] = new HairWarpSample(at, push);
                packed[i] = new Vector4(at.x, at.y, push.x, push.y);
            }
            for (int i = count; i < MaxSamples; i++)
            {
                samples[i] = default;
                packed[i] = Vector4.zero;
            }

            float cell = settings.backgroundWarpCellStep ? HairWarpLogic.CellSize(aspect) : 0f;
            Shader.SetGlobalVectorArray(SamplesId, packed);
            Shader.SetGlobalFloat(CountId, count);
            Shader.SetGlobalVector(BallId, new Vector4(screenCenter.x, screenCenter.y, screenRadius, Mathf.Max(0f, settings.backgroundWarpReach)));
            Shader.SetGlobalVector(ParamsId, new Vector4(Amount, cell, aspect, 0f));
        }

        // 월드 점을 화면의 높이 단위 좌표로: 세로는 뷰포트 y, 가로는 뷰포트 x에 화면비를 곱한다.
        static Vector2 ToScreen(Camera cam, Vector3 world, float aspect)
        {
            Vector3 v = cam.WorldToViewportPoint(world);
            return new Vector2(v.x * aspect, v.y);
        }
    }
}
