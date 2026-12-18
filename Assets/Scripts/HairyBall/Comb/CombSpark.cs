// 빗질 효과. 빗이 털을 실제로 밀 때(HairyBallBrush.Stroke가 장을 바꾼 프레임) 빗 앞 모서리(끄는 쪽 앞)에 작은 스파크를 낸다.
// 스파크는 게임에 든 pixelfx 파생본의 hit-spark(HairyBallSettings.combSparkEffect)를 PixelFxPlayer로 한 번 재생한 것이다.
// 낼지 말지와 간격은 CombSparkLogic이 센다: 빗이 화면에서 combSparkEveryCells칸 갈 때마다 하나, 한꺼번에 combSparkMax개까지, 정리가 끝난 뒤에는 내지 않는다.
// 빗과 느낌표(화면 위 캔버스)와 달리 공 앞의 월드에 카메라를 보는 스프라이트로 놓아 픽셀 처리 앞에 그려진다. 그래서 털과 같은 칸과 팔레트로 뭉개지고, 느낌표와 빗은 그 위에 그려진다.
// 스프라이트가 알파를 남기므로 색 배경 위에서도 배경만 있는 칸이 아니라 팔레트를 거치는 칸이 된다.
using Jam.Core.Effects;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall.Comb
{
    [DefaultExecutionOrder(950)] // 빗(Update)이 이번 프레임의 털을 민 뒤에 읽는다
    public class CombSpark : MonoBehaviour
    {
        const float DefaultGridWidth = 240f;
        const int SortingOrder = 100;
        // 공 겉보다 이만큼(공 반지름 배) 카메라 쪽에 놓아 털에 묻히지 않게 한다.
        const float DepthLift = 1.08f;
        // 빗 그림에서 닿은 자리(피벗)부터 빗살 끝까지의 그림 픽셀 수. CombCursor.Init의 피벗(3 / CombArt.CombHeight)과 같다.
        const float CombEdgeArtPixels = 3f;
        static readonly int GridWidthId = Shader.PropertyToID("_GridWidth");

        HairyBallBrush brush;
        HairyBallGoal goal;
        int goalLookFrame = -1000;
        Transform root;
        PixelFxPlayer[] players = new PixelFxPlayer[0];
        CombSparkState state;
        int lastChanges;

        public HairyBallBrush Brush => brush;
        /// <summary>지금까지 낸 스파크 수. 확인용이다.</summary>
        public int Emitted { get; private set; }
        /// <summary>지금 떠 있는 스파크 수. 확인용이다.</summary>
        public int Active
        {
            get
            {
                int n = 0;
                for (int i = 0; i < players.Length; i++)
                    if (players[i] != null && players[i].IsPlaying) n++;
                return n;
            }
        }

        public void Init(HairyBallBrush brush)
        {
            this.brush = brush;
            goal = brush != null ? brush.GetComponent<HairyBallGoal>() : null;
            lastChanges = brush != null ? brush.FieldChanges : 0;
            state = default;
        }

        void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
        }

        void LateUpdate()
        {
            if (brush == null) return;
            HairyBallSettings settings = brush.Settings;
            if (settings == null) return;
            if (goal == null && Time.frameCount - goalLookFrame >= 30)
            {
                goalLookFrame = Time.frameCount;
                goal = FindFirstObjectByType<HairyBallGoal>();
            }
            int changes = brush.FieldChanges;
            bool furMoved = changes != lastChanges;
            lastChanges = changes;

            Camera cam = CombCursor.ViewCamera(brush);
            if (cam == null) return;
            float cell = Mathf.Max(1f, cam.pixelWidth / GridWidth(cam));
            Vector3 screen = cam.WorldToScreenPoint(CombCursor.BallWorldPoint(brush, brush.CombPoint));
            Vector2 at = new Vector2(screen.x, screen.y) / cell;
            bool enabledNow = settings.combSparkEnabled && settings.combSparkEffect != null;
            bool cleared = goal != null && goal.IsCleared;
            if (CombSparkLogic.Step(ref state, enabledNow, cleared, brush.IsCombing, furMoved, at / CatGrowLogic.Of(brush), // 간격은 몸 기준: 고양이가 커진 만큼 화면에서 더 가야 하나가 난다
               
                settings.combSparkEveryCells, settings.combSparkMax, Active))
                Emit(cam, settings, at, cell);
        }

        void Emit(Camera cam, HairyBallSettings settings, Vector2 at, float cell)
        {
            PixelFxPlayer player = FreePlayer(settings.combSparkMax);
            if (player == null) return;
            // 빗 그림은 빗살 한가운데가 닿은 자리이고 빗살 끝이 거기서 그림 3칸(CombCursor의 피벗) 앞이다.
            float combEdgeCells = CombEdgeArtPixels * CombCursor.ScaleFor(brush) / cell;
            Vector2 front = CombSparkLogic.Front(at, state.direction, CombSparkLogic.Lead(combEdgeCells)) * cell;
            Vector3 center = CombCursor.BallCenter(brush);
            Transform view = cam.transform;
            float depth = Vector3.Dot(center - view.position, view.forward) - CombCursor.BallWorldRadius(brush) * DepthLift;
            depth = Mathf.Max(depth, cam.nearClipPlane + 0.01f);
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(front.x, front.y, depth));
            float cellWorld = (cam.ScreenToWorldPoint(new Vector3(front.x + cell, front.y, depth)) - world).magnitude;
            PixelFxAsset effect = settings.combSparkEffect;

            Transform t = player.transform;
            t.position = world;
            t.rotation = view.rotation * Quaternion.Euler(0f, 0f, CombSparkLogic.AngleDegrees(state.direction));
            float scale = CombSparkLogic.Scale(settings.combSparkCells, cellWorld, effect.PixelsPerUnit);
            t.localScale = Vector3.one * scale;
            // 그림의 원점이 아니라 십자 빛의 한가운데가 그 자리에 오게 당긴다.
            Vector2 offset = CombSparkLogic.FlareOffsetPixels / Mathf.Max(effect.PixelsPerUnit, 1e-4f) * scale;
            t.position = world - t.right * offset.x - t.up * offset.y;
            player.gameObject.layer = brush.gameObject.layer;
            player.Speed = settings.combSparkSpeed;
            player.HueShift = settings.combSparkHueShift;
            player.Play(effect);
            Emitted++;
        }

        // 쉬고 있는 재생기를 돌려준다. max개까지만 만들고, 모두 재생 중이면 null.
        PixelFxPlayer FreePlayer(int max)
        {
            for (int i = 0; i < players.Length; i++)
                if (players[i] != null && !players[i].IsPlaying) return players[i];
            if (players.Length >= max) return null;
            if (root == null)
            {
                var rootGo = new GameObject("Comb Sparks (HairyBall)");
                if (brush.gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(rootGo, brush.gameObject.scene);
                root = rootGo.transform;
            }
            var go = new GameObject("Comb Spark", typeof(SpriteRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<SpriteRenderer>().sortingOrder = SortingOrder;
            var player = go.AddComponent<PixelFxPlayer>();
            player.PlayOnEnable = false;
            player.Loop = PixelFxPlayer.LoopMode.Once;
            player.WhenFinished = PixelFxPlayer.EndAction.Hide;
            player.UnscaledTime = true;
            var grown = new PixelFxPlayer[players.Length + 1];
            players.CopyTo(grown, 0);
            grown[players.Length] = player;
            players = grown;
            return player;
        }

        // 이 카메라에 걸린 픽셀화 격자의 가로 칸 수. 알 수 없으면 240.
        static float GridWidth(Camera cam)
        {
            var raster = cam.GetComponent<global::Core.RasterRendererSwitch>();
            if (raster == null || !raster.isActiveAndEnabled || raster.Current != global::Core.RasterMode.Pixel) return DefaultGridWidth;
            Material material = raster.PixelOverride;
            float width = material != null && material.HasProperty(GridWidthId) ? material.GetFloat(GridWidthId) : 0f;
            return width > 0f ? width : DefaultGridWidth;
        }
    }
}
