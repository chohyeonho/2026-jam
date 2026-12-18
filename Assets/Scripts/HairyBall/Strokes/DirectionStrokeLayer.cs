// 방향 획 겹. 점 결 털(바탕 털과 털결 다발) 위에 띄엄띄엄 굵은 픽셀 획을 얹어, 털 올 하나하나와 털이 어디로 휘었는지를 읽히게 한다. 획의 뿌리는 바탕과 같은 띠이고 끝으로 갈수록 밝다.
// 빗지 않은 자리의 획은 더 짧고 제각각 뻗쳐 윤곽에서 삐죽 나오고, 빗이 지난 자리의 획은 털결(장) 쪽으로 가지런히 눕고 길어진다. 꼴의 셈은 DirectionStrokeLogic이 한다.
// 획은 카메라를 보는 띠 사각형이고 모두 한 메시다. 정점은 장의 로컬 단위 구 좌표라 장의 자식으로 두어, 공을 돌리면 같이 돈다. 깊이 판정은 털과 같아 뒤쪽 면은 공에 가려진다.
// 색은 털 가닥과 같은 FurStrand 셰이더가 고른다(셰이더는 고치지 않았다). 털 재질을 베낀 새 재질에서 띠를 미는 값(_BandShift)을 밝은 쪽으로 조금 옮기고 끝을 밝히는 몫(_TipLight)을 키운다.
// 획의 모든 정점에 뿌리 법선을 넣고, 정점색 r을 마디마다 뿌리 0에서 끝 1로 넣어 셰이더가 뿌리는 바탕 색으로, 끝은 밝게 그린다.
// 씬 파일은 고치지 않는다. DirectionStrokeBootstrap이 씬이 열릴 때 HairyBallBrush가 든 공을 찾아 붙인다. 고양이용 HairSurface가 있는 씬에는 붙지 않는다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(900)] // 빗(Update)과 영점 찾기(LateUpdate)가 장을 고친 뒤에 따라간다
    public class DirectionStrokeLayer : MonoBehaviour
    {
        // 털 재질의 _BandShift에서 빼는 값(빼면 밝아진다). 획의 뿌리(r = 0)의 띠를 정한다. 한 띠가 _BandShift로 0.123쯤이고 털 가닥의 가운데(r = 0.5)는 뿌리보다 반 띠쯤 밝으니,
        // 0.06이면 획의 뿌리가 둘레 털의 가운데와 같은 띠다(획이 바탕보다 어두운 데가 없다).
        // 너무 느슨 -0.057(뿌리가 바탕보다 한 단계 어두워 획이 밝은 점과 어두운 점으로 쪼개져 보인다. 한때 이 값이었다), 너무 빡빡 0.19(획 전체가 한 단계 반 밝아 뿌리와 끝이 안 갈린다), 중간 0.06.
        public const float RootBandShiftBrighter = 0.06f;
        // 획 재질의 _TipLight(정점색 r에 곱해 띠를 밝히는 몫, 한 띠가 0.167). 0.3이면 끝(r = 1)이 뿌리보다 두 단계 가까이 밝고, 획의 가운데는 둘레 털보다 한 단계쯤 밝다.
        // 그래서 획 하나가 바탕에서 떠서 읽히고, 어두운 쪽이 뿌리, 밝은 쪽이 끝이라 누운 방향도 읽힌다. 너무 느슨 0.17(끝이 바탕에 묻힌다), 너무 빡빡 0.5(끝마다 노란 점), 중간 0.3.
        public const float StrokeTipLight = 0.3f;
        // 빗 반경(HairyBallSettings.brushRadius)에 곱해 획을 빗는 반경으로 쓴다.
        public const float CombRadiusScale = 1f;
        const int VertsPerStroke = DirectionStrokeLogic.NodesPerStroke * 2;
        const int QuadsPerStroke = DirectionStrokeLogic.TrunkNodes - 1 + DirectionStrokeLogic.BranchNodes - 1;
        const string FurStrandShader = "BeforeJam/HairyBall/FurStrand";

        SphereField field;
        HairyBallBrush brush;
        ZeroFinder finder;
        HairyBallGoal goal;
        int goalLookFrame = -1000;
        Mesh mesh;
        Material material;
        MeshRenderer meshRenderer;
        Camera viewCamera;
        int cameraLookFrame = -1000;
        System.Func<Vector3, Vector3> readField;
        Vector3[] roots;
        float[] mess;
        bool[] combed;
        Vector3[] nodes;
        Vector3[] positions;
        bool nodesDirty = true;
        bool hasCameraLocal;
        Vector3 lastCameraLocal;
        bool hasLastComb;
        Vector3 lastCombPoint;

        public SphereField Field => field;
        /// <summary>획의 수.</summary>
        public int Count => roots != null ? roots.Length : 0;
        /// <summary>재질이 쓰는 셰이더 이름. 확인용이다.</summary>
        public string ShaderName => material != null && material.shader != null ? material.shader.name : string.Empty;

        /// <summary>획들의 헝클어짐 평균. 1이면 모두 빗지 않았고 0이면 모두 가지런하다.</summary>
        public float AverageMess
        {
            get
            {
                if (mess == null || mess.Length == 0) return 0f;
                float sum = 0f;
                for (int i = 0; i < mess.Length; i++) sum += mess[i];
                return sum / mess.Length;
            }
        }

        /// <summary>확인용: 모든 획을 가지런하게(m = 0) 한다.</summary>
        public void CombAllForCheck() => SetAll(0f, true);

        /// <summary>확인용: 모든 획을 뒤섞는다(m = 1).</summary>
        public void MessAllForCheck() => SetAll(1f, false);

        void SetAll(float value, bool isCombed)
        {
            if (mess == null) return;
            for (int i = 0; i < mess.Length; i++)
            {
                mess[i] = value;
                combed[i] = isCombed;
            }
            nodesDirty = true;
            Refresh();
        }

        public void Init(SphereField field, HairyBallBrush brush)
        {
            Unhook();
            this.field = field;
            this.brush = brush;
            finder = field != null ? field.GetComponent<ZeroFinder>() : null;
            if (finder == null && brush != null) finder = brush.GetComponent<ZeroFinder>();
            readField = ReadField;
            if (field != null) field.Changed += OnChanged;
            if (finder != null) finder.Found += OnChanged;
            goal = null;
            goalLookFrame = -1000;
            Build();
        }

        // 장이 아직 준비되지 않았으면 털결이 없는 것으로 읽는다.
        Vector3 ReadField(Vector3 dirOnSphere)
        {
            return field != null && field.IsReady ? field.Evaluate(dirOnSphere) : Vector3.zero;
        }

        void OnChanged() => nodesDirty = true;

        void Unhook()
        {
            if (field != null) field.Changed -= OnChanged;
            if (finder != null) finder.Found -= OnChanged;
        }

        void OnDestroy()
        {
            Unhook();
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }

        void Build()
        {
            roots = DirectionStrokeLogic.FibonacciPoints(DirectionStrokeLogic.DefaultCount);
            int count = roots.Length;
            mess = new float[count];
            combed = new bool[count];
            for (int i = 0; i < count; i++) mess[i] = 1f;
            nodes = new Vector3[count * DirectionStrokeLogic.NodesPerStroke];
            positions = new Vector3[count * VertsPerStroke];
            var normals = new Vector3[positions.Length];
            var colors = new Color[positions.Length];
            var indices = new int[count * QuadsPerStroke * 6];
            int trunkQuads = DirectionStrokeLogic.TrunkNodes - 1;
            for (int s = 0; s < count; s++)
            {
                int v = s * VertsPerStroke;
                // FurStrand가 읽는 값: 법선 = 뿌리의 구 법선(획 하나가 같은 빛 띠를 받는다), 색 r = 마디가 뿌리 0에서 끝 1 사이 어디인지(뿌리는 어둡고 끝은 밝다), g = 획마다 고정된 값, b = 0.
                float g = DirectionStrokeLogic.Hash01(s, 7);
                for (int k = 0; k < VertsPerStroke; k++)
                {
                    int node = k / 2;
                    // 줄기 마디는 제 자리의 값, 가지의 두 마디는 갈라지는 자리와 끝의 값이다.
                    float r = node < DirectionStrokeLogic.TrunkNodes ? DirectionStrokeLogic.Along(node)
                        : node == DirectionStrokeLogic.TrunkNodes ? DirectionStrokeLogic.Along(DirectionStrokeLogic.BranchNode) : 1f;
                    normals[v + k] = roots[s];
                    colors[v + k] = new Color(r, g, 0f, 1f);
                }
                int t = s * QuadsPerStroke * 6;
                for (int q = 0; q < QuadsPerStroke; q++)
                {
                    // 줄기 사각형 q는 마디 q와 q + 1을, 가지 사각형은 가지의 두 마디를 잇는다.
                    int a = q < trunkQuads ? v + q * 2 : v + DirectionStrokeLogic.TrunkNodes * 2 + (q - trunkQuads) * 2;
                    indices[t++] = a; indices[t++] = a + 3; indices[t++] = a + 1;
                    indices[t++] = a; indices[t++] = a + 2; indices[t++] = a + 3;
                }
            }

            if (mesh != null) Destroy(mesh);
            mesh = new Mesh { name = "DirectionStrokes" };
            mesh.MarkDynamic();
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, false);
            float reach = 1f + DirectionStrokeLogic.SurfaceLift + DirectionStrokeLogic.MessyTipRise + DirectionStrokeLogic.Width;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * reach));

            var filter = GetComponent<MeshFilter>();
            if (filter == null) filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null) meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            meshRenderer.enabled = false; // 재질을 얻은 뒤에 켠다
            nodesDirty = true;
            hasCameraLocal = false;
            hasLastComb = false;
        }

        // 털 재질(HairyBallSettings.furMaterial)을 베껴 뿌리의 띠를 밝은 쪽으로 조금 밀고 끝을 밝히는 몫을 키운다. 털 재질이 없으면 셰이더를 이름으로 찾는다.
        void BuildMaterial()
        {
            Material source = field != null && field.Settings != null ? field.Settings.furMaterial : null;
            if (source != null) material = new Material(source);
            else
            {
                Shader shader = Shader.Find(FurStrandShader);
                if (shader == null) return;
                material = new Material(shader);
            }
            material.name = "DirectionStroke";
            if (material.HasProperty("_BandShift"))
                material.SetFloat("_BandShift", material.GetFloat("_BandShift") - RootBandShiftBrighter);
            if (material.HasProperty("_TipLight"))
                material.SetFloat("_TipLight", StrokeTipLight);
            meshRenderer.sharedMaterial = material;
            meshRenderer.enabled = true;
        }

        void LateUpdate()
        {
            if (mesh == null) return;
            if (field == null)
            {
                Destroy(gameObject); // 공이 사라졌다
                return;
            }
            if (!field.IsReady) return;
            if (material == null) BuildMaterial();
            if (goal == null && Time.frameCount - goalLookFrame >= 30)
            {
                goalLookFrame = Time.frameCount;
                goal = field.GetComponentInParent<HairyBallGoal>();
                if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();
            }
            bool cleared = goal != null && goal.IsCleared;
            if (brush != null && brush.IsCombing)
            {
                float radius = (field.Settings != null ? field.Settings.brushRadius : 0.3f) * CombRadiusScale;
                // 앞 프레임의 빗 자리에서 이번 자리까지의 호를 모두 칠해, 빠르게 끌어도 사이 획을 건너뛰지 않는다.
                Vector3 point = brush.CombPoint;
                if (hasLastComb) DirectionStrokeLogic.TouchArc(roots, combed, lastCombPoint, point, radius);
                else DirectionStrokeLogic.Touch(roots, combed, point, radius);
                lastCombPoint = point;
                hasLastComb = true;
            }
            else hasLastComb = false;
            if (DirectionStrokeLogic.Step(mess, combed, cleared, Time.deltaTime)) nodesDirty = true;
            Refresh();
        }

        /// <summary>획의 마디(장이나 헝클어짐이 바뀐 때)와 띠 정점(그때와 카메라가 공에 대해 움직인 때)을 다시 놓는다. LateUpdate가 매 프레임 부른다.</summary>
        public void Refresh()
        {
            if (mesh == null || field == null || !field.IsReady) return;
            Camera cam = ViewCamera();
            bool hasCamera = cam != null;
            Vector3 cameraLocal = hasCamera ? transform.InverseTransformPoint(cam.transform.position) : Vector3.zero;
            bool cameraMoved = !hasCameraLocal || (cameraLocal - lastCameraLocal).sqrMagnitude > 1e-6f;
            if (!nodesDirty && !cameraMoved) return;
            if (nodesDirty)
            {
                IReadOnlyList<Zero> zeros = finder != null ? finder.Zeros : null;
                for (int i = 0; i < roots.Length; i++)
                    DirectionStrokeLogic.Build(i, roots[i], mess[i], readField, zeros, nodes, i * DirectionStrokeLogic.NodesPerStroke);
                nodesDirty = false;
            }
            hasCameraLocal = true;
            lastCameraLocal = cameraLocal;
            WriteRibbons(cameraLocal, hasCamera);
            mesh.SetVertices(positions);
        }

        // 마디를 카메라를 보는 띠로 편다. 띠의 옆 방향은 획이 나아가는 쪽과 카메라 쪽에 모두 수직이라, 윤곽에서 삐죽 나온 획도 굵기가 그대로 보인다.
        void WriteRibbons(Vector3 cameraLocal, bool hasCamera)
        {
            int trunk = DirectionStrokeLogic.TrunkNodes;
            for (int s = 0; s < roots.Length; s++)
            {
                int n0 = s * DirectionStrokeLogic.NodesPerStroke;
                int v = s * VertsPerStroke;
                Vector3 side = Vector3.zero;
                for (int k = 0; k < trunk; k++)
                {
                    Vector3 p = nodes[n0 + k];
                    Vector3 d = k < trunk - 1 ? nodes[n0 + k + 1] - p : p - nodes[n0 + k - 1];
                    if (d.sqrMagnitude > 1e-10f) side = SideOf(d, p, cameraLocal, hasCamera);
                    Vector3 half = side * DirectionStrokeLogic.HalfWidth(k / (float)(trunk - 1));
                    positions[v + k * 2] = p - half;
                    positions[v + k * 2 + 1] = p + half;
                }
                Vector3 a = nodes[n0 + trunk];
                Vector3 b = nodes[n0 + trunk + 1];
                Vector3 bd = b - a;
                int bv = v + trunk * 2;
                if (bd.sqrMagnitude > 1e-10f)
                {
                    Vector3 branchSide = SideOf(bd, a, cameraLocal, hasCamera);
                    Vector3 h0 = branchSide * DirectionStrokeLogic.HalfWidth(0.5f);
                    Vector3 h1 = branchSide * DirectionStrokeLogic.HalfWidth(1f);
                    positions[bv] = a - h0;
                    positions[bv + 1] = a + h0;
                    positions[bv + 2] = b - h1;
                    positions[bv + 3] = b + h1;
                }
                else
                {
                    positions[bv] = positions[bv + 1] = positions[bv + 2] = positions[bv + 3] = a;
                }
            }
        }

        static Vector3 SideOf(Vector3 along, Vector3 at, Vector3 cameraLocal, bool hasCamera)
        {
            Vector3 toward = hasCamera ? cameraLocal - at : at;
            Vector3 side = Vector3.Cross(along, toward);
            if (side.sqrMagnitude < 1e-12f) side = Vector3.Cross(along, at);
            if (side.sqrMagnitude < 1e-12f) return Vector3.zero;
            return side.normalized;
        }

        // 공과 같은 씬의 켜진 카메라를 먼저 쓴다(VN 위에 더해 열릴 때 VN 카메라를 잡지 않게). 없으면 Camera.main. 한 번 찾으면 쥐고 있는다.
        Camera ViewCamera()
        {
            if (viewCamera != null && viewCamera.isActiveAndEnabled) return viewCamera;
            if (Time.frameCount - cameraLookFrame < 30 && cameraLookFrame >= 0) return null;
            cameraLookFrame = Time.frameCount;
            viewCamera = null;
            Scene scene = gameObject.scene;
            Camera[] all = Camera.allCameras;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.scene == scene)
                {
                    viewCamera = all[i];
                    break;
                }
            }
            if (viewCamera == null) viewCamera = Camera.main;
            return viewCamera;
        }
    }

    /// <summary>씬이 열릴 때 HairyBallBrush가 든 공마다 방향 획 겹을 한 번만 붙인다. 고양이용 HairSurface가 있는 씬에는 붙이지 않는다.</summary>
    public static class DirectionStrokeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        public static void Attach()
        {
            if (Object.FindFirstObjectByType<BeforeJam.HairyCat.HairSurface>() != null) return;
            HairyBallBrush[] brushes = Object.FindObjectsByType<HairyBallBrush>(FindObjectsSortMode.None);
            for (int i = 0; i < brushes.Length; i++)
            {
                HairyBallBrush brush = brushes[i];
                SphereField field = brush.GetComponent<SphereField>();
                if (field == null) field = brush.GetComponentInParent<SphereField>();
                if (field == null) field = brush.GetComponentInChildren<SphereField>();
                if (field == null) continue;
                if (field.GetComponentInChildren<DirectionStrokeLayer>(true) != null) continue;
                // 획 정점은 장의 로컬 단위 구 좌표라 장의 transform 아래에 둔다.
                var go = new GameObject("DirectionStrokes");
                go.transform.SetParent(field.transform, false);
                go.AddComponent<DirectionStrokeLayer>().Init(field, brush);
            }
        }
    }
}
