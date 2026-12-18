// '다음에 빗을 구역' 하나 위에 작은 픽셀 느낌표(가는 막대와 점) 하나를 계속 띄운다. 느낌표는 하나뿐이다.
// 다음에 빗을 구역은 목표 판정(HairyBallGoal.TryGetNextRegion)이 준다: 아직 빗지 않은 구역 가운데 가장 헝클어진 구역(비슷하면 꼬리 자리에서 가장 먼 구역). 제일 뭉친 한 곳으로 이끈다.
// 느낌표가 뜨는 자리는 그 구역의 가운데가 아니라, 그 구역에서 아직 꼬리 쪽을 안 향한 털들 가운데 꼬리에서 가장 먼 쪽 끝이다(HairyBallGoal.TryGetNextMark). 거기서 꼬리 쪽으로 그으면 뭉친 털 위를 지나간다.
// 그 자리가 카메라에서 보이는 쪽이면 느낌표의 아래 끝(점)이 그 털의 화면 자리에 와서 그림이 바로 위에 서고, 공 뒤쪽이면 그쪽 공 테두리(털 길이까지 든 화면 반지름)에서 한 값(그림 높이 x exclaimRimGap)만큼 밖에 떠서 공을 돌리라고 알린다. 처음 나타날 때 한 번만 살짝 튀어 오른다.
// 다음 구역이 바뀌면 새 구역이 0.3초 이어진 뒤에 0.15초 동안 미끄러져 옮긴다. 정리가 끝나면 없다. 털이 솟는 지점이나 빙 도는 지점에는 띄우지 않는다.
// 어디에 띄울지는 SpikeExclaimLogic이 센다. 씬 파일은 고치지 않는다: SpikeExclaimBootstrap이 씬이 열릴 때 HairyBallBrush가 든 공에 붙인다(고양이용 HairSurface가 있는 씬은 뺀다).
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
        // 느낌표 그림은 하나를 미리 만들어 두고 켜고 끄기만 한다.
        RectTransform markRect;
        Image markImage;
        ExclaimGuide guide;
        bool ready;

        public HairyBallBrush Brush => brush;
        /// <summary>지금까지 느낌표가 새로 나타난 횟수(구역을 옮긴 것은 세지 않는다). 확인용이다.</summary>
        public int Shown { get; private set; }
        /// <summary>지금 떠 있는 느낌표의 수. 0 아니면 1이다. 확인용이다.</summary>
        public int ActiveMarks => SpikeExclaimLogic.ActiveCount(guide);
        /// <summary>지금 화면에 보이는 느낌표의 수. 0 아니면 1이다. 확인용이다.</summary>
        public int VisibleMarks { get; private set; }
        /// <summary>느낌표가 가리키는 구역이 지금 공 뒤쪽이라 테두리에 떠 있는지. 확인용이다.</summary>
        public bool AtRim { get; private set; }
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
            var go = new GameObject("Exclaim", typeof(RectTransform), typeof(Image));
            markRect = (RectTransform)go.transform;
            markRect.SetParent(transform, false);
            markRect.anchorMin = Vector2.zero;
            markRect.anchorMax = Vector2.zero;
            markRect.pivot = new Vector2(0.5f, 0f); // 기준점은 아래 가운데: 느낌표의 아래 끝(점)이 가리키는 자리에 온다
            markImage = go.GetComponent<Image>();
            markImage.sprite = Art;
            markImage.raycastTarget = false;
            markImage.enabled = false;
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

        // 다음에 빗을 구역을 읽어 느낌표가 가리킬 곳을 맞춘다. 판정(HairyBallGoal)이 없거나 정리가 끝났거나 다음 구역이 없으면 띄우지 않는다.
        void Watch(float now)
        {
            Vector3 next = Vector3.zero;
            // 자리는 구역 가운데가 아니라 그 구역에서 아직 꼬리 쪽을 안 향한 털들의, 꼬리에서 가장 먼 쪽 끝이다(HairyBallGoal.TryGetNextMark).
            // 빗는 동안 자리가 조금씩 바뀌어도 Step이 새 자리가 HoldSeconds 이어진 뒤에만 미끄러져 옮기므로 떨리지 않는다.
            bool hasNext = goal != null && !goal.IsCleared && goal.TryGetNextMark(out next);
            bool was = guide.active;
            SpikeExclaimLogic.Step(ref guide, hasNext, next, now);
            if (guide.active && !was) Shown++;
        }

        void Place(Camera cam, float now)
        {
            VisibleMarks = 0;
            AtRim = false;
            markImage.enabled = false;
            if (cam == null || !guide.active) return;
            Transform ball = finder != null ? finder.transform : brush.transform;
            float radius = ball.lossyScale.x;
            Transform view = cam.transform;
            // 직교 카메라는 아주 먼 곳에서 보는 것으로 셈한다(테두리가 딱 반구의 끝이 된다).
            Vector3 eye = cam.orthographic ? ball.position - view.forward * (Mathf.Max(radius, 1e-3f) * 10000f) : view.position;
            Vector3 direction = ball.rotation * SpikeExclaimLogic.Current(guide, now);
            // 보이는 쪽이면 그 방향의 공 겉(띄우지 않는다), 뒤쪽이면 그쪽 공 테두리다.
            Vector3 world = SpikeExclaimLogic.MarkSpot(direction, ball.position, radius, eye, view.up);
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0f) return;
            // 한 칸을 화면의 픽셀 격자 한 칸에 맞춘다(격자를 모르면 빗 배율의 절반).
            int scale = SpikeExclaimLogic.MarkScale(CombCursor.ScaleFor(brush), Screen.width, GridWidth(cam));
            // 고양이 커지기: 느낌표는 고양이에 붙은 것이라 같은 배율로 함께 커진다(정수 칸으로 맞춘다).
            scale = Mathf.Max(1, Mathf.RoundToInt(scale * CatGrowLogic.Of(brush)));
            Vector2 size = new Vector2(ArtWidth, ArtHeight) * scale;
            Vector2 ballScreen = cam.WorldToScreenPoint(ball.position);
            bool front = SpikeExclaimLogic.IsFront(direction, ball.position, radius, eye);
            // 공의 화면 테두리 반지름을 지금 카메라로 잰다(털 길이까지 든 보이는 반지름). 카메라가 다가가 공이 커지면 함께 커진다.
            HairyBallSettings settings = brush.Settings;
            float hair = settings != null ? settings.hairLength : 0f;
            float gap = settings != null ? settings.exclaimRimGap : SpikeExclaimLogic.RimGapPerHeight;
            float far = cam.orthographic ? float.PositiveInfinity : (view.position - ball.position).magnitude;
            float rimWorld = SpikeExclaimLogic.SilhouetteRadius(radius * (1f + hair), far);
            Vector2 rimScreen = cam.WorldToScreenPoint(ball.position + view.right * rimWorld);
            float rimPixels = (rimScreen - ballScreen).magnitude;
            // 보이는 면: 그림의 아래 끝이 가리키는 털의 화면 자리. 뒤쪽: 테두리에서 한 값만큼 밖.
            Vector2 foot = SpikeExclaimLogic.MarkFoot(front, screen, ballScreen, rimPixels, size.y, gap);
            // 뒤쪽인데 테두리 밖 자리가 화면 밖이면(고양이가 커진 막바지) 같은 방향을 지킨 채 그림 전체가 화면 안, 위 띠와 아래 띠 사이에 들어오게 끌어들인다.
            Vector2 screenSize = new Vector2(Screen.width, Screen.height);
            float topBand = SpikeExclaimLogic.BandPixels(SpikeExclaimLogic.TopBandAt1080, screenSize.y);
            float bottomBand = SpikeExclaimLogic.BandPixels(SpikeExclaimLogic.BottomBandAt1080, screenSize.y);
            bool pulled = false;
            if (!front)
            {
                Vector2 inside = SpikeExclaimLogic.PullIntoScreen(foot, size, screenSize, topBand, bottomBand, ballScreen);
                pulled = inside != foot;
                foot = inside;
            }
            // 처음 나타날 때 한 번만 살짝 튀어 오른다(픽셀 칸 단위).
            float t = Mathf.Clamp01((now - guide.bornAt) / HopSeconds);
            float hop = Mathf.Round(Mathf.Sin(t * Mathf.PI) * HopPixels) * scale;
            // 왼쪽 아래 모서리를 칸의 배수 자리에 두어 화면의 픽셀 격자와 줄이 맞게 한다.
            Vector2 corner = new Vector2(foot.x - size.x * 0.5f, foot.y);
            float left = Mathf.Round(corner.x / scale) * scale;
            float bottom = Mathf.Round(corner.y / scale) * scale;
            if (pulled)
            {
                // 칸에 맞추다 다시 밖으로 나가면 한 칸 안쪽으로 들이고, 튀어 오르는 것도 위 띠 아래까지만 한다.
                if (left < 0f) left += scale;
                if (left + size.x > screenSize.x) left -= scale;
                if (bottom < bottomBand) bottom += scale;
                if (bottom + size.y > screenSize.y - topBand) bottom -= scale;
                hop = Mathf.Clamp(hop, 0f, Mathf.Max(0f, screenSize.y - topBand - (bottom + size.y)));
            }
            markRect.sizeDelta = size;
            // 기준점이 아래 가운데라 모서리에 그림 너비의 절반을 더한 곳이 자리다.
            markRect.anchoredPosition = new Vector2(left + size.x * 0.5f, bottom + hop);
            markImage.enabled = true;
            VisibleMarks = 1;
            AtRim = !front;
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
