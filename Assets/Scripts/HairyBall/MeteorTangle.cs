// 별똥별. 처음 빗은 뒤부터 meteorIntervalSeconds마다 공 겉의 랜덤한 한 곳(보이는 면이든 뒤쪽이든)으로 픽셀 별똥별 하나가 화면 밖에서 meteorFlightSeconds 동안 날아와 닿는다.
// 날아오는 것은 코드로 그린다: 밝은 네모 머리와 뒤로 길게 끌리며 점점 작고 옅어지는 칸들의 꼬리. 화면에는 흰 라벤더로 보인다. 프레임마다 보이도록 재생 그림(pixelfx)을 되풀이하지 않는다.
// 닿는 순간 그 자리에 터지는 pixelfx(meteorBoomEffect)가 한 번 나고, 둘레(meteorRadius) 털이 흐트러져(meteorStrength) 다시 뭉치고, 그 자리 털이 잠깐 부풀었다 가라앉는다(HairRenderer.Bump).
// 털이 흐트러지면 진행률은 꼬리 목표(HairyBallGoal)가 여느 때처럼 다시 세어 내려간다. 느낌표 규칙은 그대로다. 정리가 끝나면(IsCleared) 더 띄우지 않고 날던 것도 거둔다.
// 언제, 어디에, 어떻게 흐트러지는가의 셈은 MeteorTangleLogic(순수 함수)에 있다. 값은 HairyBallSettings의 meteor 칸들이다.
// 효과는 빗질 스파크(CombSpark)와 같은 길로 띄운다: 공 앞의 월드에 카메라를 보는 스프라이트라 픽셀 처리 앞에 그려지고, 공 뒤로 가면 공에 가려진다.
// 닿는 자리는 공 겉의 그 점이 화면에 보이는 바로 그 자리다(깊이만 카메라 쪽으로 당긴다). 터지는 그림은 공 전체보다 카메라 쪽에 두어 어느 쪽도 공이나 털에 묻히지 않고, 효과 캔버스의 한가운데가 닿은 자리에 온다. 게임 시간으로 프레임이 넘어가고, 밝기(meteorBoomIntensity)와 색(meteorBoomColor, 흰 라벤더)을 곱하고, meteorBoomSeconds 뒤에 스러진다.
// 씬 파일은 고치지 않는다. MeteorTangleWatch가 빗(HairyBallBrush)이 있는 씬에서 meteorEnabled가 켜져 있으면 붙인다.
using System.Collections.Generic;
using BeforeJam.HairyBall.Comb;
using Jam.Core.Effects;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // 털(HairRenderer.LateUpdate)이 이번 프레임의 털을 그린 뒤에 뽈록을 얹는다
    public class MeteorTangle : MonoBehaviour
    {
        const int SortingOrder = 100;
        // 보이는 면에 닿을 때 효과를 공 겉의 그 점보다 이만큼(공 반지름 배) 카메라 쪽에 두어 털에 묻히지 않게 한다. 화면 위 자리는 그대로다.
        const float DepthLift = 0.3f;
        // 별똥별 머리 한 변(공 반지름 배)과 꼬리 칸 수, 꼬리 칸 사이(머리 한 변 배).
        const float HeadSize = 0.14f;
        const int TailCells = 14;
        const float TailStep = 0.8f;
        static readonly Color CoreColor = new Color(1f, 1f, 0.9f, 1f);
        static readonly Color GlowColor = new Color(1f, 0.92f, 0.35f, 1f);
        static readonly Color TailNear = new Color(1f, 0.95f, 0.5f, 0.95f);
        static readonly Color TailFar = new Color(1f, 0.75f, 0.2f, 0.2f);

        static Sprite square;
        // 터지는 그림을 두는 깊이: 공 중심에서 카메라 쪽으로 공 반지름의 이만큼. 공 겉(1)과 털, 뽈록보다 앞이다.
        const float BoomLift = 1.5f;
        // 터지는 그림이 meteorBoomSeconds 뒤에 스러지는 데 걸리는 시간(초).
        const float BoomFade = 0.2f;

        float boomScale = 1f;
        float boomTime;

        HairyBallBrush brush;
        HairyBallGoal goal;
        SphereField field;
        HairRenderer hair;
        System.Random rng;
        float sinceLast;
        bool flying;
        float flightTime;
        Vector3 target = Vector3.up;
        Vector3 startOffset;
        float bumpTime = -1f;
        Vector3 bumpCenter;
        Transform root;
        Transform meteor;
        Transform[] pieces;
        PixelFxPlayer boom;
        int lookFrame = -1000;

        /// <summary>지금 별똥별이 날아오는 중인지.</summary>
        public bool IsFlying => flying;
        /// <summary>지금 닿은 자리의 털이 부풀어 있는 중인지.</summary>
        public bool IsBumping => bumpTime >= 0f;
        /// <summary>지금까지 닿은 별똥별 수. 확인용이다.</summary>
        public int Fallen { get; private set; }
        /// <summary>마지막으로 겨눈 자리(공의 로컬 좌표, 단위 벡터).</summary>
        public Vector3 Target => target;

        public void Init(HairyBallBrush brush)
        {
            this.brush = brush;
            goal = brush != null ? brush.GetComponent<HairyBallGoal>() : null;
            field = brush != null ? brush.GetComponent<SphereField>() : null;
            hair = brush != null ? brush.GetComponent<HairRenderer>() : null;
            sinceLast = 0f;
            flying = false;
            bumpTime = -1f;
        }

        /// <summary>랜덤의 씨앗을 준다. 같은 씨앗이면 같은 차례로 같은 자리에 떨어진다. 주지 않으면 설정의 meteorSeed(0이면 판마다 다른 씨앗)를 쓴다.</summary>
        public void Reseed(int seed)
        {
            rng = new System.Random(seed);
        }

        void OnDestroy()
        {
            if (root != null) Destroy(root.gameObject);
        }

        void Look()
        {
            if ((goal != null && field != null && hair != null) || Time.frameCount - lookFrame < 30) return;
            lookFrame = Time.frameCount;
            if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();
            if (field == null) field = FindFirstObjectByType<SphereField>();
            if (hair == null) hair = FindFirstObjectByType<HairRenderer>();
        }

        void Update()
        {
            if (brush == null) return;
            HairyBallSettings settings = brush.Settings;
            if (settings == null) return;
            Look();
            bool cleared = goal != null && goal.IsCleared;
            bool fire = MeteorTangleLogic.Step(ref sinceLast, Time.deltaTime, settings.meteorIntervalSeconds, settings.meteorEnabled, brush.FieldChanges > 0, cleared);
            if (fire && !flying)
            {
                if (rng == null) rng = new System.Random(settings.meteorSeed != 0 ? settings.meteorSeed : System.Environment.TickCount);
                Launch(MeteorTangleLogic.RandomDirection(rng));
            }
        }

        /// <summary>공의 로컬 방향 direction 자리로 별똥별 하나를 지금 띄운다. 주기와 상관없이 부를 수 있다(확인용 그림이 쓴다).</summary>
        public void Launch(Vector3 direction)
        {
            if (brush == null || brush.Settings == null || direction.sqrMagnitude < 1e-12f) return;
            target = direction.normalized;
            flying = true;
            flightTime = 0f;

            // 날아오기 시작하는 곳: 닿을 자리에서 화면 위 가장자리 바로 밖까지 올라간 높이, 옆으로 그 0.6배. 그래서 나는 동안 거의 내내 화면 안에 보인다.
            Camera cam = CombCursor.ViewCamera(brush);
            Vector3 end = ImpactWorld(target);
            if (cam != null)
            {
                Transform view = cam.transform;
                float depth = Mathf.Max(Vector3.Dot(end - view.position, view.forward), cam.nearClipPlane + 0.01f);
                float height = cam.orthographic ? cam.orthographicSize * 2f : 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float pixels = Mathf.Max(cam.pixelHeight, 1);
                float endY = cam.WorldToScreenPoint(end).y;
                float rise = Mathf.Max(pixels - endY + pixels * 0.05f, pixels * 0.3f) * (height / pixels);
                float side = rng != null && rng.NextDouble() < 0.5 ? -1f : 1f;
                startOffset = view.up * rise + view.right * (side * rise * 0.6f);
            }
            else startOffset = Vector3.up * 5f;

            EnsureMeteor();
            meteor.gameObject.SetActive(true);
            PlaceMeteor(0f);
        }

        void LateUpdate()
        {
            if (brush == null) return;
            HairyBallSettings settings = brush.Settings;
            if (settings == null) return;

            if (flying)
            {
                if (goal != null && goal.IsCleared)
                {
                    flying = false;
                    HideMeteor();
                }
                else
                {
                    flightTime += Time.deltaTime;
                    float k = flightTime / Mathf.Max(settings.meteorFlightSeconds, 0.05f);
                    if (k >= 1f) Land(settings);
                    else PlaceMeteor(k);
                }
            }

            if (boom != null && boom.IsPlaying)
            {
                boomTime += Time.deltaTime;
                if (settings.meteorBoomSeconds > 0f && boomTime >= settings.meteorBoomSeconds) boom.FadeOut(BoomFade);
                AnchorBoom();
            }

            if (bumpTime >= 0f)
            {
                bumpTime += Time.deltaTime;
                float k = bumpTime / Mathf.Max(settings.meteorBumpSeconds, 0.01f);
                if (k >= 1f)
                {
                    bumpTime = -1f;
                    if (hair != null) hair.Bump(bumpCenter, 0f, 0f); // 한 번 더 그려 제 꼴로 돌린다
                }
                else if (hair != null) hair.Bump(bumpCenter, settings.meteorBumpRadius > 0f ? Mathf.Min(settings.meteorBumpRadius, settings.meteorRadius) : settings.meteorRadius, settings.meteorBumpHeight * MeteorTangleLogic.BumpCurve(k)); // 뽈록은 뭉치는 둘레보다 좁게, 닿은 자리 둘레에서만 솟는다
            }
        }

        // 닿았다: 터지는 효과, 둘레 털 흐트러뜨리기, 뽈록 시작.
        void Land(HairyBallSettings settings)
        {
            flying = false;
            HideMeteor();
            Fallen++;
            bumpCenter = target;

            if (settings.meteorBoomEffect != null)
            {
                if (boom == null) boom = NewPlayer("Meteor Boom", PixelFxPlayer.LoopMode.Once);
                boom.UnscaledTime = false; // 게임 시간으로 넘긴다: 프레임이 느린 때에도 터지는 첫 프레임들을 건너뛰지 않는다
                boom.Intensity = settings.meteorBoomIntensity;
                boom.GetComponent<SpriteRenderer>().color = settings.meteorBoomColor;
                Show(boom, settings.meteorBoomEffect, settings.meteorBoomSize);
                boomScale = boom.transform.localScale.x;
                boomTime = 0f;
                AnchorBoom();
            }

            if (field != null && field.IsReady)
            {
                float mean = field.MeanLength();
                if (mean < 1e-4f) mean = 1f;
                var vertices = field.Vertices;
                var vectors = field.Vectors;
                bool any = false;
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector3 v = MeteorTangleLogic.Scrambled(vertices[i], vectors[i], target, settings.meteorRadius, settings.meteorStrength, mean, out bool changed);
                    if (!changed) continue;
                    field.SetVector(i, v);
                    any = true;
                }
                if (any) field.NotifyChanged();
            }

            bumpTime = 0f;
        }

        // 공의 로컬 방향 direction 자리가 닿는 곳의 월드 좌표. 공이 돌면 따라 돈다.
        // 카메라에서 보이는 면이면 화면에서 그 점과 똑같은 자리에, 깊이만 카메라 쪽으로 당겨 놓는다. 안 보이는 면이면 그 점 그대로라 공에 가려진다.
        Vector3 ImpactWorld(Vector3 direction)
        {
            Vector3 center = CombCursor.BallCenter(brush);
            Vector3 point = CombCursor.BallWorldPoint(brush, direction);
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam == null) return point;
            if (Vector3.Dot(point - center, cam.transform.position - center) <= 0f) return point;
            Vector3 screen = cam.WorldToScreenPoint(point);
            float depth = Mathf.Max(screen.z - CombCursor.BallWorldRadius(brush) * DepthLift, cam.nearClipPlane + 0.01f);
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        }

        // 터지는 그림을 닿은 자리에 맞춘다: 효과 캔버스의 한가운데가 화면에서 닿은 자리에 온다.
        void AnchorBoom()
        {
            if (boom == null) return;
            Transform t = boom.transform;
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam != null) t.rotation = cam.transform.rotation;
            // 프레임마다 피벗이 효과의 원점이라, 캔버스 한가운데(원점에서 잰 자리)는 모든 프레임에서 같다. 그래서 그림이 프레임마다 튀지 않는다.
            Vector2 c = boom.Effect != null ? (Vector2)boom.Effect.LocalBounds.center : Vector2.zero;
            Vector3 at = BoomWorld(bumpCenter, out float shrink);
            float scale = boomScale * shrink;
            t.localScale = Vector3.one * scale;
            t.position = at - t.right * (c.x * scale) - t.up * (c.y * scale);
        }

        // 터지는 그림을 놓는 곳. 보이는 면이면 화면에서 닿은 자리 그대로이고, 깊이는 공 전체보다 카메라 쪽(공 중심에서 반지름의 BoomLift배 앞)이라 그림의 어느 쪽도 공이나 털에 묻히지 않는다.
        // 가까워진 만큼 커 보이지 않게 크기에 곱할 몫(shrink)을 함께 준다. 안 보이는 면이면 그 점 그대로라 공에 가려진다.
        Vector3 BoomWorld(Vector3 direction, out float shrink)
        {
            shrink = 1f;
            Vector3 center = CombCursor.BallCenter(brush);
            Vector3 point = CombCursor.BallWorldPoint(brush, direction);
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam == null) return point;
            if (Vector3.Dot(point - center, cam.transform.position - center) <= 0f) return point;
            Vector3 screen = cam.WorldToScreenPoint(point);
            float centerDepth = cam.WorldToScreenPoint(center).z;
            float depth = Mathf.Max(centerDepth - CombCursor.BallWorldRadius(brush) * BoomLift, cam.nearClipPlane + 0.01f);
            if (!cam.orthographic && centerDepth > 1e-4f) shrink = depth / centerDepth;
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        }

        void EnsureRoot()
        {
            if (root != null) return;
            var rootGo = new GameObject("Meteors (HairyBall)");
            if (brush.gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(rootGo, brush.gameObject.scene);
            root = rootGo.transform;
        }

        // 별똥별의 칸들: 0 노란 겉, 1 흰 속, 그 뒤로 꼬리 칸들.
        void EnsureMeteor()
        {
            if (meteor != null) return;
            EnsureRoot();
            if (square == null)
            {
                square = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f), Texture2D.whiteTexture.width);
                square.name = "MeteorSquare";
            }
            var go = new GameObject("Meteor");
            go.transform.SetParent(root, false);
            meteor = go.transform;
            pieces = new Transform[TailCells + 2];
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = new GameObject(i == 0 ? "Glow" : i == 1 ? "Core" : "Tail", typeof(SpriteRenderer));
                piece.transform.SetParent(meteor, false);
                piece.layer = brush.gameObject.layer;
                var renderer = piece.GetComponent<SpriteRenderer>();
                renderer.sprite = square;
                if (i == 0)
                {
                    renderer.color = GlowColor;
                    renderer.sortingOrder = SortingOrder + 1;
                }
                else if (i == 1)
                {
                    renderer.color = CoreColor;
                    renderer.sortingOrder = SortingOrder + 2;
                }
                else
                {
                    renderer.color = Color.Lerp(TailNear, TailFar, (i - 1) / (float)TailCells);
                    renderer.sortingOrder = SortingOrder;
                }
                pieces[i] = piece.transform;
            }
        }

        void HideMeteor()
        {
            if (meteor != null) meteor.gameObject.SetActive(false);
        }

        // 별똥별을 길의 k(0 시작 ~ 1 닿음) 자리에 놓는다. 머리가 앞이고 꼬리 칸들이 온 쪽으로 줄지어 작아진다. 칸은 화면에 반듯한 네모다.
        void PlaceMeteor(float k)
        {
            if (meteor == null || pieces == null) return;
            Vector3 end = ImpactWorld(target);
            Vector3 at = Vector3.Lerp(end + startOffset, end, Mathf.Clamp01(k));
            Vector3 back = startOffset.sqrMagnitude > 1e-12f ? startOffset.normalized : Vector3.up;
            float unit = Mathf.Max(CombCursor.BallWorldRadius(brush) * HeadSize, 1e-4f);
            Camera cam = CombCursor.ViewCamera(brush);
            Quaternion facing = cam != null ? cam.transform.rotation : Quaternion.identity;
            for (int i = 0; i < pieces.Length; i++)
            {
                Transform t = pieces[i];
                t.rotation = facing;
                if (i == 0)
                {
                    t.position = at;
                    t.localScale = Vector3.one * (unit * 1.7f);
                }
                else if (i == 1)
                {
                    t.position = at;
                    t.localScale = Vector3.one * unit;
                }
                else
                {
                    int n = i - 1; // 1..TailCells
                    float f = n / (float)TailCells;
                    t.position = at + back * (unit * (0.6f + n * TailStep));
                    t.localScale = Vector3.one * (unit * Mathf.Lerp(1.3f, 0.3f, f));
                }
            }
        }

        // 빗질 스파크(CombSpark.FreePlayer)와 같은 길로 재생기를 만든다.
        PixelFxPlayer NewPlayer(string name, PixelFxPlayer.LoopMode loop)
        {
            EnsureRoot();
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(root, false);
            go.layer = brush.gameObject.layer;
            go.GetComponent<SpriteRenderer>().sortingOrder = SortingOrder;
            var player = go.AddComponent<PixelFxPlayer>();
            player.PlayOnEnable = false;
            player.Loop = loop;
            player.WhenFinished = PixelFxPlayer.EndAction.Hide;
            player.UnscaledTime = true;
            return player;
        }

        // 효과를 재생하고, 그림 높이가 size(공 반지름 1 기준)가 되게 크기를 맞춘다.
        void Show(PixelFxPlayer player, PixelFxAsset effect, float size)
        {
            var sprite = player.GetComponent<SpriteRenderer>();
            sprite.enabled = true;
            player.transform.localScale = Vector3.one;
            player.Play(effect);
            // 높이는 효과 캔버스의 높이다. 첫 프레임 그림은 그려진 곳만 잘라 둔 것이라 그 높이로 맞추면 크기가 프레임에 따라 달라진다.
            float height = effect != null && effect.size.y > 0 ? effect.LocalBounds.size.y : (sprite.sprite != null ? sprite.sprite.bounds.size.y : 1f);
            float world = Mathf.Max(size, 0.01f) * CombCursor.BallWorldRadius(brush);
            player.transform.localScale = Vector3.one * (world / Mathf.Max(height, 1e-4f));
        }
    }

    /// <summary>플레이가 시작되면 하나 만들어져, 빗이 있는 씬에서 meteorEnabled가 켜져 있으면 별똥별(MeteorTangle)을 붙인다. 씬 파일은 고치지 않는다.</summary>
    public class MeteorTangleWatch : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("MeteorTangleWatch");
            DontDestroyOnLoad(go);
            go.AddComponent<MeteorTangleWatch>();
        }

        void Update()
        {
            if (Time.frameCount % 15 != 0) return;
            HairyBallBrush brush = FindFirstObjectByType<HairyBallBrush>();
            if (brush == null || brush.Settings == null || !brush.Settings.meteorEnabled) return;
            if (brush.GetComponent<MeteorTangle>() == null) brush.gameObject.AddComponent<MeteorTangle>().Init(brush);
        }
    }
}
