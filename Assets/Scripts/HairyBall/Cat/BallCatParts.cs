// 털난 공(Ball)에 귀 둘과 꼬리를 붙여 공 모양 고양이로 만든다. 모양은 BallCatLogic이 세고, 여기서는 공의 자식 'Cat Ears'와 'Cat Tail'에 메시를 얹는다.
// 자식이라 공을 돌리면 같이 돈다. 재질은 몸(Body)의 것을 그대로 쓴다. 꼬리는 처음에 없다가 달성도(HairyBallGoal.Achievement)만큼 꼬리 자리에서 밖으로 자라고, 달성도가 줄면 다시 들어간다.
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
        bool tailForced;
        float shown; // 보이는 길이 몫 0~1
        float drawn = -1f; // 메시에 지금 그려진 길이 몫
        Vector3 tailDirection = Vector3.back;

        /// <summary>귀 오브젝트. 아직 만들지 않았으면 null.</summary>
        public GameObject Ears => ears;
        /// <summary>꼬리 오브젝트. 아직 만들지 않았으면 null.</summary>
        public GameObject Tail => tail;
        /// <summary>꼬리가 조금이라도 나왔는지.</summary>
        public bool IsTailShown => shown > 0f;
        /// <summary>지금 보이는 꼬리 길이 몫. 없으면 0, 다 자랐으면 1.</summary>
        public float TailScale => tail != null ? shown : 0f;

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
            }

            tailMesh = ToMesh(BallCatLogic.TailMesh(look, tailDirection, shown), "BallCatTail");
            tailMesh.MarkDynamic();
            tail = MakePart(TailName, tailMesh, material);
            tail.transform.localPosition = BallCatLogic.TailRoot(tailDirection);
            drawn = -1f;
            DrawTail(shown);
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
            if (tail != null && !Mathf.Approximately(shown, drawn)) DrawTail(shown);
        }

        // 꼬리 메시를 길이 몫 grow로 다시 그린다. 0이면 그리지 않는다.
        void DrawTail(float grow)
        {
            if (tail == null || tailMesh == null) return;
            var tailRenderer = tail.GetComponent<MeshRenderer>();
            bool wasVisible = drawn > 0f;
            drawn = grow;
            if (tailRenderer != null) tailRenderer.enabled = grow > 0f;
            if (grow <= 0f) return;
            if (!wasVisible && tailRenderer != null)
            {
                // 몸 재질이 붙인 뒤에 바뀌었을 수 있으니(HairRenderer가 실행 때 입힌다) 나오는 순간 다시 맞춘다.
                Material material = BodyMaterial();
                if (material != null) tailRenderer.sharedMaterial = material;
            }
            BallCatMeshData data = BallCatLogic.TailMesh(look, tailDirection, grow);
            tailMesh.vertices = data.vertices;
            tailMesh.normals = data.normals;
            tailMesh.RecalculateBounds();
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
            // 퍼즐로 열렸으면 층 번호로 본보기를 바꾼다(2층은 Slim). 샌드박스로 혼자 열었으면 그대로다.
            look = BallCatLook.ForFloor(look, BeforeJam.Flow.PuzzleFlow.IsRunning ? BeforeJam.Flow.PuzzleFlow.Number : 0);
            BallCatParts parts = brush.GetComponent<BallCatParts>();
            if (parts != null) return parts;
            parts = brush.gameObject.AddComponent<BallCatParts>();
            parts.look = look;
            parts.Rebuild();
            return parts;
        }
    }
}
