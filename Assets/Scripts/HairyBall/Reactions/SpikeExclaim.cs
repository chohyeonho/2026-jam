// 작은 픽셀 느낌표(가는 막대와 점) 하나를 계속 띄운다. 느낌표는 하나뿐이다.
// 길 안내가 켜져 있으면(HairyBallSettings.exclaimGuide) 느낌표는 정해진 길(ExclaimGuideLogic.Path: 꼬리에서 먼 띠부터 한 바퀴씩)의 지금 획 시작 자리에 뜨고,
// 그 자리에서 어느 쪽으로 얼마나 그을지 공 겉에 붙은 짧은 선(어두운 띠 안에서 흰 점이 시작에서 끝으로 흐르고, 끝에 화살촉)을 함께 보인다.
// 플레이어가 안내한 방향과 범위를 실제로 빗었을 때만(ExclaimGuideLogic.Feed) 다음 획으로 넘어간다. 길을 다 돌았는데 정리가 안 끝났으면 처음 획부터 다시 돈다.
// 길 안내가 꺼져 있으면 예전처럼 목표 판정(HairyBallGoal.TryGetNextRegion)이 주는 가장 헝클어진 구역 위에 뜬다.
// 그 자리가 카메라에서 보이는 쪽이면 그 방향의 공 겉 곁에, 공 뒤쪽이면 그쪽 공 테두리 곁에 놓여 공을 돌리라고 알린다(그때 선은 숨긴다). 처음 나타날 때 한 번만 살짝 튀어 오른다.
// 정리가 끝나면 없다. 어디에 띄울지는 SpikeExclaimLogic이 센다. 씬 파일은 고치지 않는다: SpikeExclaimBootstrap이 씬이 열릴 때 HairyBallBrush가 든 공에 붙인다(고양이용 HairSurface가 있는 씬은 뺀다).
using System.Collections.Generic;
using BeforeJam.HairyBall.Comb;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // 영점 찾기와 목표 판정이 이번 프레임의 구역 값을 다시 센 뒤에 읽는다
    public class SpikeExclaim : MonoBehaviour
    {
        const float HopSeconds = 0.25f;
        const int HopPixels = 3;
        public const int ArtWidth = 3;
        public const int ArtHeight = 8;
        // 안내 선: 점은 픽셀 격자 한 칸이다. 흰 점이 FlowPeriod칸마다 FlowOn칸 켜진 채 1초에 FlowCellsPerSecond칸씩 시작에서 끝으로 흐른다.
        const int LineDotCount = 48;
        const int HeadDotCount = 4;
        const float FlowCellsPerSecond = 8f;
        const int FlowPeriod = 5;
        const int FlowOn = 3;
        const float HeadDegrees = 40f;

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
        // 느낌표 그림은 하나를 미리 만들어 두고 켜고 끄기만 한다. 안내 선의 점들도 그렇다.
        RectTransform markRect;
        Image markImage;
        RectTransform[] darkRects;
        Image[] darkImages;
        RectTransform[] whiteRects;
        Image[] whiteImages;
        ExclaimGuide guide;
        bool ready;

        // 길 안내의 상태.
        List<GuideStroke> path;
        Vector3 pathTail;
        float pathRadius = -1f;
        GuideFollow follow;
        int guideIndex;
        bool guiding;

        public HairyBallBrush Brush => brush;
        /// <summary>지금까지 느낌표가 새로 나타난 횟수(구역을 옮긴 것은 세지 않는다). 확인용이다.</summary>
        public int Shown { get; private set; }
        /// <summary>지금 떠 있는 느낌표의 수. 0 아니면 1이다. 확인용이다.</summary>
        public int ActiveMarks => SpikeExclaimLogic.ActiveCount(guide);
        /// <summary>지금 화면에 보이는 느낌표의 수. 0 아니면 1이다. 확인용이다.</summary>
        public int VisibleMarks { get; private set; }
        /// <summary>느낌표가 가리키는 자리가 지금 공 뒤쪽이라 테두리에 떠 있는지. 확인용이다.</summary>
        public bool AtRim { get; private set; }
        public bool Showing => VisibleMarks > 0;
        /// <summary>지금 길 안내로 느낌표를 띄우는 중인지. 확인용이다.</summary>
        public bool Guiding => guiding;
        /// <summary>길에서 지금 차례인 획의 번호(0부터). 확인용이다.</summary>
        public int GuideIndex => guideIndex;
        /// <summary>길의 획 수. 아직 길을 만들지 않았으면 0. 확인용이다.</summary>
        public int GuideCount => path != null ? path.Count : 0;
        /// <summary>지금까지 다음 획으로 넘어간 횟수. 확인용이다.</summary>
        public int GuideAdvances { get; private set; }
        /// <summary>지금 화면에 켜져 있는 안내 선의 칸 수(어두운 띠의 칸). 선을 숨겼으면 0. 확인용이다.</summary>
        public int LineCells { get; private set; }

        /// <summary>지금 차례인 획(공 로컬 좌표)을 준다. 길 안내 중이 아니면 false. 확인용이다.</summary>
        public bool TryGetGuideStroke(out GuideStroke stroke)
        {
            stroke = default;
            if (!guiding || path == null || guideIndex < 0 || guideIndex >= path.Count) return false;
            stroke = path[guideIndex];
            return true;
        }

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
            // 그리는 차례: 선의 어두운 띠, 그 위에 흰 점, 맨 위에 느낌표.
            int dots = LineDotCount + HeadDotCount;
            darkRects = new RectTransform[dots];
            darkImages = new Image[dots];
            whiteRects = new RectTransform[dots];
            whiteImages = new Image[dots];
            for (int i = 0; i < dots; i++) darkImages[i] = MakeDot("Line Dark", Outline, out darkRects[i]);
            for (int i = 0; i < dots; i++) whiteImages[i] = MakeDot("Line White", White, out whiteRects[i]);
            markImage = MakeDot("Exclaim", White, out markRect);
            markImage.sprite = Art;
            ready = true;
        }

        Image MakeDot(string name, Color32 color, out RectTransform rect)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.enabled = false;
            return image;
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

        // 느낌표가 가리킬 곳을 맞춘다. 판정(HairyBallGoal)이 없거나 정리가 끝났으면 띄우지 않는다.
        // 길 안내가 켜져 있으면 지금 차례 획의 시작 자리이고, 플레이어의 빗질이 그 획에 맞으면 다음 획으로 넘긴다. 꺼져 있으면 다음에 빗을 구역이다.
        void Watch(float now)
        {
            Vector3 next = Vector3.zero;
            bool hasNext = false;
            float hold = SpikeExclaimLogic.HoldSeconds;
            guiding = false;
            if (goal != null && !goal.IsCleared)
            {
                HairyBallSettings settings = goal.Settings != null ? goal.Settings : brush.Settings;
                if (settings != null && settings.exclaimGuide)
                {
                    EnsurePath(settings);
                    if (path.Count > 0)
                    {
                        if (ExclaimGuideLogic.Feed(ref follow, path[guideIndex], brush.IsCombing, brush.CombPoint,
                            settings.exclaimGuideStartDegrees, settings.exclaimGuideAngleDegrees, settings.exclaimGuideLengthShare))
                        {
                            // 길을 다 돌았는데 정리가 안 끝났으면 처음 획부터 다시 돈다.
                            guideIndex = (guideIndex + 1) % path.Count;
                            GuideAdvances++;
                        }
                        next = path[guideIndex].from;
                        hasNext = true;
                        hold = 0f;
                        guiding = true;
                    }
                }
                else hasNext = goal.TryGetNextRegion(out next);
            }
            bool was = guide.active;
            SpikeExclaimLogic.Step(ref guide, hasNext, next, now, hold);
            if (guide.active && !was) Shown++;
        }

        // 길은 꼬리 자리와 붓 반지름이 바뀔 때만 다시 만든다(그때 첫 획부터다).
        void EnsurePath(HairyBallSettings settings)
        {
            Vector3 tail = goal.TailDirection;
            if (path != null && tail == pathTail && Mathf.Approximately(settings.brushRadius, pathRadius)) return;
            path = ExclaimGuideLogic.Path(tail, settings.brushRadius);
            pathTail = tail;
            pathRadius = settings.brushRadius;
            guideIndex = 0;
            follow = default;
        }

        void Place(Camera cam, float now)
        {
            VisibleMarks = 0;
            AtRim = false;
            LineCells = 0;
            markImage.enabled = false;
            for (int i = 0; i < darkImages.Length; i++)
            {
                darkImages[i].enabled = false;
                whiteImages[i].enabled = false;
            }
            if (cam == null || !guide.active) return;
            Transform ball = finder != null ? finder.transform : brush.transform;
            float radius = ball.lossyScale.x;
            Transform view = cam.transform;
            // 직교 카메라는 아주 먼 곳에서 보는 것으로 셈한다(테두리가 딱 반구의 끝이 된다).
            Vector3 eye = cam.orthographic ? ball.position - view.forward * (Mathf.Max(radius, 1e-3f) * 10000f) : view.position;
            Vector3 direction = ball.rotation * SpikeExclaimLogic.Current(guide, now);
            // 보이는 쪽이면 그 방향의 공 겉, 뒤쪽이면 그쪽 공 테두리다.
            Vector3 world = SpikeExclaimLogic.MarkSpot(direction, ball.position, radius, eye, view.up, SpikeRingLogic.Lift);
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0f) return;
            // 한 칸을 화면의 픽셀 격자 한 칸에 맞춘다(격자를 모르면 빗 배율의 절반).
            int scale = SpikeExclaimLogic.MarkScale(CombCursor.ScaleFor(brush), Screen.width, GridWidth(cam));
            Vector2 size = new Vector2(ArtWidth, ArtHeight) * scale;
            float ballPixels = Mathf.Max(0f, CombCursor.BallScreenDiameter(brush));
            Vector2 ballScreen = cam.WorldToScreenPoint(ball.position);
            // 가리키는 자리 바로 곁, 공 밖 쪽에 놓는다.
            Vector2 center = SpikeExclaimLogic.MarkCenter(screen, ballScreen, ballPixels, size.y);
            // 처음 나타날 때 한 번만 살짝 튀어 오른다(픽셀 칸 단위).
            float t = Mathf.Clamp01((now - guide.bornAt) / HopSeconds);
            float hop = Mathf.Round(Mathf.Sin(t * Mathf.PI) * HopPixels) * scale;
            // 왼쪽 아래 모서리를 칸의 배수 자리에 두어 화면의 픽셀 격자와 줄이 맞게 한다.
            Vector2 corner = center - size * 0.5f;
            markRect.sizeDelta = size;
            markRect.anchoredPosition = new Vector2(Mathf.Round(corner.x / scale) * scale, Mathf.Round(corner.y / scale) * scale + hop);
            markImage.enabled = true;
            VisibleMarks = 1;
            AtRim = !SpikeExclaimLogic.IsFront(direction, ball.position, radius, eye);
            // 선은 획의 시작 자리가 보이는 쪽일 때만 그린다.
            if (guiding && !AtRim && path != null && guideIndex < path.Count) DrawLine(cam, ball, radius, eye, scale, now, path[guideIndex]);
        }

        // 획의 시작에서 끝까지 공 겉을 따라 픽셀 칸으로 선을 놓는다: 어두운 띠(칸마다 3x3칸) 안에서 흰 점(1칸)이 시작에서 끝으로 흐르고, 끝에 화살촉을 단다. 뒤쪽으로 넘어간 부분은 그리지 않는다.
        void DrawLine(Camera cam, Transform ball, float radius, Vector3 eye, int scale, float now, GuideStroke stroke)
        {
            Vector2 a = cam.WorldToScreenPoint(ball.position + ball.rotation * stroke.from * radius);
            Vector2 b = cam.WorldToScreenPoint(ball.position + ball.rotation * stroke.to * radius);
            int count = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / scale) + 1, 2, LineDotCount);
            int flow = Mathf.FloorToInt(now * FlowCellsPerSecond);
            int used = 0;
            Vector2 first = Vector2.zero, last = Vector2.zero;
            bool reachedEnd = false;
            for (int i = 0; i < count; i++)
            {
                Vector3 local = Vector3.Slerp(stroke.from, stroke.to, i / (float)(count - 1)).normalized;
                Vector3 dir = ball.rotation * local;
                if (!SpikeExclaimLogic.IsFront(dir, ball.position, radius, eye)) continue;
                Vector3 screen = cam.WorldToScreenPoint(ball.position + dir * (radius * (1f + SpikeRingLogic.Lift)));
                if (screen.z <= 0f) continue;
                var cell = new Vector2(Mathf.Round(screen.x / scale), Mathf.Round(screen.y / scale));
                if (used > 0 && cell == last)
                {
                    if (i == count - 1) reachedEnd = true;
                    continue;
                }
                bool lit = i == count - 1 || Mathf.Repeat(i - flow, FlowPeriod) < FlowOn;
                PutDot(used, cell, scale, lit);
                if (used == 0) first = cell;
                last = cell;
                used++;
                if (i == count - 1) reachedEnd = true;
            }
            // 화살촉: 끝 칸에서 뒤로 벌어지는 두 갈래(갈래마다 2칸). 늘 켜 둔다.
            if (reachedEnd && used >= 2)
            {
                Vector2 along = (last - first).normalized;
                whiteImages[used - 1].enabled = true;
                for (int side = -1; side <= 1; side += 2)
                {
                    float turn = side * HeadDegrees * Mathf.Deg2Rad;
                    var barb = new Vector2(along.x * Mathf.Cos(turn) - along.y * Mathf.Sin(turn), along.x * Mathf.Sin(turn) + along.y * Mathf.Cos(turn));
                    for (int k = 1; k <= HeadDotCount / 2; k++)
                    {
                        Vector2 p = last - barb * (k * 1.3f);
                        PutDot(used, new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)), scale, true);
                        used++;
                    }
                }
            }
            LineCells = used;
        }

        void PutDot(int index, Vector2 cell, int scale, bool lit)
        {
            darkRects[index].sizeDelta = new Vector2(3f, 3f) * scale;
            darkRects[index].anchoredPosition = (cell - Vector2.one) * scale;
            darkImages[index].enabled = true;
            whiteRects[index].sizeDelta = new Vector2(scale, scale);
            whiteRects[index].anchoredPosition = cell * scale;
            whiteImages[index].enabled = lit;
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
