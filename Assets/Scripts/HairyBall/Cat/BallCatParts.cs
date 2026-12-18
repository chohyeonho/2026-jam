// 털난 공(Ball)에 귀 둘과 꼬리를 붙여 공 모양 고양이로 만든다. 모양은 BallCatLogic이 세고, 여기서는 공의 자식 'Cat Ears'와 'Cat Tail'에 메시를 얹는다.
// 자식이라 공을 돌리면 같이 돈다. 재질은 몸(Body)의 것을 그대로 쓴다. 꼬리는 처음에 배율 0으로 숨어 있다가 정리가 끝나면(HairyBallGoal.Cleared) 꼬리 방향에서 뿅 하고 나온다.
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
        bool tailShown;
        bool tailForced;
        float popStart;

        /// <summary>귀 오브젝트. 아직 만들지 않았으면 null.</summary>
        public GameObject Ears => ears;
        /// <summary>꼬리 오브젝트. 아직 만들지 않았으면 null.</summary>
        public GameObject Tail => tail;
        /// <summary>꼬리가 나왔는지(나오는 중도 포함).</summary>
        public bool IsTailShown => tailShown;
        /// <summary>지금 꼬리의 배율. 숨었으면 0, 다 나왔으면 1.</summary>
        public float TailScale => tail != null ? tail.transform.localScale.x : 0f;

        void Start()
        {
            if (!built) Rebuild();
        }

        /// <summary>look대로 귀와 꼬리를 다시 만든다. 꼬리가 이미 나와 있었으면 나온 채로 둔다.</summary>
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
            Vector3 tailDirection = goal != null ? goal.TailDirection : HairyBallGoal.TailOf(null);

            if (look.ears) // 귀를 끈 본보기(1층 털난 공)는 꼬리만 둔다
            {
                earsMesh = ToMesh(BallCatLogic.EarsMesh(look), "BallCatEars");
                ears = MakePart(EarsName, earsMesh, material);
            }

            tailMesh = ToMesh(BallCatLogic.TailMesh(look, tailDirection), "BallCatTail");
            tail = MakePart(TailName, tailMesh, material);
            tail.transform.localPosition = BallCatLogic.TailRoot(tailDirection);
            SetTailScale(tailShown ? 1f : 0f);
            if (tailShown) popStart = Time.time - BallCatLogic.TailPopSeconds;
            built = true;
        }

        /// <summary>확인용: 정리가 끝나지 않아도 꼬리를 지금 뿅 하고 내보낸다.</summary>
        public void ShowTailForCheck()
        {
            if (!built) Rebuild();
            tailForced = true;
            StartPop();
        }

        void Update()
        {
            if (!built) return;
            if (goal == null) FindGoal(false);
            if (goal != null)
            {
                if (goal.IsCleared && !tailShown) StartPop(); // Cleared를 놓쳤어도(늦게 붙었어도) 나온다
                else if (!goal.IsCleared && tailShown && !tailForced) HideTail(); // 목표가 다시 시작됐다
            }
            if (tailShown && tail != null) SetTailScale(BallCatLogic.TailPop(Time.time - popStart));
        }

        void OnCleared() => StartPop();

        void StartPop()
        {
            if (tailShown) return;
            tailShown = true;
            popStart = Time.time;
            // 몸 재질이 붙인 뒤에 바뀌었을 수 있으니(HairRenderer가 실행 때 입힌다) 나오는 순간 다시 맞춘다.
            var tailRenderer = tail != null ? tail.GetComponent<MeshRenderer>() : null;
            Material material = BodyMaterial();
            if (tailRenderer != null && material != null) tailRenderer.sharedMaterial = material;
        }

        void HideTail()
        {
            tailShown = false;
            SetTailScale(0f);
        }

        void SetTailScale(float scale)
        {
            if (tail == null) return;
            tail.transform.localScale = Vector3.one * scale;
            var tailRenderer = tail.GetComponent<MeshRenderer>();
            if (tailRenderer != null) tailRenderer.enabled = scale > 0f;
        }

        // 목표는 공에 붙어 있다. 없으면 씬에서 찾는다. 처음 찾으면 Cleared를 듣고, 꼬리 방향이 정해졌으니 다시 만든다.
        void FindGoal(bool fromRebuild)
        {
            if (goal != null) return;
            if (!fromRebuild && Time.frameCount - goalLookFrame < 30) return;
            goalLookFrame = Time.frameCount;
            HairyBallGoal found = GetComponent<HairyBallGoal>();
            if (found == null) found = FindFirstObjectByType<HairyBallGoal>();
            if (found == null) return;
            goal = found;
            goal.Cleared -= OnCleared;
            goal.Cleared += OnCleared;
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
                if (partName == EarsName || partName == TailName) continue;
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
            return part;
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
            if (goal != null) goal.Cleared -= OnCleared;
            Drop(earsMesh);
            Drop(tailMesh);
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
            BallCatParts parts = brush.GetComponent<BallCatParts>();
            if (parts != null) return parts;
            parts = brush.gameObject.AddComponent<BallCatParts>();
            parts.look = look;
            parts.Rebuild();
            return parts;
        }
    }
}
