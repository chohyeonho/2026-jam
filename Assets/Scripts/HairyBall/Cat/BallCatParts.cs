// 털난 공(Ball)에 귀 둘과 꼬리를 붙여 공 모양 고양이로 만든다. 모양은 BallCatLogic이 세고, 여기서는 공의 자식 'Cat Ears'와 'Cat Tail'에 메시를 얹는다.
// 자식이라 공을 돌리면 같이 돈다. 꼬리는 마디 사슬(TailChainLogic)이라 뿌리는 공에 붙어 돌고 끝은 늦게 따라오며 흔들린다. 귀와 꼬리 몸통의 재질은 몸(Body)의 것을 그대로 쓴다.
// 꼬리 겉에는 털 올(TailFurLogic, 'Cat Tail'의 자식 'Cat Tail Fur')을 공의 털 가닥 재질로 세워, 매끈한 대롱이 아니라 털 꼬리로 보이게 한다. 몸통 대롱은 올 속에 숨게 가늘다. 꼬리는 처음에 없다가 달성도(HairyBallGoal.Achievement)만큼 꼬리 자리에서 밖으로 자라고, 달성도가 줄면 다시 들어간다.
// 씬 파일은 고치지 않는다. BallCatBootstrap이 이름이 'BallCat'으로 시작하는 씬에서 털난 공을 찾아 붙인다.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    public class BallCatParts : MonoBehaviour
    {
        public const string EarsName = "Cat Ears";
        public const string TailName = "Cat Tail";
        /// <summary>꼬리 겉의 털 올 오브젝트 이름. 꼬리('Cat Tail')의 자식이다.</summary>
        public const string TailFurName = "Cat Tail Fur";
        // 털 올을 놓을 때 꼬리 곡선을 읽는 자리 수.
        const int FurFrames = 17;

        /// <summary>생김새 값. 바꾼 뒤 Rebuild()를 부른다.</summary>
        public BallCatLook look = BallCatLook.Default;
        /// <summary>켜면 look.bodyScale을 공(Ball) transform의 크기에 곱한다. 끄면 공 크기는 그대로 둔다.</summary>
        public bool scaleBall = true;

        HairyBallGoal goal;
        int goalLookFrame = -1000;
        GameObject ears;
        GameObject tail;
        Mesh earsMesh;
        Mesh tailMesh;
        bool built;
        bool hasBaseScale;
        Vector3 baseScale = Vector3.one;
        bool tailForced;
        float shown; // 보이는 길이 몫 0~1
        float drawn = -1f; // 메시에 지금 그려진 길이 몫
        Vector3 tailDirection = Vector3.back;
        // 꼬리 사슬: 쉬는 자세의 마디 자리(꼬리 로컬), 마디마다의 쉬는 방향(월드), 조립한 마디 자리(월드), 메시에 쓸 마디 자리(꼬리 로컬), 방향과 각속도 상태.
        Vector3[] restLocal, restDirections, chainWorld, chainLocal;
        TailChainState chainState;
        Vector3[] pullWorld; // 당겨진 꼴의 마디 자리(월드)
        bool chainReady;
        BallCatMeshData tailData;
        // 꼬리 겉의 털 올: 오브젝트, 메시, 잡아 둔 올 수, 꼬리 곡선(가운데, 진행 방향, 둘레 기준 축), 정점과 법선.
        GameObject tailFur;
        MeshRenderer tailFurRenderer;
        Mesh tailFurMesh;
        int furCapacity = -1;
        readonly Vector3[] furCenters = new Vector3[FurFrames], furTangents = new Vector3[FurFrames], furSides = new Vector3[FurFrames];
        Vector3[] furPositions, furNormals;

        /// <summary>귀 오브젝트. 아직 만들지 않았으면 null.</summary>
        public GameObject Ears => ears;
        /// <summary>꼬리 오브젝트. 아직 만들지 않았으면 null.</summary>
        public GameObject Tail => tail;
        /// <summary>꼬리 겉의 털 올 오브젝트. 아직 만들지 않았으면 null.</summary>
        public GameObject TailFur => tailFur;
        /// <summary>꼬리가 조금이라도 나왔는지.</summary>
        public bool IsTailShown => shown > 0f;
        /// <summary>지금 보이는 꼬리 길이 몫. 없으면 0, 다 자랐으면 1.</summary>
        public float TailScale => tail != null ? shown : 0f;
        /// <summary>꼬리 길이에 곱하는 배율. 1이면 제 길이다. 꼬리 당기기(TailPullLayer)가 당긴 만큼 키운다.</summary>
        public float TailStretch { get; set; } = 1f;
        /// <summary>당겨진 꼬리 끝이 갈 자리(공 로컬 좌표). TailPullFollow가 0보다 클 때만 쓴다. 꼬리 당기기(TailPullLayer)가 포인터 자리로 넣는다.</summary>
        public Vector3 TailPullTipLocal { get; set; }
        /// <summary>꼬리가 TailPullTipLocal 쪽으로 따라가는 몫 0~1. 0이면 제 꼴(흔들리는 사슬), 1이면 뿌리에서 그 끝점까지 휘어 이어진 꼴이다.</summary>
        public float TailPullFollow { get; set; }
        /// <summary>꼬리가 붙은 자리의 바깥 방향(월드, 단위 벡터).</summary>
        public Vector3 TailDirectionWorld => transform.TransformDirection(tailDirection).normalized;
        /// <summary>꼬리의 굵기(월드, 지름쯤). 털 꼬리의 가운데 굵기 값을 따른다.</summary>
        public float TailThicknessWorld
        {
            get
            {
                HairyBallSettings settings = goal != null ? goal.Settings : null;
                float mid = settings != null ? settings.tailFurMidWidth : 1.2f;
                return look.tailRadius * Mathf.Max(mid, 0.2f) * 2f * Mathf.Abs(transform.lossyScale.x);
            }
        }

        /// <summary>지금 그려진 꼬리의 뿌리, 가운데 마디, 끝의 월드 자리. 꼬리가 나오지 않았으면 false.</summary>
        public bool TryGetTailLine(out Vector3 root, out Vector3 middle, out Vector3 tip)
        {
            root = middle = tip = transform.position;
            if (tail == null || !chainReady || chainWorld == null || chainWorld.Length < 2 || drawn <= 0f) return false;
            root = chainWorld[0];
            middle = chainWorld[chainWorld.Length / 2];
            tip = chainWorld[chainWorld.Length - 1];
            return true;
        }

        void Start()
        {
            if (!built) Rebuild();
        }

        /// <summary>look대로 귀와 꼬리를 다시 만든다. 꼬리는 지금 보이는 길이 그대로 둔다.</summary>
        public void Rebuild()
        {
            if (look == null) look = BallCatLook.Default;
            FindGoal(true);
            Clear();

            // 몸 크기: 공(Ball)의 처음 크기에 bodyScale을 곱한다. 귀와 꼬리는 공의 자식이라 함께 커진다.
            if (!hasBaseScale)
            {
                baseScale = transform.localScale;
                hasBaseScale = true;
            }
            transform.localScale = scaleBall ? baseScale * Mathf.Max(look.bodyScale, 0.01f) : baseScale;

            Material material = BodyMaterial();
            tailDirection = goal != null ? goal.TailDirection : HairyBallGoal.TailOf(null);

            if (look.ears) // 귀를 끈 본보기(1층 털난 공)는 꼬리만 둔다
            {
                earsMesh = ToMesh(BallCatLogic.EarsMesh(look), "BallCatEars");
                ears = MakePart(EarsName, earsMesh, material);
                // 귀 안쪽의 분홍 세모(값 에셋의 earInner). 귀의 자식이라 귀와 함께 사라진다.
                HairyBallSettings settings = goal != null ? goal.Settings : null;
                if (settings != null && settings.earInner)
                {
                    DropEarInner();
                    earInnerMesh = ToMesh(EarInnerMesh(look), "BallCatEarInner");
                    GameObject inner = MakePart(EarInnerName, earInnerMesh, material);
                    inner.transform.SetParent(ears.transform, false);
                }
            }

            tailMesh = ToMesh(BallCatLogic.TailMesh(look, tailDirection, shown), "BallCatTail");
            tailMesh.MarkDynamic();
            tail = MakePart(TailName, tailMesh, material);
            tail.transform.localPosition = BallCatLogic.TailRoot(tailDirection);
            drawn = -1f;
            chainReady = false;
            DrawTail(shown, 0f);
            built = true;
        }

        /// <summary>확인용: 달성도와 상관없이 꼬리를 끝까지 자라게 한다.</summary>
        public void ShowTailForCheck()
        {
            if (!built) Rebuild();
            tailForced = true;
        }

        void Update()
        {
            if (!built) return;
            if (goal == null) FindGoal(false);
            // 보이는 길이: 목표가 있으면 목표가 달성도를 따라가게 한 값(HairyBallGoal.TailShown)을 그대로 읽고, 확인용으로 켰으면 여기서 1로 따라간다.
            if (tailForced) shown = BallCatLogic.TailFollow(shown, 1f, Time.deltaTime);
            else shown = goal != null ? goal.TailShown : 0f;
        }

        // 공이 이번 프레임에 돈 뒤(다른 스크립트의 Update 뒤)에 꼬리 사슬을 셈해 메시를 다시 놓는다.
        void LateUpdate()
        {
            if (!built || tail == null) return;
            DrawTail(shown, Time.deltaTime);
        }

        // 꼬리를 길이 몫 grow로 그린다. 0이면 그리지 않는다. 마디 사슬(TailChainLogic)을 deltaSeconds만큼 나아가게 하고 그 마디 자리를 따라 대롱의 정점을 다시 놓는다.
        // 사슬은 월드 좌표에서 셈한다: 뿌리와 쉬는 자세는 공과 함께 돌고, 마디는 늦게 따라와 흔들린다. deltaSeconds가 0이면 쉬는 자세 그대로다.
        void DrawTail(float grow, float deltaSeconds)
        {
            if (tail == null || tailMesh == null) return;
            var tailRenderer = tail.GetComponent<MeshRenderer>();
            bool wasVisible = drawn > 0f;
            drawn = grow;
            if (tailRenderer != null) tailRenderer.enabled = grow > 0f;
            if (tailFurRenderer != null && grow <= 0f) tailFurRenderer.enabled = false;
            if (grow <= 0f)
            {
                chainReady = false;
                return;
            }
            if (!wasVisible && tailRenderer != null)
            {
                // 몸 재질이 붙인 뒤에 바뀌었을 수 있으니(HairRenderer가 실행 때 입힌다) 나오는 순간 다시 맞춘다. 색과 픽셀화가 공의 몸과 같다.
                Material material = BodyMaterial();
                if (material != null) tailRenderer.sharedMaterial = material;
            }

            TailChainTuning tuning = TailChainTuning.From(goal != null ? goal.Settings : null);
            int nodes = Mathf.Clamp(tuning.nodes, 2, 16);
            int points = nodes + 1;
            if (restLocal == null || restLocal.Length != points || chainState == null)
            {
                restLocal = new Vector3[points];
                restDirections = new Vector3[nodes];
                chainWorld = new Vector3[points];
                chainLocal = new Vector3[points];
                chainState = new TailChainState(nodes);
                chainReady = false;
            }
            if (tailData.vertices == null || tailData.vertices.Length != BallCatLogic.TailVertexCount)
            {
                tailData.vertices = new Vector3[BallCatLogic.TailVertexCount];
                tailData.normals = new Vector3[BallCatLogic.TailVertexCount];
            }

            Transform root = tail.transform;
            BallCatLogic.TailRestPoints(look, tailDirection, grow, restLocal);
            // 당겨진 만큼 길이를 늘인다(TailStretch). 쉬는 꼴을 뿌리에서 고르게 늘여 꼴은 그대로다.
            float stretch = Mathf.Max(TailStretch, 0.01f);
            if (!Mathf.Approximately(stretch, 1f))
                for (int i = 0; i < points; i++) restLocal[i] *= stretch;
            for (int i = 0; i < points; i++) chainWorld[i] = root.TransformPoint(restLocal[i]);
            TailChainLogic.RestDirections(chainWorld, restDirections);
            Vector3 rootWorld = chainWorld[0];
            float segmentLength = (chainWorld[1] - chainWorld[0]).magnitude;
            // 첫 마디는 꼬리 자리의 바깥 방향(공 겉 법선)에 고정이다. 공은 로컬 반지름 1이다.
            Vector3 normal = transform.TransformDirection(tailDirection).normalized;
            if (!chainReady || deltaSeconds <= 0f)
            {
                // 길이 0에서 자라기 시작할 때(와 다시 만들 때): 방향은 쉬는 꼴, 각속도는 0.
                TailChainLogic.Reset(chainState, normal, restDirections);
                chainReady = true;
            }
            else
            {
                TailChainLogic.Step(chainState, normal, restDirections, rootWorld, segmentLength, transform.position, Mathf.Abs(transform.lossyScale.x), tuning, deltaSeconds);
            }
            TailChainLogic.Assemble(chainState, rootWorld, segmentLength, chainWorld);
            // 당겨지는 동안: 뿌리는 그대로 공에 붙고, 마디들은 뿌리에서 법선 쪽으로 나와 당긴 끝점으로 휘는 곡선(TailPullLogic.Curve) 쪽으로 따라가는 몫만큼 옮긴다.
            float follow = Mathf.Clamp01(TailPullFollow);
            if (follow > 0f)
            {
                if (pullWorld == null || pullWorld.Length != points) pullWorld = new Vector3[points];
                TailPullLogic.Curve(rootWorld, normal, transform.TransformPoint(TailPullTipLocal), pullWorld);
                for (int i = 1; i < points; i++) chainWorld[i] = Vector3.Lerp(chainWorld[i], pullWorld[i], follow);
            }
            for (int i = 0; i < points; i++) chainLocal[i] = root.InverseTransformPoint(chainWorld[i]);

            TailFurTuning fur = TailFurTuning.From(goal != null ? goal.Settings : null);
            BallCatLogic.WriteTailAlong(look, tailDirection, chainLocal, grow, fur, tailData);
            tailMesh.vertices = tailData.vertices;
            tailMesh.normals = tailData.normals;
            tailMesh.RecalculateBounds();
            DrawTailFur(fur, grow, !wasVisible);
        }

        // 꼬리 겉의 털 올을 지금 마디 자리(chainLocal)를 따라 다시 놓는다. 올은 꼬리와 함께 자라고 함께 흔들린다. 셈은 TailFurLogic(순수 함수)이 한다.
        void DrawTailFur(TailFurTuning fur, float grow, bool refreshMaterial)
        {
            int capacity = TailFurLogic.Capacity(fur);
            if (tailFur == null || tailFurMesh == null || furCapacity != capacity) BuildTailFur(capacity);
            if (tailFurRenderer == null) return;
            tailFurRenderer.enabled = capacity > 0;
            if (capacity == 0) return;
            if (refreshMaterial || tailFurRenderer.sharedMaterial == null)
            {
                Material material = FurMaterial();
                if (material != null) tailFurRenderer.sharedMaterial = material;
            }
            float radius = Mathf.Max(look.tailRadius * BallCatLogic.TailThickness(grow), 1e-3f);
            TailFurLogic.Frames(tailDirection, chainLocal, furCenters, furTangents, furSides);
            TailFurLogic.WriteStrands(fur, radius, grow, furCenters, furTangents, furSides, furPositions, furNormals);
            tailFurMesh.vertices = furPositions;
            tailFurMesh.normals = furNormals;
            tailFurMesh.RecalculateBounds();
        }

        // 털 올 메시를 올 capacity개 몫으로 (다시) 만든다. 꼬리의 자식이라 자리가 꼬리 로컬(뿌리가 원점)이다.
        // 재질은 공의 털 가닥 재질(FurStrand)이라 색이 공의 털과 같은 팔레트의 점묘다. 정점 색과 삼각형 번호는 바뀌지 않아 한 번만 넣는다.
        void BuildTailFur(int capacity)
        {
            if (tail == null) return;
            if (tailFur == null)
            {
                tailFur = new GameObject(TailFurName);
                tailFur.transform.SetParent(tail.transform, false);
                tailFur.AddComponent<MeshFilter>();
                tailFurRenderer = tailFur.AddComponent<MeshRenderer>();
                tailFurRenderer.shadowCastingMode = ShadowCastingMode.Off;
                tailFurRenderer.receiveShadows = false;
                tailFurRenderer.sharedMaterial = FurMaterial();
                SetTone(tailFurRenderer, 1f); // 꼬리의 털 올은 두 색 나눔에서 늘 밝은 쪽이다
            }
            Drop(tailFurMesh);
            furCapacity = capacity;
            int vertexCount = capacity * TailFurLogic.VertsPerStrand;
            furPositions = new Vector3[vertexCount];
            furNormals = new Vector3[vertexCount];
            for (int i = 0; i < vertexCount; i++) furNormals[i] = Vector3.up;
            var colors = new Color[vertexCount];
            var indices = new int[capacity * TailFurLogic.IndicesPerStrand];
            TailFurLogic.WriteStatic(capacity, colors, indices);
            tailFurMesh = new Mesh { name = "BallCatTailFur" };
            tailFurMesh.MarkDynamic();
            tailFurMesh.vertices = furPositions;
            tailFurMesh.normals = furNormals;
            tailFurMesh.colors = colors;
            tailFurMesh.uv = new Vector2[vertexCount]; // FurStrand가 읽는 '어둡게 미는 값'. 꼬리 올은 0이다
            tailFurMesh.triangles = indices;
            tailFur.GetComponent<MeshFilter>().sharedMesh = tailFurMesh;
        }

        // 털 올의 재질: 값 에셋의 털 가닥 재질, 없으면 공의 털('Hair')이 쓰는 재질, 그것도 없으면 몸의 재질.
        Material FurMaterial()
        {
            HairyBallSettings settings = goal != null ? goal.Settings : null;
            if (settings != null && settings.furMaterial != null) return settings.furMaterial;
            MeshRenderer[] all = GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].gameObject.name == "Hair" && all[i].sharedMaterial != null) return all[i].sharedMaterial;
            return BodyMaterial();
        }

        // 목표는 공에 붙어 있다. 없으면 씬에서 찾는다. 처음 찾으면 꼬리 방향이 정해졌으니 다시 만든다.
        void FindGoal(bool fromRebuild)
        {
            if (goal != null) return;
            if (!fromRebuild && Time.frameCount - goalLookFrame < 30) return;
            goalLookFrame = Time.frameCount;
            HairyBallGoal found = GetComponent<HairyBallGoal>();
            if (found == null) found = FindFirstObjectByType<HairyBallGoal>();
            if (found == null) return;
            goal = found;
            if (!fromRebuild) Rebuild();
        }

        // 몸(Body)의 재질. 없으면 공 아래 다른 MeshRenderer(귀와 꼬리는 빼고)의 재질을 쓴다.
        Material BodyMaterial()
        {
            Transform body = transform.Find("Body");
            if (body != null)
            {
                var bodyRenderer = body.GetComponent<MeshRenderer>();
                if (bodyRenderer != null && bodyRenderer.sharedMaterial != null) return bodyRenderer.sharedMaterial;
            }
            MeshRenderer[] all = GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || all[i].sharedMaterial == null) continue;
                string partName = all[i].gameObject.name;
                if (partName == EarsName || partName == TailName || partName == TailFurName) continue;
                return all[i].sharedMaterial;
            }
            return null;
        }

        GameObject MakePart(string partName, Mesh mesh, Material material)
        {
            var part = new GameObject(partName);
            part.transform.SetParent(transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var partRenderer = part.AddComponent<MeshRenderer>();
            partRenderer.sharedMaterial = material;
            partRenderer.shadowCastingMode = ShadowCastingMode.Off;
            partRenderer.receiveShadows = false;
            // 두 색 나눔에서 조각이 받는 쪽(셰이더의 _Tone): 귀 겉은 늘 어두운 쪽, 꼬리는 늘 밝은 쪽, 귀 안쪽은 제 색 한 가지.
            SetTone(partRenderer, partName == EarsName ? -1f : partName == TailName ? 1f : partName == EarInnerName ? 2f : 0f);
            return part;
        }

        /// <summary>귀 안쪽 분홍 세모의 오브젝트 이름. 귀('Cat Ears')의 자식이다.</summary>
        public const string EarInnerName = "Cat Ear Inner";
        static readonly int ToneId = Shader.PropertyToID("_Tone");
        Mesh earInnerMesh;

        // 재질은 몸과 같은 것을 쓰고(실행 때 바뀌어도 따라간다) 조각마다의 값만 따로 넣는다.
        static void SetTone(Renderer target, float tone)
        {
            if (target == null || Mathf.Approximately(tone, 0f)) return;
            var block = new MaterialPropertyBlock();
            block.SetFloat(ToneId, tone);
            target.SetPropertyBlock(block);
        }

        // 귀 안쪽의 세모 둘(공 로컬). 귀 원뿔의 얼굴 쪽(-z) 겉면에 살짝 띄워 놓는다. 앞뒤 어느 쪽에서도 보이게 두 면으로 감는다.
        static BallCatMeshData EarInnerMesh(BallCatLook look)
        {
            var data = new BallCatMeshData { vertices = new Vector3[6], normals = new Vector3[6], triangles = new int[12] };
            float height = Mathf.Max(look.earHeight, 1e-3f);
            float radius = Mathf.Max(look.earRadius, 1e-3f);
            const float low = 0.3f, high = 0.8f; // 세모의 아래 변과 꼭짓점의 높이 몫
            float lift = radius * 0.12f;
            for (int e = 0; e < 2; e++)
            {
                Vector3 axis = BallCatLogic.EarDirection(look, e == 0 ? -1 : 1);
                Vector3 front = Vector3.back - axis * Vector3.Dot(Vector3.back, axis);
                front = front.sqrMagnitude > 1e-6f ? front.normalized : Vector3.back;
                Vector3 side = Vector3.Cross(axis, front).normalized;
                Vector3 baseCenter = axis * (1f - BallCatLogic.EarSink);
                Vector3 lowMid = baseCenter + axis * (height * low) + front * (radius * (1f - low) * 0.85f + lift);
                Vector3 top = baseCenter + axis * (height * high) + front * (radius * (1f - high) + lift);
                float half = radius * (1f - low) * 0.55f;
                int v = e * 3, t = e * 6;
                data.vertices[v] = lowMid - side * half;
                data.vertices[v + 1] = top;
                data.vertices[v + 2] = lowMid + side * half;
                data.normals[v] = data.normals[v + 1] = data.normals[v + 2] = front;
                data.triangles[t] = v; data.triangles[t + 1] = v + 1; data.triangles[t + 2] = v + 2;
                data.triangles[t + 3] = v; data.triangles[t + 4] = v + 2; data.triangles[t + 5] = v + 1;
            }
            return data;
        }

        // 귀 안쪽 세모의 앞 메시를 버린다. 귀를 다시 만들 때 부른다.
        void DropEarInner()
        {
            Drop(earInnerMesh);
            earInnerMesh = null;
        }

        static Mesh ToMesh(BallCatMeshData data, string meshName)
        {
            var mesh = new Mesh { name = meshName };
            mesh.vertices = data.vertices;
            mesh.normals = data.normals;
            mesh.triangles = data.triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        void Clear()
        {
            Drop(ears);
            Drop(tail);
            Drop(earsMesh);
            Drop(tailMesh);
            Drop(tailFurMesh); // 올 오브젝트는 꼬리의 자식이라 꼬리와 함께 사라진다
            tailFur = null;
            tailFurRenderer = null;
            tailFurMesh = null;
            furCapacity = -1;
            ears = null;
            tail = null;
            earsMesh = null;
            tailMesh = null;
        }

        static void Drop(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }

        void OnDestroy()
        {
            Drop(earsMesh);
            Drop(tailMesh);
            Drop(tailFurMesh);
        }
    }

    /// <summary>씬이 열릴 때, 털난 공(HairyBallBrush)이 든 씬의 이름이 'BallCat'으로 시작하면 그 공에 BallCatParts를 붙인다. 같은 공에 두 번 붙이지 않는다.</summary>
    public static class BallCatBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        // 고양이용 HairSurface가 씬에 있는지. 형을 직접 쓰지 않고 이름으로 찾는다(BallFaceBootstrap과 같은 방식).
        static bool HasCatSurface()
        {
            MonoBehaviour[] all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].GetType().Name == "HairSurface") return true;
            return false;
        }

        /// <summary>붙였거나 이미 붙어 있으면 그 BallCatParts를, 공이 없거나 씬 이름이 맞지 않으면 null을 돌려준다.
        /// 생김새는 씬 이름으로 고른다: 끝이 'Chubby'면 Chubby, 'Slim'이면 Slim, 그 밖(BallCatSandbox)은 Default.</summary>
        public static BallCatParts Attach()
        {
            HairyBallBrush brush = Object.FindFirstObjectByType<HairyBallBrush>();
            if (brush == null) return null;
            // 공이 든 씬의 이름을 먼저 보고, 맞지 않으면 활성 씬의 이름을 본다.
            BallCatLook look = BallCatLook.ForScene(brush.gameObject.scene.name);
            if (look == null) look = BallCatLook.ForScene(SceneManager.GetActiveScene().name);
            if (look == null)
            {
                // 'BallCat' 씬이 아닌 털난 공(HairyBallSandbox)에는 귀 없이 꼬리만 둔다. 고양이 겉(HairSurface)이 있는 씬에는 붙지 않는다.
                if (HasCatSurface()) return null;
                look = BallCatLook.Ball;
            }
            // 퍼즐로 열렸으면 층 번호로 본보기를 바꾼다(2층은 Slim). 샌드박스로 혼자 열었으면 그대로다.
            look = BallCatLook.ForFloor(look, BeforeJam.Flow.PuzzleFlow.IsRunning ? BeforeJam.Flow.PuzzleFlow.Number : 0);
            BallCatParts parts = brush.GetComponent<BallCatParts>();
            if (parts != null) return parts;
            parts = brush.gameObject.AddComponent<BallCatParts>();
            parts.look = look;
            parts.Rebuild();
            // 꼬리가 붙는 공에는 꼬리 당기기 층도 붙인다(정리가 끝난 뒤 왼쪽 끌기로 꼬리를 뽑는다).
            if (brush.GetComponent<TailPullLayer>() == null) brush.gameObject.AddComponent<TailPullLayer>();
            // 정리 끝부터 꼬리가 뽑힐 때까지의 소리.
            if (brush.GetComponent<TailSounds>() == null) brush.gameObject.AddComponent<TailSounds>();
            // 꼬리가 다 자란 순간의 반짝임과, 잡기 전까지 꼬리 색의 숨쉬기(글자 없이 당길 수 있음을 보인다).
            if (brush.GetComponent<TailGlow>() == null) brush.gameObject.AddComponent<TailGlow>();
            return parts;
        }
    }
}
