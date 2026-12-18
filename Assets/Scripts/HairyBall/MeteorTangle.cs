// 별똥별. 처음 빗은 뒤부터 meteorIntervalSeconds마다 공 겉의 랜덤한 한 곳(보이는 면이든 뒤쪽이든)으로 픽셀 별똥별 하나가 화면 밖에서 meteorFlightSeconds 동안 날아와 닿는다.
// 날아오는 것은 코드로 그린다: 밝은 네모 머리(흰 속, 노란 겉)와 뒤로 길게 끌리며 점점 작고 옅어지는 노란 칸들의 꼬리. 프레임마다 보이도록 재생 그림(pixelfx)을 되풀이하지 않는다.
// 닿는 순간 그 자리에 터지는 pixelfx(meteorBoomEffect)가 한 번 나고, 둘레(meteorRadius) 털이 흐트러져(meteorStrength) 다시 뭉치고, 그 자리 털이 잠깐 부풀었다 가라앉는다(HairRenderer.Bump).
// 털이 흐트러지면 진행률은 꼬리 목표(HairyBallGoal)가 여느 때처럼 다시 세어 내려간다. 느낌표 규칙은 그대로다. 정리가 끝나면(IsCleared) 더 띄우지 않고 날던 것도 거둔다.
// 언제, 어디에, 어떻게 흐트러지는가의 셈은 MeteorTangleLogic(순수 함수)에 있다. 값은 HairyBallSettings의 meteor 칸들이다.
// 효과는 빗질 스파크(CombSpark)와 같은 길로 띄운다: 공 앞의 월드에 카메라를 보는 스프라이트라 픽셀 처리 앞에 그려지고, 공 뒤로 가면 공에 가려진다.
// 닿는 자리는 공 겉의 그 점이 화면에 보이는 바로 그 자리다(깊이만 카메라 쪽으로 당긴다). 터지는 그림은 그림의 원점이 아니라 그려진 칸들의 한가운데가 그 자리에 오게 당긴다.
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
        static readonly Dictionary<Sprite, Vector2> opaqueCenters = new Dictionary<Sprite, Vector2>();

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

            if (boom != null && boom.IsPlaying) AnchorBoom();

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
                Show(boom, settings.meteorBoomEffect, settings.meteorBoomSize);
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

        // 터지는 그림을 닿은 자리에 맞춘다: 지금 프레임 그림에서 그려진 칸들의 한가운데가 닿은 자리에 온다.
        void AnchorBoom()
        {
            if (boom == null) return;
            Transform t = boom.transform;
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam != null) t.rotation = cam.transform.rotation;
            var renderer = boom.GetComponent<SpriteRenderer>();
            Vector2 c = renderer != null && renderer.sprite != null ? OpaqueCenter(renderer.sprite) : Vector2.zero;
            float scale = t.localScale.x;
            t.position = ImpactWorld(bumpCenter) - t.right * (c.x * scale) - t.up * (c.y * scale);
        }

        // 그림에서 그려진(투명하지 않은) 칸들을 두른 네모의 한가운데. 그림의 원점(피벗)에서 잰 그림 단위. 그림마다 한 번만 센다.
        static Vector2 OpaqueCenter(Sprite sprite)
        {
            if (opaqueCenters.TryGetValue(sprite, out Vector2 known)) return known;
            Vector2 result = sprite.bounds.center;
            RenderTexture rt = null;
            Texture2D copy = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                Texture2D texture = sprite.texture;
                Rect rect = sprite.textureRect;
                int w = Mathf.Max(1, Mathf.RoundToInt(rect.width));
                int h = Mathf.Max(1, Mathf.RoundToInt(rect.height));
                rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(texture, rt);
                RenderTexture.active = rt;
                copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(rect.x, rect.y, w, h), 0, 0);
                copy.Apply();
                Color32[] pixels = copy.GetPixels32();
                int minX = w, minY = h, maxX = -1, maxY = -1;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        if (pixels[y * w + x].a < 26) continue;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
                if (maxX >= 0)
                {
                    Vector2 middle = new Vector2((minX + maxX + 1) * 0.5f, (minY + maxY + 1) * 0.5f);
                    result = (sprite.textureRectOffset + middle - sprite.pivot) / Mathf.Max(sprite.pixelsPerUnit, 1e-4f);
                }
            }
            catch (System.Exception)
            {
                result = sprite.bounds.center;
            }
            RenderTexture.active = previous;
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
            if (copy != null) Destroy(copy);
            opaqueCenters[sprite] = result;
            return result;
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
            float height = sprite.sprite != null ? sprite.sprite.bounds.size.y : 1f;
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
