// 털을 더 빗어야 하는 곳 위에 작은 픽셀 느낌표(가는 막대와 점)를 계속 띄운다. 그곳이 다 빗어지면 사라진다.
// 더 빗어야 하는 곳은 목표 판정(HairyBallGoal)이 모자라다고 보는 곳이다: 털이 뾰족하게 솟는 지점 가운데 꼬리 자리 둘레 밖에 남은 것. 꼬리 자리에서 먼 것부터 SpikeExclaimLogic.MaxMarks개까지다.
// 느낌표는 그 지점 바로 곁 공 밖 쪽 화면 자리에 놓이고 프레임마다 지점을 따라간다. 지점이 공 뒤쪽으로 돌아가면 숨고 앞으로 오면 다시 보인다. 처음 나타날 때 한 번만 살짝 튀어 오른다. 정리가 끝나면 하나도 없다.
// 어디에 띄울지는 SpikeExclaimLogic이 가린다. 씬 파일은 고치지 않는다: SpikeExclaimBootstrap이 씬이 열릴 때 HairyBallBrush가 든 공에 붙인다(고양이용 HairSurface가 있는 씬은 뺀다).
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
        int lookFrame = -1000;
        // 느낌표 그림은 MaxMarks개를 미리 만들어 두고 켜고 끄기만 한다.
        readonly RectTransform[] markRects = new RectTransform[SpikeExclaimLogic.MaxMarks];
        readonly Image[] markImages = new Image[SpikeExclaimLogic.MaxMarks];
        readonly SpikeExclaimMark[] marks = new SpikeExclaimMark[SpikeExclaimLogic.MaxMarks];
        readonly List<Vector3> spots = new List<Vector3>(SpikeExclaimLogic.MaxMarks);
        bool ready;

        public HairyBallBrush Brush => brush;
        /// <summary>지금까지 느낌표가 새로 나타난 횟수. 확인용이다.</summary>
        public int Shown { get; private set; }
        /// <summary>지금 켜진 느낌표의 수(공 뒤쪽이라 숨은 것도 센다). 확인용이다.</summary>
        public int ActiveMarks => SpikeExclaimLogic.ActiveCount(marks);
        /// <summary>지금 화면에 보이는 느낌표의 수. 확인용이다.</summary>
        public int VisibleMarks { get; private set; }
        public bool Showing => VisibleMarks > 0;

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
            goal = brush.GetComponent<HairyBallGoal>();

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            for (int i = 0; i < markRects.Length; i++)
            {
                var go = new GameObject("Exclaim " + i, typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = Vector2.zero;
                var image = go.GetComponent<Image>();
                image.sprite = Art;
                image.raycastTarget = false;
                image.enabled = false;
                markRects[i] = rect;
                markImages[i] = image;
            }
            ready = true;
        }

        void LateUpdate()
        {
            if (!ready) return;
            if (brush == null)
            {
                Destroy(gameObject); // 공이 사라졌다
                return;
            }
            if (goal == null && Time.frameCount - lookFrame >= 30)
            {
                lookFrame = Time.frameCount;
                goal = FindFirstObjectByType<HairyBallGoal>();
            }
            Camera cam = CombCursor.ViewCamera(brush);
            float now = Time.unscaledTime;
            Watch(now);
            Place(cam, now);
        }

        // 더 빗어야 하는 곳을 다시 골라 느낌표 칸을 맞춘다. 판정(HairyBallGoal)이 없으면 모자란 곳도 알 수 없으니 하나도 띄우지 않는다.
        void Watch(float now)
        {
            if (finder == null || goal == null || goal.IsCleared)
            {
                SpikeExclaimLogic.ClearAll(marks);
                return;
            }
            // 솟는 곳만 읽는다. 털이 빙 돌기만 하는 지점은 빠진다.
            SpikeExclaimLogic.NeedsComb(finder.Spikes, goal.TailDirection,
                SpikeExclaimLogic.InsideDegrees(goal.GoalRadiusDegrees), false, spots);
            int before = 0;
            for (int i = 0; i < marks.Length; i++)
                if (marks[i].active && marks[i].bornAt == now) before++;
            SpikeExclaimLogic.Track(marks, spots, now);
            for (int i = 0; i < marks.Length; i++)
                if (marks[i].active && marks[i].bornAt == now) Shown++;
            Shown -= before;
        }

        void Place(Camera cam, float now)
        {
            VisibleMarks = 0;
            if (cam == null || finder == null)
            {
                for (int i = 0; i < markImages.Length; i++) markImages[i].enabled = false;
                return;
            }
            Transform ball = finder.transform;
            float radius = ball.lossyScale.x;
            Transform view = cam.transform;
            // 한 칸을 화면의 픽셀 격자 한 칸에 맞춘다(격자를 모르면 빗 배율의 절반).
            int scale = SpikeExclaimLogic.MarkScale(CombCursor.ScaleFor(brush), Screen.width, GridWidth(cam));
            Vector2 size = new Vector2(ArtWidth, ArtHeight) * scale;
            float ballPixels = Mathf.Max(0f, CombCursor.BallScreenDiameter(brush));
            Vector2 ballScreen = cam.WorldToScreenPoint(ball.position);
            for (int i = 0; i < marks.Length; i++)
            {
                // 공 뒤쪽으로 돌아간 지점의 느낌표는 숨긴다. 칸은 켜진 채라 앞으로 오면 튀지 않고 다시 보인다.
                if (!marks[i].active || !SpikeExclaimLogic.InFront(marks[i].local, ball.position, ball.rotation, radius,
                        view.position, view.forward, cam.orthographic))
                {
                    markImages[i].enabled = false;
                    continue;
                }
                Vector3 world = ball.position + (ball.rotation * marks[i].local) * (radius * (1f + SpikeRingLogic.Lift));
                Vector3 screen = cam.WorldToScreenPoint(world);
                if (screen.z <= 0f)
                {
                    markImages[i].enabled = false;
                    continue;
                }
                // 솟는 지점 바로 곁, 공 밖 쪽에 놓는다.
                Vector2 center = SpikeExclaimLogic.MarkCenter(screen, ballScreen, ballPixels, size.y);
                // 처음 나타날 때 한 번만 살짝 튀어 오른다(픽셀 칸 단위).
                float t = Mathf.Clamp01((now - marks[i].bornAt) / HopSeconds);
                float hop = Mathf.Round(Mathf.Sin(t * Mathf.PI) * HopPixels) * scale;
                // 왼쪽 아래 모서리를 칸의 배수 자리에 두어 화면의 픽셀 격자와 줄이 맞게 한다.
                Vector2 corner = center - size * 0.5f;
                markRects[i].sizeDelta = size;
                markRects[i].anchoredPosition = new Vector2(Mathf.Round(corner.x / scale) * scale, Mathf.Round(corner.y / scale) * scale + hop);
                markImages[i].enabled = true;
                VisibleMarks++;
            }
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
