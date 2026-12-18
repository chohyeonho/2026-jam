// 털난 공의 털을 세 층으로 그린다.
// 1. 바탕 털: 공 몸(Body)에 HairyBallSettings.bodyMaterial(FurBody 셰이더)을 입힌다. 빛 띠 다섯 색에 작은 점과 짧은 획이 빽빽하다.
// 2. 털결 다발: 뿌리는 피보나치 구로 고르게 두고, 뿌리마다 가닥 몇 개(strandsPerBundle)가 나란히 벡터장 쪽으로 표면에 눕는다.
//    가닥은 격자 두세 칸짜리 작은 획(마디 세 줄, 정점 6개)이고, 뿌리에서 서서 나와 끝이 털결 쪽으로 눕는 호로 휜다(HairStrandShape).
//    벡터가 짧아져도 길이는 기본 길이 아래로 줄이지 않는다.
//    털이 뾰족하게 솟는 지점(털난 공 정리의 0, 영점) 바로 둘레에서만 털끝이 조금 일어서고 그 지점 쪽으로 모인다.
//    획 넷에 셋은 표면에 누워 MaxHeight보다 높이 나가지 않는다. 넷에 하나(보송 획)는 더 서서 FluffMaxHeight까지 나가,
//    공은 둥근 덩어리로 남으면서 윤곽에서만 털 점이 한두 칸 삐져나와 보송하다.
// 3. 솟는 털: 튀어나온 곳(ZeroFinder.Tufts)마다 둘레 털보다 긴 올 몇 개(긴 올 하나와 양옆의 짧은 올 둘에서 넷)가 한 뿌리에서 나와
//    한쪽(화면에서 공 중심 반대쪽, 위로 조금 기운 쪽)으로 함께 기울어 솟는다. 사방으로 벌어지지 않는다(HairSpikeLogic의 Tuft 셈).
//    기우는 쪽이 카메라에 달려 있어, 카메라가 공에 대해 움직인 프레임에는 솟는 털만 다시 놓는다. 색은 둘레 털과 같은 셈으로 받는다(따로 어두운 색이 없다).
//    털이 밖으로 퍼지거나 안으로 모여 솟는 곳(ZeroFinder.Spikes) 둘레 털을 어두운 띠 쪽으로 미는 값(spikeDarken, 정점 UV0의 x)은 지금 0이라 밀지 않는다.
//    털이 빙 돌기만 하는 지점에는 둘레 표시가 없다.
// 색은 FurStrand 셰이더가 뿌리 법선과 화면 왼쪽 위 빛으로 털 팔레트 띠를 고른다. 이 스크립트는 정점 값만 넣는다.
// 장이나 영점이 바뀐 프레임에 한 번 정점을 고친다. 꼬리 목표의 진척(SetProgress)이 오르면 털 길이가 고르게 되고 꼬리 둘레 털이 조금 굵어진다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeforeJam.HairyBall
{
    public class HairRenderer : MonoBehaviour
    {
        // 가닥 하나의 마디 줄 수(뿌리 줄 포함). 3줄이면 획 하나가 사각형 둘(정점 6개)이고, 가운데 마디가 호만큼 들려
        // 뿌리는 법선 쪽으로 서고 끝은 털결 쪽으로 눕는 휜 올이 된다(HairStrandShape).
        const int Rows = HairStrandShape.Rows;
        const int VertsPerStrand = Rows * 2;
        const int IndicesPerStrand = (Rows - 1) * 6;
        // 솟는 털을 그릴 수 있는 영점 수의 끝. 넘는 영점은 둘레 털만 선다.
        const int MaxSpikePoints = 8;
        // 가닥 끝 너비 / 뿌리 너비. 끝이 바늘처럼 뾰족해지지 않고 점 한 칸으로 찍힌다.
        const float TipWidthRatio = 0.7f;
        // 다발 안 가닥이 부채처럼 벌어지는 몫(가닥 하나 건널 때).
        const float StrandFan = 0.04f;
        // 벡터가 길 때 털 길이가 늘어나는 배율의 위 한도.
        const float MaxLengthScale = 1.2f;
        // 누운 획의 끝을 법선 쪽으로 드는 몫(길이에 대한 비). 획마다 0.4~1.6배로 다르다. 누운 획은 표면에 붙어 점 결을 만든다.
        const float TipLift = 0.35f;
        // 털결 가닥이 표면에서 나갈 수 있는 높이의 위 한도(구 반지름 1 기준). 격자 두 칸쯤이다.
        const float MaxHeight = 0.05f;
        // 보송 획의 몫(획 넷에 하나), 그 끝을 법선 쪽으로 드는 몫(획마다 0.4~1.6배), 그 높이 한도(격자 네 칸쯤).
        // 보송 획의 끝이 표면에서 0.03~0.09 솟아 윤곽에서 점이 한두 칸, 많게는 서너 칸 삐져나온다.
        // 지금은 0이다: 윤곽의 삐죽함은 방향 획 겹(DirectionStrokeLayer)이 맡고, 빗은 자리의 윤곽은 매끈해야 한다. 예전 값은 0.25였다.
        const float FluffShare = 0f;
        const float FluffLift = 0.9f;
        const float FluffMaxHeight = 0.09f;
        // 솟는 털 한 가닥 길이의 위 한도(HairSpikeLogic.MaxLength)와, 표면에서 나갈 수 있는 높이의 위 한도. 지점 동그라미(반지름 0.2) 안에 든다.
        const float SpikeMaxLength = HairSpikeLogic.MaxLength;
        const float SpikeMaxHeight = 0.12f;
        // 솟는 지점 한가운데에서 털이 법선 쪽으로 서는 몫의 위 한도.
        const float SwirlStand = 0.4f;
        // 털 너비 배율의 위 한도.
        const float MaxWidthScale = 1.3f;
        // 진척 1일 때 꼬리 한가운데 털끝을 법선 쪽으로 더 드는 몫.
        const float TailLift = 0.04f;

        [Tooltip("털 재질. HairyBallSettings.furMaterial이 있으면 그것을 쓴다.")]
        [SerializeField] Material hairMaterial;
        [Tooltip("뿌리를 구 표면에서 띄우는 높이(구 반지름 1 기준). 몸통 구와 겹쳐 깜박이지 않게 한다.")]
        [SerializeField] float rootLift = 0.002f;
        [Tooltip("비워 두면 구 위에 그린다. 있으면 털 뿌리와 방향을 그 표면(2층 고양이 몸)으로 옮긴다.")]
        [SerializeField] BeforeJam.HairyCat.HairSurface surface;

        SphereField field;
        ZeroFinder finder;
        HairyBallSettings settings;
        GameObject hairObject;
        Mesh mesh;
        Vector3[] roots;
        int[] rootTriangles;
        Vector3[] rootBary;
        Vector3[] positions;
        Vector3[] normals;
        // 정점마다 띠를 어둡게 미는 값(x). 털이 뾰족하게 솟는 지점 둘레 털만 0보다 크다. 셰이더가 UV0으로 읽는다.
        Vector2[] shades;
        int strandsPerBundle;
        int spikeStrands;
        bool dirty;
        float progress;
        // 솟는 털이 기울 쪽을 정하는 카메라(털의 로컬 좌표). 없으면 지점의 바깥쪽 축을 보는 쪽으로 친다.
        Camera viewCamera;
        int cameraLookFrame = -1;
        bool hasCamera;
        bool cameraOrthographic;
        Vector3 cameraLocal;
        Vector3 cameraUpLocal = Vector3.up;
        Vector3 cameraForwardLocal = Vector3.forward;
        // 지금 솟는 털을 그린 지점 수.
        int spikeSlotsUsed;
        // 별똥별로 뭉쳐 아직 빗어 풀지 않은 자리(xyz: 닿은 자리, 장의 로컬 단위 벡터. w: 아직 엉킨 몫 0~1). MeteorTangle이 준다.
        // 그리는 법만 바꾼다(엉킨 결). 장의 벡터와 진행률 셈에는 들지 않는다.
        readonly List<Vector4> tangles = new List<Vector4>();

        /// <summary>별똥별로 뭉쳐 아직 안 풀린 자리들을 준다(xyz 닿은 자리, w 아직 엉킨 몫 0~1). 그 둘레 털은 엉킨 결로 그린다. 다음 LateUpdate에 털을 한 번 고친다.</summary>
        public void SetTangles(IReadOnlyList<Vector4> marks)
        {
            tangles.Clear();
            if (marks != null) for (int i = 0; i < marks.Count; i++) if (marks[i].w > 0.001f) tangles.Add(marks[i]);
            dirty = true;
        }

        // 뿌리 n이 별똥별로 뭉친 자리 안이면 엉킨 몫(한가운데 1, meteorTangleRadius 끝에서 0, 그 자리의 아직 엉킨 몫을 곱한다)과 그 자리를 준다. 여러 자리가 겹치면 가장 센 것.
        float TangleWeight(Vector3 n, out Vector3 center)
        {
            center = Vector3.zero;
            if (tangles.Count == 0 || settings == null) return 0f;
            float radius = settings.meteorTangleRadius > 0f ? Mathf.Min(settings.meteorTangleRadius, settings.meteorRadius) : settings.meteorRadius;
            if (radius <= 1e-4f) return 0f;
            float best = 0f;
            for (int t = 0; t < tangles.Count; t++)
            {
                Vector3 c = new Vector3(tangles[t].x, tangles[t].y, tangles[t].z);
                if (c.sqrMagnitude < 1e-12f) continue;
                c.Normalize();
                float distance = Mathf.Acos(Mathf.Clamp(Vector3.Dot(n, c), -1f, 1f));
                if (distance >= radius) continue;
                float u = distance / radius;
                float w = (1f - u * u * (3f - 2f * u)) * Mathf.Clamp01(tangles[t].w);
                if (w <= best) continue;
                best = w;
                center = c;
            }
            return best;
        }

        public Mesh Mesh => mesh;
        /// <summary>꼬리 목표의 진척 0~1. 꼬리 둘레 털이 굵어지고 나머지 털 길이가 고르게 되는 정도다.</summary>
        public float Progress => progress;

        /// <summary>진척을 바꾼다. 값이 바뀐 때만 다음 LateUpdate에 털을 한 번 고친다.</summary>
        public void SetProgress(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, progress)) return;
            progress = value;
            dirty = true;
        }

        public void Init(SphereField field, HairyBallSettings settings)
        {
            if (this.field != null) this.field.Changed -= OnChanged;
            if (finder != null) finder.Found -= OnChanged;
            this.field = field;
            this.settings = settings;
            // 털이 뾰족하게 솟는 지점 둘레 털과 솟는 털을 그리려고 같은 공의 영점 찾기를 읽는다. 없으면 둘 다 그리지 않는다.
            finder = GetComponent<ZeroFinder>();
            ApplyBodyMaterial();
            BuildRoots();
            BuildMesh();
            field.Changed += OnChanged;
            if (finder != null) finder.Found += OnChanged;
            UpdateHair();
        }

        void OnDestroy()
        {
            if (field != null) field.Changed -= OnChanged;
            if (finder != null) finder.Found -= OnChanged;
            if (mesh != null) Destroy(mesh);
        }

        void OnChanged() => dirty = true;

        /// <summary>center(장의 로컬 단위 벡터) 둘레 radiusRadians 안의 털끝을 바깥으로 height까지(한가운데에서 가장 많이, 반지름 끝에서 0) 민다. 뿌리는 그대로라 털이 그 자리에서 부푼다.
        /// 이번 프레임의 털 위에 한 번 얹는 것이고, 다음 프레임에 털을 다시 그리게 해 둔다. 부푸는 동안 매 프레임 털이 그려진 뒤(LateUpdate 뒤)에 부른다. height가 0이면 다시 그리게만 한다. 별똥별(MeteorTangle)이 쓴다.</summary>
        public void Bump(Vector3 center, float radiusRadians, float height)
        {
            dirty = true;
            if (mesh == null || positions == null || height <= 0f || radiusRadians <= 0f || center.sqrMagnitude < 1e-12f) return;
            Vector3 c = center.normalized;
            int strands = positions.Length / VertsPerStrand;
            for (int s = 0; s < strands; s++)
            {
                int v = s * VertsPerStrand;
                Vector3 strandRoot = (positions[v] + positions[v + 1]) * 0.5f;
                if (strandRoot.sqrMagnitude < 1e-8f) continue;
                Vector3 n = strandRoot.normalized;
                float distance = Mathf.Acos(Mathf.Clamp(Vector3.Dot(n, c), -1f, 1f));
                if (distance >= radiusRadians) continue;
                float u = distance / radiusRadians;
                float weight = 1f - u * u * (3f - 2f * u);
                Vector3 spread = Vector3.ProjectOnPlane(n - c, n);
                spread = spread.sqrMagnitude > 1e-10f ? spread.normalized : Vector3.zero;
                for (int r = 1; r < Rows; r++)
                {
                    Vector3 push = (n + spread * (0.6f * u)) * (height * weight * r / (Rows - 1)); // 바깥으로 솟으면서 닿은 자리에서 옆으로도 벌어져, 정면에서 봐도 부푼 것이 보인다
                    positions[v + r * 2] += push;
                    positions[v + r * 2 + 1] += push;
                }
            }
            mesh.SetVertices(positions);
        }

        void LateUpdate()
        {
            bool cameraMoved = ReadCamera();
            if (dirty)
            {
                dirty = false;
                UpdateHair();
                return;
            }
            // 솟는 털은 카메라 쪽에 맞춰 기운다. 카메라가 공에 대해 움직였고 솟는 털이 있으면 그 층만 다시 놓는다.
            if (!cameraMoved || spikeSlotsUsed == 0 || mesh == null || field == null || !field.IsReady) return;
            WriteSpikes(finder != null ? finder.Tufts : null);
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
        }

        // 카메라의 자리와 위쪽을 털의 로컬 좌표로 읽어 둔다. 지난번과 달라졌으면 true.
        bool ReadCamera()
        {
            Camera cam = ViewCamera();
            if (cam == null || hairObject == null)
            {
                bool had = hasCamera;
                hasCamera = false;
                return had;
            }
            Transform hairTransform = hairObject.transform;
            Transform view = cam.transform;
            Vector3 position = hairTransform.InverseTransformPoint(view.position);
            Vector3 up = hairTransform.InverseTransformDirection(view.up);
            Vector3 forward = hairTransform.InverseTransformDirection(view.forward);
            bool moved = !hasCamera || cameraOrthographic != cam.orthographic
                || (position - cameraLocal).sqrMagnitude > 1e-6f || (up - cameraUpLocal).sqrMagnitude > 1e-6f || (forward - cameraForwardLocal).sqrMagnitude > 1e-6f;
            hasCamera = true;
            cameraOrthographic = cam.orthographic;
            cameraLocal = position;
            cameraUpLocal = up;
            cameraForwardLocal = forward;
            return moved;
        }

        // 공과 같은 씬의 켜진 카메라를 먼저 쓴다. 없으면 Camera.main. 한 번 찾으면 쥐고 있고, 없을 때는 30프레임마다 다시 찾는다.
        Camera ViewCamera()
        {
            if (viewCamera != null && viewCamera.isActiveAndEnabled) return viewCamera;
            if (cameraLookFrame >= 0 && Time.frameCount - cameraLookFrame < 30) return null;
            cameraLookFrame = Time.frameCount;
            viewCamera = null;
            Camera[] all = Camera.allCameras;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.scene == gameObject.scene)
                {
                    viewCamera = all[i];
                    break;
                }
            }
            if (viewCamera == null) viewCamera = Camera.main;
            return viewCamera;
        }

        // 바탕 털 층: 장 아래 몸(Body)의 재질을 바탕 털 재질로 바꾼다. 장면 파일은 고치지 않는다.
        void ApplyBodyMaterial()
        {
            if (settings.bodyMaterial == null) return;
            Transform body = field.transform.Find("Body");
            Renderer bodyRenderer = body != null ? body.GetComponent<Renderer>() : null;
            if (bodyRenderer != null) bodyRenderer.sharedMaterial = settings.bodyMaterial;
        }

        void BuildRoots()
        {
            int count = Mathf.Max(1, settings.hairCount);
            roots = new Vector3[count];
            rootTriangles = new int[count];
            rootBary = new Vector3[count];
            float goldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count;
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float phi = i * goldenAngle;
                roots[i] = new Vector3(Mathf.Cos(phi) * ring, y, Mathf.Sin(phi) * ring).normalized;
                field.FindTriangle(roots[i], out int tri, out Vector3 bary);
                rootTriangles[i] = Mathf.Max(0, tri);
                rootBary[i] = bary;
            }
        }

        void BuildMesh()
        {
            if (hairObject == null)
            {
                // 털 정점은 장의 로컬 단위 구 좌표라 장의 transform 아래에 둔다.
                hairObject = new GameObject("Hair", typeof(MeshFilter), typeof(MeshRenderer));
                hairObject.transform.SetParent(field.transform, false);
            }
            if (mesh != null) Destroy(mesh);
            mesh = new Mesh { name = "Hair", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();

            strandsPerBundle = Mathf.Max(1, settings.strandsPerBundle);
            spikeStrands = Mathf.Max(0, settings.spikeStrandCount);
            int bundleStrands = roots.Length * strandsPerBundle;
            int strands = bundleStrands + MaxSpikePoints * spikeStrands;
            positions = new Vector3[strands * VertsPerStrand];
            normals = new Vector3[positions.Length];
            shades = new Vector2[positions.Length];
            var colors = new Color[positions.Length];
            var indices = new int[strands * IndicesPerStrand];
            for (int s = 0; s < strands; s++)
            {
                // 정점 색: r 뿌리 0 ~ 끝 1, g 가닥마다 다른 값(셰이더가 띠를 흔든다), b 솟는 털이면 1.
                float kind = s >= bundleStrands ? 1f : 0f;
                // 다발의 가닥은 같은 값을 받아 다발 하나가 한 색 줄이 되고, 옆 다발과 밝고 어두운 줄이 번갈아 보인다.
                float jitter = s < bundleStrands ? Hash01((s / strandsPerBundle) * 3 + 1) : Hash01(s * 3 + 1);
                int v = s * VertsPerStrand;
                for (int r = 0; r < Rows; r++)
                {
                    var c = new Color(r / (float)(Rows - 1), jitter, kind, 1f);
                    colors[v + r * 2] = c;
                    colors[v + r * 2 + 1] = c;
                }
                // 줄 r의 왼쪽 a, 오른쪽 a+1, 다음 줄 왼쪽 a+2, 오른쪽 a+3. 차례 a,a+3,a+1 / a,a+2,a+3은 바깥(법선 쪽)에서 앞면이다.
                int k = s * IndicesPerStrand;
                for (int r = 0; r < Rows - 1; r++)
                {
                    int a = v + r * 2;
                    indices[k++] = a; indices[k++] = a + 3; indices[k++] = a + 1;
                    indices[k++] = a; indices[k++] = a + 2; indices[k++] = a + 3;
                }
            }
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, shades);
            mesh.SetTriangles(indices, 0, false);
            // 가닥은 표면에서 높이 한도 안에 있다. 다른 표면(고양이 몸)으로 옮겨질 때를 보아 넉넉히 잡는다.
            float reach = 1f + rootLift + settings.hairLength * 2f + SpikeMaxLength * 2f;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * reach));

            hairObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = hairObject.GetComponent<MeshRenderer>();
            Material material = settings.furMaterial != null ? settings.furMaterial : hairMaterial;
            if (material != null) meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        public void UpdateHair()
        {
            if (field == null || !field.IsReady || mesh == null) return;
            float mean = field.MeanLength();
            if (mean < 1e-6f) mean = 1f;
            float halfWidth = settings.hairWidth * 0.5f;
            float spread = Mathf.Max(0f, settings.bundleSpread);
            float curl = Mathf.Clamp01(settings.strandCurl);
            float middle = (strandsPerBundle - 1) * 0.5f;
            Vector3 tail = HairyBallGoal.TailOf(settings);
            float tailRadius = Mathf.Max(1f, settings.tailRadiusDegrees);
            float bulge = Mathf.Max(1f, settings.tailBulge);
            float standUp = Mathf.Max(0f, settings.standUpLength);
            float swirlRadius = Mathf.Max(0f, settings.swirlRadiusDegrees);
            float swirlWidth = Mathf.Max(1f, settings.swirlWidthScale);
            float swirlHeight = Mathf.Max(1f, settings.swirlHeightScale);
            float spikeConverge = Mathf.Clamp01(settings.spikeConverge);
            float spikeDarken = Mathf.Max(0f, settings.spikeDarken);
            // 둘레 털을 세우고 어둡게 하는 것은 털이 퍼지거나 모여 솟는 곳에만 한다. 털이 빙 돌기만 하는 지점 둘레는 그대로 둔다.
            IReadOnlyList<Zero> zeros = finder != null ? finder.Spikes : null;
            for (int i = 0; i < roots.Length; i++)
            {
                Vector3 n = roots[i];
                // 꼬리 둘레 몫 w: 꼬리 한가운데 1, 꼬리 둘레 반경 끝에서 0으로 부드럽게 준다.
                float w = progress > 0f ? 1f - Mathf.SmoothStep(0f, 1f, Vector3.Angle(n, tail) / tailRadius) : 0f;
                Vector3 v = field.EvaluateAt(rootTriangles[i], rootBary[i], n);
                float magnitude = v.magnitude;
                Vector3 root = n * (1f + rootLift);
                // 눕는 쪽 접선. 영점 위면 대체 접선을 쓴다. 가닥 폭 방향도 이 접선으로 정해 털이 서도 폭이 0이 되지 않는다.
                Vector3 tangent = magnitude > 1e-6f
                    ? v / magnitude
                    : Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
                float relative = magnitude / mean;
                // 벡터가 짧아도 털 길이는 기본 길이 아래로 줄이지 않는다.
                float length = settings.hairLength * Mathf.Clamp(relative, 1f, MaxLengthScale);
                // 진척이 오르면 털 길이를 기본 길이 쪽으로 고르게(매끈하게) 한다.
                if (progress > 0f) length = Mathf.Lerp(length, settings.hairLength, progress);
                float width = halfWidth;
                // 꼬리 둘레 털은 진척만큼 길이가 아니라 너비로 조금 부푼다.
                if (progress > 0f) width *= 1f + (bulge - 1f) * progress * w;
                // 털은 표면에 눕는다. 털이 뾰족하게 솟는 지점 바로 둘레(swirlRadiusDegrees 안)에서만, 벡터가 짧은 만큼 조금 일어서고
                // 더 굵어지며, 털끝을 그 지점 위 낮은 꼭짓점 쪽으로 기울여 털끝들이 한 점으로 모이게 한다.
                Vector3 dir = tangent;
                float swirl = SwirlWeight(n, zeros, swirlRadius, tail, tailRadius, progress, out Vector3 spikeAxis);
                if (swirl > 0f)
                {
                    float stand = standUp > 1e-6f ? 1f - SmoothStep01(relative / standUp) : 0f;
                    dir = Vector3.Lerp(tangent, n, stand * swirl * SwirlStand);
                    width *= Mathf.Lerp(1f, swirlWidth, swirl);
                    // 솟는 지점 둘레의 획은 조금 길어져, 길이와 방향 차이로 그 지점이 읽힌다.
                    length *= Mathf.Lerp(1f, 1.5f, swirl);
                    // 꼭짓점: 그 지점의 바깥쪽 축(공 중심에서 영점으로 가는 방향) 위, 높이 한도 안.
                    Vector3 apex = spikeAxis * (1f + rootLift + Mathf.Min(MaxHeight, settings.hairLength * swirlHeight));
                    Vector3 toApex = apex - root;
                    if (toApex.sqrMagnitude > 1e-12f)
                        dir = Vector3.Lerp(dir.normalized, toApex.normalized, swirl * spikeConverge);
                }
                // 별똥별로 뭉쳐 아직 안 풀린 자리: 결이 닿은 자리를 도는 소용돌이 쪽으로 돌고, 다발마다 엇갈리며, 다발 둘에 하나는 삐죽 서고 조금 길다.
                // 색 띠도 한 칸쯤 어두운 쪽으로 밀어, 둘레의 가지런한 털과 결, 모양, 밝기가 함께 다르다. 빗어 풀면 이 몫이 줄어 제 결로 돌아온다.
                float tangle = TangleWeight(n, out Vector3 tangleCenter);
                float tangleCap = MaxHeight;
                if (tangle > 0f)
                {
                    Vector3 around = Vector3.Cross(tangleCenter, n);
                    around = around.sqrMagnitude > 1e-10f ? around.normalized : tangent;
                    float jitter = (Hash01(i * 41 + 17) - 0.5f) * 140f; // 다발마다 소용돌이에서 ±70도까지 엇갈린다
                    Vector3 swirlDir = Quaternion.AngleAxis(jitter, n) * around;
                    Vector3 flat = dir.sqrMagnitude > 1e-12f ? dir.normalized : tangent;
                    dir = Vector3.Slerp(flat, swirlDir, tangle * settings.meteorTangleSwirl);
                    if (Hash01(i * 53 + 29) < 0.5f)
                    {
                        dir = Vector3.Lerp(dir, n, tangle * settings.meteorTangleStand);
                        tangleCap = Mathf.Lerp(MaxHeight, FluffMaxHeight, tangle * settings.meteorTangleStand);
                    }
                    length *= 1f + 0.3f * tangle;
                }
                width = Mathf.Min(width, halfWidth * MaxWidthScale);
                dir = dir.sqrMagnitude > 1e-12f ? dir.normalized : n;
                // 가닥 폭 쪽은 눕는 쪽에 수직이다. 엉킨 털은 결이 돌았으니 돈 결에 맞춘다(그래야 옆으로 돈 가닥도 폭이 남는다).
                Vector3 sideBase = tangent;
                if (tangle > 0f)
                {
                    Vector3 onSurface = Vector3.ProjectOnPlane(dir, n);
                    if (onSurface.sqrMagnitude > 1e-8f) sideBase = onSurface.normalized;
                }
                Vector3 side = Vector3.Cross(n, sideBase).normalized;
                // 털끝은 아주 조금만 든다. 꼬리 둘레 털은 진척만큼 조금 더 든다.
                Vector3 lift = n * (TipLift + TailLift * progress * w);
                // 털이 뾰족하게 솟는 지점 둘레 털은 그 지점에 가까울수록 어두운 띠 쪽으로 민다.
                var shade = new Vector2(Mathf.Max(HairSpikeLogic.Darken(spikeDarken, swirl), tangle * settings.meteorTangleDarken), 0f);
                for (int s = i * strandsPerBundle * VertsPerStrand, end = s + strandsPerBundle * VertsPerStrand; s < end; s++) shades[s] = shade;
                for (int j = 0; j < strandsPerBundle; j++)
                {
                    int strand = i * strandsPerBundle + j;
                    float offset = j - middle;
                    float h = Hash01(strand * 13 + 5);
                    // 가닥은 다발 너비 쪽으로 나란히, 뿌리 앞뒤로 조금 어긋나게 둔다. 길이도 가닥마다 0.85~1.15배로 다르다.
                    Vector3 strandRoot = root + side * (offset * spread) + tangent * ((h - 0.5f) * spread);
                    Vector3 strandDir = (dir + side * (offset * StrandFan)).normalized;
                    float strandLength = length * (0.6f + 0.8f * h);
                    // 다발의 가닥은 모두 같은 쪽으로 휜다. 그래서 다발마다 곡선 털결이 같은 쪽으로 흐른다.
                    Vector3 bend = side * (curl * strandLength * (0.7f + 0.6f * Hash01(i * 7 + 3)));
                    // 엉킨 털은 가닥마다 이쪽저쪽으로 더 말려 꼬인 결이 된다.
                    if (tangle > 0f) bend *= Mathf.Lerp(1f, Hash01(strand * 61 + 3) < 0.5f ? -2f : 2f, tangle);
                    float liftScale = 0.4f + 1.2f * Hash01(strand * 17 + 9);
                    // 보송 획: 획마다 고정된 값으로 고른 일부(FluffShare)는 표면에서 더 서고 높이 한도도 높다.
                    // 가운데에서는 선 획이 누운 획과 겹쳐 점 결이 그대로이고, 윤곽에서만 그 끝이 한두 칸 삐져나온다.
                    bool fluff = Hash01(strand * 23 + 7) < FluffShare;
                    Vector3 strandReach = fluff
                        ? (strandDir + n * (FluffLift * liftScale)) * strandLength
                        : (strandDir + lift * liftScale) * strandLength;
                    WriteStrand(strand, strandRoot, strandReach, bend, side, width, n, fluff ? FluffMaxHeight : tangleCap);
                }
                if (surface != null) surface.Place(i, n, root, positions, normals, i * strandsPerBundle * VertsPerStrand, strandsPerBundle * VertsPerStrand);
            }
            ReadCamera();
            WriteSpikes(finder != null ? finder.Tufts : null);
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, shades);
        }

        // 솟는 털 층: 튀어나온 곳마다 둘레 털보다 긴 올 몇 개가 한 뿌리에서 나와 한쪽으로 함께 기울어 솟는다.
        // 가운데 올이 가장 길고 양옆 올은 짧으며, 올마다 길이와 기울기가 조금씩 다르다. 사방으로 벌어지지 않아 별이나 점 도장으로 읽히지 않는다.
        void WriteSpikes(IReadOnlyList<Zero> zeros)
        {
            int first = roots.Length * strandsPerBundle;
            // 솟는 털은 둘레 털보다 길다(가닥 기본 길이 x spikeLengthScale, 한도와 아래 끝은 HairSpikeLogic).
            float length = HairSpikeLogic.SpikeLength(settings);
            float halfWidth = settings.spikeWidth * 0.5f;
            int used = Mathf.Min(spikeStrands, HairSpikeLogic.TuftMaxStrands);
            int slot = 0;
            if (zeros != null)
            {
                for (int z = 0; z < zeros.Count && slot < MaxSpikePoints; z++)
                {
                    if (zeros[z].index == 0 || zeros[z].position.sqrMagnitude < 1e-12f) continue;
                    Vector3 axis = zeros[z].position.normalized;
                    // 꼬리 둘레 반경 안에 든 지점의 솟는 털은 진척만큼 짧아지고, 끝나면 보이지 않는다.
                    float fade = progress > 0f && Vector3.Angle(axis, HairyBallGoal.TailOf(settings)) < Mathf.Max(1f, settings.tailRadiusDegrees) ? 1f - progress : 1f;
                    if (fade <= 0.01f) continue;
                    Vector3 basePoint = axis * (1f + rootLift);
                    // 보는 쪽: 지점에서 카메라로 가는 방향. 카메라가 없으면 바깥쪽 축을 쓴다(정면에서 보는 셈).
                    Vector3 toCamera = !hasCamera ? axis : cameraOrthographic ? -cameraForwardLocal : cameraLocal - basePoint;
                    if (toCamera.sqrMagnitude < 1e-12f) toCamera = axis;
                    toCamera.Normalize();
                    Vector3 lean = HairSpikeLogic.TuftLean(axis, toCamera, hasCamera ? cameraUpLocal : Vector3.up);
                    Vector3 sideways = Vector3.Cross(toCamera, lean);
                    for (int k = 0; k < spikeStrands; k++)
                    {
                        int strand = first + slot * spikeStrands + k;
                        if (k >= used)
                        {
                            // 쓰지 않는 올은 공 한가운데 한 점으로 접는다.
                            for (int v = strand * VertsPerStrand, end = v + VertsPerStrand; v < end; v++)
                            {
                                positions[v] = Vector3.zero;
                                normals[v] = Vector3.up;
                            }
                            continue;
                        }
                        float h = Hash01(strand * 31 + 11);
                        Vector3 strandDir = HairSpikeLogic.TuftDirection(k, axis, lean, toCamera, h);
                        float strandLength = length * HairSpikeLogic.TuftLengthShare(k, Hash01(strand * 37 + 5)) * fade;
                        // 올의 폭은 보는 쪽에 수직으로 펴서, 어느 쪽에서 보아도 가는 올로 보인다.
                        Vector3 side = Vector3.Cross(strandDir, toCamera);
                        side = side.sqrMagnitude > 1e-10f ? side.normalized : sideways;
                        float offset = ((k & 1) == 1 ? 1f : -1f) * HairSpikeLogic.TuftRank(k) * 0.006f;
                        // 끝으로 갈수록 기우는 쪽으로 조금 더 휜다.
                        WriteStrand(strand, basePoint + sideways * offset, strandDir * strandLength, lean * (0.15f * strandLength), side, halfWidth, axis, SpikeMaxHeight);
                    }
                    if (surface != null) surface.Place(-1, axis, basePoint, positions, normals, (first + slot * spikeStrands) * VertsPerStrand, spikeStrands * VertsPerStrand);
                    slot++;
                }
            }
            spikeSlotsUsed = slot;
            // 쓰지 않는 자리는 공 한가운데 한 점으로 접어 보이지 않게 한다.
            for (int v = (first + slot * spikeStrands) * VertsPerStrand; v < positions.Length; v++)
            {
                positions[v] = Vector3.zero;
                normals[v] = Vector3.up;
            }
        }

        // 가닥 하나: 뿌리 root에서 reach로 뻗고, 가운데 마디가 법선 쪽으로 호만큼 들리고, 끝으로 갈수록 bend만큼 (u 제곱으로) 옆으로 휘며, 폭은 뿌리 halfWidth에서 끝 TipWidthRatio배로 준다.
        // 마디마다 표면(단위 구)에서의 높이를 maxHeight 안으로 누른다. 그래서 어느 가닥도 공 윤곽 밖으로 길게 나가지 않는다.
        void WriteStrand(int strand, Vector3 root, Vector3 reach, Vector3 bend, Vector3 side, float halfWidth, Vector3 normal, float maxHeight)
        {
            int v = strand * VertsPerStrand;
            float limit = 1f + rootLift + maxHeight;
            for (int r = 0; r < Rows; r++)
            {
                float u = HairStrandShape.U(r);
                Vector3 p = HairStrandShape.Node(root, reach, bend, normal, u);
                float radius = p.magnitude;
                if (radius > limit) p *= limit / radius;
                Vector3 half = side * (halfWidth * Mathf.Lerp(1f, TipWidthRatio, u));
                positions[v + r * 2] = p - half;
                positions[v + r * 2 + 1] = p + half;
                normals[v + r * 2] = normal;
                normals[v + r * 2 + 1] = normal;
            }
        }

        /// <summary>뿌리 n이 털이 뾰족하게 솟는 지점(지수가 0이 아닌 영점) 둘레 radiusDegrees 안에 있으면 가운데 1, 반경 끝 0인 몫. 아니면 0.
        /// axis는 몫이 가장 큰 그 지점의 바깥쪽 축(단위 벡터), 없으면 n이다.</summary>
        // 꼬리 둘레 반경 안에 든 지점의 몫은 진척만큼 줄인다. 끝난 뒤 꼬리에 모인 지점들이 둘레 털을 제각기 세우지 않는다.
        static float SwirlWeight(Vector3 n, IReadOnlyList<Zero> zeros, float radiusDegrees, Vector3 tail, float tailRadius, float progress, out Vector3 axis)
        {
            axis = n;
            if (zeros == null || radiusDegrees <= 1e-4f) return 0f;
            float best = 0f;
            for (int j = 0; j < zeros.Count; j++)
            {
                if (zeros[j].index == 0) continue;
                float angle = Vector3.Angle(n, zeros[j].position);
                if (angle >= radiusDegrees) continue;
                float weight = 1f - SmoothStep01(angle / radiusDegrees);
                if (progress > 0f && Vector3.Angle(zeros[j].position, tail) < tailRadius) weight *= 1f - progress;
                if (weight <= best) continue;
                best = weight;
                axis = zeros[j].position.sqrMagnitude > 1e-12f ? zeros[j].position.normalized : n;
            }
            return best;
        }

        // Mathf.SmoothStep은 보간 함수라 GLSL smoothstep(0, 1, t)과 다르다. 그래서 따로 둔다.
        static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // 정수 하나에서 0~1 값 하나(PCG 해시). 가닥마다 같은 값이 나와 매 셈마다 털이 떨리지 않는다.
        static float Hash01(int x)
        {
            unchecked
            {
                uint h = (uint)x * 747796405u + 2891336453u;
                h = ((h >> (int)((h >> 28) + 4u)) ^ h) * 277803737u;
                h = (h >> 22) ^ h;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }
    }
}
