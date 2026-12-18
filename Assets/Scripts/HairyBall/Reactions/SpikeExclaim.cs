// 털이 뾰족하게 솟는 지점이 앞에서 새로 보이게 된 순간(전에는 없었거나 공 뒤쪽이었다가 앞쪽에 나타난 순간), 그 지점 바로 곁 공 밖 쪽 화면 자리에 작은 픽셀 느낌표(가는 막대와 점)를 0.8초 띄운다. 살짝 튀어 오르며 나타난다.
// 씬이 열릴 때 이미 보이는 지점에는 띄우지 않는다(시작 0.5초 뒤부터). 한 번에 하나만 띄운다. 정리가 끝난 뒤에는 띄우지 않는다.
// 새로 보였는지는 SpikeExclaimLogic이 가린다. 씬 파일은 고치지 않는다: SpikeExclaimBootstrap이 씬이 열릴 때 HairyBallBrush가 든 공에 붙인다(고양이용 HairSurface가 있는 씬은 뺀다).
using System.Collections.Generic;
using BeforeJam.HairyBall.Comb;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // ZeroFinder가 LateUpdate에서 영점을 다시 센 뒤에 따라간다
    public class SpikeExclaim : MonoBehaviour
    {
        public const float ShowSeconds = 0.8f;
        /// <summary>씬이 열린 뒤 이만큼은 보이는 지점을 기억만 하고 띄우지 않는다.</summary>
        public const float StartDelaySeconds = 0.5f;
        /// <summary>지점이 이만큼 안 보였다가 다시 보이면 새로 보인 것으로 센다. 영점 찾기가 한두 프레임 지점을 놓쳐도 다시 띄우지 않게 한다.</summary>
        const float ForgetSeconds = 0.3f;
        /// <summary>같은 지점에 다시 띄우기까지 두는 틈. 공 가장자리에서 보였다 안 보였다 하는 지점에 연달아 뜨지 않게 한다.</summary>
        const float RepeatSeconds = 3f;
        const float HopSeconds = 0.25f;
        const int HopPixels = 3;
        public const int ArtWidth = 3;
        public const int ArtHeight = 8;

        // 위 줄부터 적는다. W 흰 몸(폭 1칸: 높이 4칸 막대, 1칸 띄고, 1칸 점), D 어두운 테두리.
        static readonly string[] Rows =
        {
            "DDD",
            "DWD",
            "DWD",
            "DWD",
            "DWD",
            "DDD",
            "DWD",
            "DDD",
        };
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Outline = new Color32(0x30, 0x1F, 0x32, 255);
        static readonly int GridWidthId = Shader.PropertyToID("_GridWidth");
        static Sprite art;

        HairyBallBrush brush;
        ZeroFinder finder;
        HairyBallGoal goal;
        CombReactions combReactions;
        int lookFrame = -1000;
        RectTransform markRect;
        Image markImage;
        float startedAt;
        bool showing;
        Vector3 shownLocal;
        float shownAt = -1000f;
        readonly List<Vector3> seen = new List<Vector3>();
        readonly List<Vector3> fresh = new List<Vector3>();
        // 요즘(ForgetSeconds 안) 앞에서 보인 지점과 마지막으로 보인 때.
        readonly List<Vector3> known = new List<Vector3>();
        readonly List<float> knownAt = new List<float>();

        public HairyBallBrush Brush => brush;
        /// <summary>지금까지 띄운 횟수. 확인용이다.</summary>
        public int Shown { get; private set; }
        public bool Showing => showing;

        /// <summary>흰 몸(가는 세로 막대와 그 아래 점)에 어두운(#301F32) 테두리의 3x8 픽셀 느낌표. 필터는 Point다.</summary>
        public static Sprite Art
        {
            get
            {
                if (art != null) return art;
                var pixels = new Color32[ArtWidth * ArtHeight];
                for (int y = 0; y < ArtHeight; y++)
                    for (int x = 0; x < ArtWidth; x++)
                    {
                        char ch = Rows[y][x];
                        if (ch == '.') continue;
                        pixels[(ArtHeight - 1 - y) * ArtWidth + x] = ch == 'W' ? White : Outline;
                    }
                var tex = new Texture2D(ArtWidth, ArtHeight, TextureFormat.RGBA32, false);
                tex.name = "SpikeExclaim";
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.hideFlags = HideFlags.DontSave;
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                art = Sprite.Create(tex, new Rect(0, 0, ArtWidth, ArtHeight), Vector2.zero, 1f, 0, SpriteMeshType.FullRect);
                art.name = "SpikeExclaim";
                art.hideFlags = HideFlags.DontSave;
                return art;
            }
        }

        public void Init(HairyBallBrush brush)
        {
            this.brush = brush;
            finder = brush.GetComponent<ZeroFinder>();
            if (finder == null) finder = FindFirstObjectByType<ZeroFinder>();
            startedAt = Time.unscaledTime;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var go = new GameObject("Exclaim", typeof(RectTransform), typeof(Image));
            markRect = (RectTransform)go.transform;
            markRect.SetParent(transform, false);
            markRect.anchorMin = Vector2.zero;
            markRect.anchorMax = Vector2.zero;
            markRect.pivot = Vector2.zero;
            markImage = go.GetComponent<Image>();
            markImage.sprite = Art;
            markImage.raycastTarget = false;
            markImage.enabled = false;
        }

        void LateUpdate()
        {
            if (markRect == null) return;
            if (brush == null)
            {
                Destroy(gameObject); // 공이 사라졌다
                return;
            }
            if (Time.frameCount - lookFrame >= 30)
            {
                lookFrame = Time.frameCount;
                if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();
                if (combReactions == null) combReactions = FindFirstObjectByType<CombReactions>();
            }
            Camera cam = CombCursor.ViewCamera(brush);
            float now = Time.unscaledTime;
            if (cam != null && finder != null) Watch(cam, now);
            Place(cam, now);
        }

        void Watch(Camera cam, float now)
        {
            Transform ball = finder.transform;
            float radius = ball.lossyScale.x;
            Transform view = cam.transform;
            seen.Clear();
            IReadOnlyList<Zero> zeros = finder.Zeros;
            for (int i = 0; i < zeros.Count; i++)
            {
                if (zeros[i].index == 0 || zeros[i].position.sqrMagnitude < 1e-12f) continue;
                Vector3 local = zeros[i].position.normalized;
                Vector3 normal = ball.rotation * local;
                if (SpikeRingLogic.Faces(normal, ball.position + normal * radius, view.position, view.forward, cam.orthographic))
                    seen.Add(local);
            }

            // 오래 안 보인 지점은 잊는다.
            for (int i = known.Count - 1; i >= 0; i--)
            {
                if (now - knownAt[i] <= ForgetSeconds) continue;
                known.RemoveAt(i);
                knownAt.RemoveAt(i);
            }
            SpikeExclaimLogic.NewlySeen(known, seen, fresh);
            for (int i = 0; i < seen.Count; i++)
            {
                int at = SpikeExclaimLogic.IndexNear(known, seen[i]);
                if (at >= 0)
                {
                    known[at] = seen[i];
                    knownAt[at] = now;
                }
                else
                {
                    known.Add(seen[i]);
                    knownAt.Add(now);
                }
            }

            if (fresh.Count == 0 || showing || now - startedAt < StartDelaySeconds) return;
            if (goal != null && goal.IsCleared) return;
            // 빗의 반응 그림(느낌표, 반짝이)이 떠 있는 동안에는 겹쳐 띄우지 않는다.
            if (combReactions != null && combReactions.ActiveMarks > 0) return;
            Vector3 spot = fresh[0];
            if (now - shownAt < RepeatSeconds && Vector3.Angle(shownLocal, spot) <= SpikeExclaimLogic.SameDegrees) return;
            showing = true;
            shownLocal = spot;
            shownAt = now;
            Shown++;
        }

        void Place(Camera cam, float now)
        {
            if (showing && (now - shownAt >= ShowSeconds || cam == null || finder == null)) showing = false;
            if (!showing)
            {
                markImage.enabled = false;
                return;
            }
            Transform ball = finder.transform;
            float radius = ball.lossyScale.x;
            Vector3 world = ball.position + (ball.rotation * shownLocal) * (radius * (1f + SpikeRingLogic.Lift));
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0f)
            {
                markImage.enabled = false;
                return;
            }
            // 한 칸을 화면의 픽셀 격자 한 칸에 맞춘다(격자를 모르면 빗 배율의 절반). 솟는 지점 바로 곁, 공 밖 쪽에 놓는다.
            int scale = SpikeExclaimLogic.MarkScale(CombCursor.ScaleFor(brush), Screen.width, GridWidth(cam));
            Vector2 size = new Vector2(ArtWidth, ArtHeight) * scale;
            float ballPixels = Mathf.Max(0f, CombCursor.BallScreenDiameter(brush));
            Vector2 center = SpikeExclaimLogic.MarkCenter(screen, cam.WorldToScreenPoint(ball.position), ballPixels, size.y);
            // 나타날 때 한 번 살짝 튀어 오른다(픽셀 칸 단위).
            float t = Mathf.Clamp01((now - shownAt) / HopSeconds);
            float hop = Mathf.Round(Mathf.Sin(t * Mathf.PI) * HopPixels) * scale;
            // 왼쪽 아래 모서리를 칸의 배수 자리에 두어 화면의 픽셀 격자와 줄이 맞게 한다.
            Vector2 corner = center - size * 0.5f;
            markRect.sizeDelta = size;
            markRect.anchoredPosition = new Vector2(Mathf.Round(corner.x / scale) * scale, Mathf.Round(corner.y / scale) * scale + hop);
            markImage.enabled = true;
        }

        /// <summary>이 카메라에 걸린 픽셀화 격자의 가로 칸 수. 픽셀화가 꺼져 있거나 카메라만의 재질이 없어 알 수 없으면 0.</summary>
        static float GridWidth(Camera cam)
        {
            var raster = cam.GetComponent<global::Core.RasterRendererSwitch>();
            if (raster == null || !raster.isActiveAndEnabled || raster.Current != global::Core.RasterMode.Pixel) return 0f;
            Material material = raster.PixelOverride;
            return material != null && material.HasProperty(GridWidthId) ? material.GetFloat(GridWidthId) : 0f;
        }
    }

    /// <summary>씬이 열릴 때 HairyBallBrush가 든 공이 있으면 느낌표 반응을 붙인다. 고양이용 HairSurface가 있는 씬에는 붙이지 않고, 같은 공에 두 번 붙이지 않는다.</summary>
    public static class SpikeExclaimBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        /// <summary>붙였거나 이미 붙어 있으면 그 반응을, 붙일 공이 없으면 null을 돌려준다.</summary>
        public static SpikeExclaim Attach()
        {
            HairyBallBrush brush = Object.FindFirstObjectByType<HairyBallBrush>();
            if (brush == null) return null;
            if (brush.GetComponentInParent<BeforeJam.HairyCat.HairSurface>() != null) return null;
            BeforeJam.HairyCat.HairSurface surface = Object.FindFirstObjectByType<BeforeJam.HairyCat.HairSurface>();
            if (surface != null && surface.gameObject.scene == brush.gameObject.scene) return null;
            SpikeExclaim existing = Object.FindFirstObjectByType<SpikeExclaim>();
            if (existing != null && existing.Brush == brush) return existing;
            var go = new GameObject("Spike Exclaim");
            SceneManager.MoveGameObjectToScene(go, brush.gameObject.scene);
            var exclaim = go.AddComponent<SpikeExclaim>();
            exclaim.Init(brush);
            return exclaim;
        }
    }
}
