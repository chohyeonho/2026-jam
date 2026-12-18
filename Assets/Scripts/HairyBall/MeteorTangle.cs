// 별똥별. 처음 빗은 뒤부터 meteorIntervalSeconds마다 공 겉의 랜덤한 한 곳(보이는 면이든 뒤쪽이든)으로 픽셀 별똥별 하나가 화면 밖에서 meteorFlightSeconds 동안 날아와 닿는다.
// 날아오는 것은 코드로 그린다: 밝은 네모 머리와 뒤로 길게 끌리며 점점 작고 옅어지는 칸들의 꼬리. 화면에는 흰 라벤더로 보인다. 프레임마다 보이도록 재생 그림(pixelfx)을 되풀이하지 않는다.
// 닿는 순간 그 자리에 터지는 pixelfx(meteorBoomEffect)가 한 번 나고, 둘레(meteorRadius) 털이 흐트러져(meteorStrength) 다시 뭉치고, 그 자리 털이 잠깐 부풀었다 가라앉는다(HairRenderer.Bump).
// 털이 흐트러지면 진행률은 꼬리 목표(HairyBallGoal)가 여느 때처럼 다시 세어 내려간다. 느낌표 규칙은 그대로다. 정리가 끝나면(IsCleared) 더 띄우지 않고 날던 것도 거둔다.
// 언제, 어디에, 어떻게 흐트러지는가의 셈은 MeteorTangleLogic(순수 함수)에 있다. 값은 HairyBallSettings의 meteor 칸들이다.
// 효과는 빗질 스파크(CombSpark)와 같은 길로 띄운다: 공 앞의 월드에 카메라를 보는 스프라이트라 픽셀 처리 앞에 그려지고, 공 뒤로 가면 공에 가려진다.
// 닿는 자리는 공 겉의 그 점이 화면에 보이는 바로 그 자리다(깊이만 카메라 쪽으로 당긴다). 터지는 그림은 공 전체보다 카메라 쪽에 두어 어느 쪽도 공이나 털에 묻히지 않고, 효과의 원점(부딪는 점)이 닿은 자리에 온다. 게임 시간으로 프레임이 넘어가고, 밝기(meteorBoomIntensity)와 색(meteorBoomColor, 흰 라벤더)을 곱하고, meteorBoomSeconds 뒤에 스러진다.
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
        // tsparkle 임시(합치지 않는다): 후보 번호. 0이면 원래 그림, 1~3이면 네모 줄기와 쾅 대신 반짝이를 그린다.
        // 1: 닿을 때 pixelfx pickups/collect-burst, 2: pixelfx ice/snowflake-burst, 3: 코드로 그린 작은 별 다섯 개. 떨어지는 것은 셋 다 코드로 그린 흰 십자 반짝이와 가루.
        public static int SparkleCandidate;
        public static string SparkleNote = "";
        const int TrailCount = 8;
        static Sprite[] sparkleTwinkle;
        static readonly Sprite[][] sparkleSheets = new Sprite[3][];
        Transform sparkleRoot;
        SpriteRenderer sparkleHead;
        SpriteRenderer[] sparkleTrail;
        float[] trailAge;
        Vector3[] trailAt;
        int trailNext;
        float trailTimer;
        SpriteRenderer[] sparklePops;
        float popTime = -1f;
        int popKind;
        int seenFallen;
        float sparkleClock;

        static Sprite[] SparkleTwinkle()
        {
            if (sparkleTwinkle != null && sparkleTwinkle.Length > 0 && sparkleTwinkle[0] != null) return sparkleTwinkle;
            int[] arms = { 1, 2, 3, 4, 3, 2 };
            const int n = 11;
            const int mid = 5;
            sparkleTwinkle = new Sprite[arms.Length];
            Color white = Color.white;
            Color tip = new Color(1f, 1f, 0.8f, 1f);
            Color edge = new Color(0.27f, 0.16f, 0.42f, 0.9f);
            Color none = new Color(0f, 0f, 0f, 0f);
            for (int frame = 0; frame < arms.Length; frame++)
            {
                int a = arms[frame];
                var px = new Color[n * n];
                for (int i = 0; i < px.Length; i++) px[i] = none;
                for (int d = -a; d <= a; d++)
                {
                    Color col = Mathf.Abs(d) == a && a > 1 ? tip : white;
                    px[mid * n + mid + d] = col;
                    px[(mid + d) * n + mid] = col;
                }
                if (a >= 3)
                {
                    px[(mid + 1) * n + mid + 1] = white;
                    px[(mid + 1) * n + mid - 1] = white;
                    px[(mid - 1) * n + mid + 1] = white;
                    px[(mid - 1) * n + mid - 1] = white;
                }
                var outlined = (Color[])px.Clone();
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        if (px[y * n + x].a > 0f) continue;
                        bool near = (x > 0 && px[y * n + x - 1].a > 0f) || (x < n - 1 && px[y * n + x + 1].a > 0f) || (y > 0 && px[(y - 1) * n + x].a > 0f) || (y < n - 1 && px[(y + 1) * n + x].a > 0f);
                        if (near) outlined[y * n + x] = edge;
                    }
                }
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels(outlined);
                tex.Apply();
                sparkleTwinkle[frame] = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), n);
            }
            return sparkleTwinkle;
        }

        // 받은 pixelfx 그림(저장소 뿌리의 ThirdParty/pixelfx, Unity가 들이지 않는 곳)을 읽어 칸으로 자른다. 칸 크기는 공개 목록의 크기다.
        static Sprite[] SparkleSheet(int which)
        {
            if (sparkleSheets[which] != null && (sparkleSheets[which].Length == 0 || sparkleSheets[which][0] != null)) return sparkleSheets[which];
            string name = which == 1 ? "collect-burst" : which == 2 ? "snowflake-burst" : "poof"; // 0 = 후보4 poof
            int fw = which == 1 ? 112 : 140;
            int fh = which == 1 ? 108 : 120;
            sparkleSheets[which] = new Sprite[0];
            try
            {
                string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "ThirdParty", "pixelfx", name + ".png");
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(System.IO.File.ReadAllBytes(path)) || tex.width < fw || tex.height < fh)
                {
                    SparkleNote += name + ".png not usable " + tex.width + "x" + tex.height + "; ";
                    return sparkleSheets[which];
                }
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                if (SparkleCut(name, tex, which)) return sparkleSheets[which]; int cols = tex.width / fw;
                int rows = tex.height / fh;
                var list = new Sprite[cols * rows];
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++)
                        list[r * cols + c] = Sprite.Create(tex, new Rect(c * fw, tex.height - (r + 1) * fh, fw, fh), new Vector2(0.5f, 0.5f), fh);
                sparkleSheets[which] = list;
                SparkleNote += name + ".png " + tex.width + "x" + tex.height + " -> " + cols + "x" + rows + " frames of " + fw + "x" + fh + " (left over " + (tex.width % fw) + "," + (tex.height % fh) + "); ";
            }
            catch (System.Exception e)
            {
                SparkleNote += name + " failed: " + e.Message + "; ";
            }
            return sparkleSheets[which];
        }

        // tsparkle2 임시: 받은 그림의 칸을 pixelfx 의 .png.meta(ThirdParty/pixelfx/<이름>.png.meta.txt 로 옮겨 둔 것)의 spriteSheet rect 그대로 자른다. 칸마다 크기와 자리가 다르고 pivot 도 meta 의 것이다.
        public static int SparklePopFrame = -1;
        static bool SparkleCut(string name, Texture2D tex, int which)
        {
            string metaPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "ThirdParty", "pixelfx", name + ".png.meta.txt");
            if (!System.IO.File.Exists(metaPath)) { SparkleNote += name + ": no meta, grid cut; "; return false; }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var rects = new List<Rect>();
            var pivots = new List<Vector2>();
            bool inRect = false;
            float x = 0f, y = 0f, w = 0f;
            foreach (string raw in System.IO.File.ReadAllLines(metaPath))
            {
                string t = raw.Trim();
                if (t == "rect:") { inRect = true; continue; }
                if (inRect)
                {
                    if (t.StartsWith("x: ")) x = float.Parse(t.Substring(3), inv);
                    else if (t.StartsWith("y: ")) y = float.Parse(t.Substring(3), inv);
                    else if (t.StartsWith("width: ")) w = float.Parse(t.Substring(7), inv);
                    else if (t.StartsWith("height: "))
                    {
                        rects.Add(new Rect(x, y, w, float.Parse(t.Substring(8), inv)));
                        pivots.Add(new Vector2(0.5f, 0.5f));
                        inRect = false;
                    }
                    continue;
                }
                if (t.StartsWith("pivot: {") && rects.Count > 0)
                {
                    string[] parts = t.Substring(8).TrimEnd('}').Split(',');
                    if (parts.Length == 2)
                        pivots[rects.Count - 1] = new Vector2(float.Parse(parts[0].Substring(parts[0].IndexOf(':') + 1).Trim(), inv), float.Parse(parts[1].Substring(parts[1].IndexOf(':') + 1).Trim(), inv));
                }
            }
            float big = 1f;
            float small = 100000f;
            for (int i = 0; i < rects.Count; i++)
            {
                big = Mathf.Max(big, Mathf.Max(rects[i].width, rects[i].height));
                small = Mathf.Min(small, Mathf.Min(rects[i].width, rects[i].height));
            }
            var list = new List<Sprite>();
            string cells = "";
            for (int i = 0; i < rects.Count; i++)
            {
                Rect r = rects[i];
                if (r.width < 1f || r.height < 1f || r.xMax > tex.width || r.yMax > tex.height) continue;
                list.Add(Sprite.Create(tex, r, pivots[i], big));
                if (i < 40) cells += "(" + r.x + "," + r.y + "," + r.width + "," + r.height + ")";
            }
            SparkleNote += "\n" + name + ".png " + tex.width + "x" + tex.height + ": meta rects " + rects.Count + ", frames used " + list.Count + ", cell side " + small + ".." + big + " px, cells x,y,w,h (y from bottom): " + cells + "; ";
            if (list.Count == 0) return false;
            sparkleSheets[which] = list.ToArray();
            return true;
        }

        SpriteRenderer NewSparkle(string name, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(sparkleRoot, false);
            go.layer = brush.gameObject.layer;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }

        void EnsureSparkle()
        {
            if (sparkleRoot != null) return;
            EnsureRoot();
            var go = new GameObject("Sparkle");
            go.transform.SetParent(root, false);
            sparkleRoot = go.transform;
            sparkleHead = NewSparkle("Head", SortingOrder + 3);
            sparkleTrail = new SpriteRenderer[TrailCount];
            trailAge = new float[TrailCount];
            trailAt = new Vector3[TrailCount];
            for (int i = 0; i < TrailCount; i++)
            {
                sparkleTrail[i] = NewSparkle("Dust", SortingOrder + 2);
                trailAge[i] = -1f;
            }
            sparklePops = new SpriteRenderer[6];
            for (int i = 0; i < sparklePops.Length; i++) sparklePops[i] = NewSparkle("Pop", SortingOrder + 4);
        }

        // 후보 그림을 그린다. LateUpdate의 나는 셈과 닿는 셈 뒤에 부른다.
        void SparkleTick(HairyBallSettings settings)
        {
            if (SparkleCandidate <= 0)
            {
                if (sparkleRoot != null && sparkleRoot.gameObject.activeSelf) sparkleRoot.gameObject.SetActive(false);
                seenFallen = Fallen;
                return;
            }
            EnsureSparkle();
            if (!sparkleRoot.gameObject.activeSelf) sparkleRoot.gameObject.SetActive(true);
            if (meteor != null && meteor.gameObject.activeSelf) meteor.gameObject.SetActive(false);
            if (boom != null)
            {
                var boomRenderer = boom.GetComponent<SpriteRenderer>();
                if (boomRenderer != null) boomRenderer.enabled = false;
            }

            Camera cam = CombCursor.ViewCamera(brush);
            Quaternion facing = cam != null ? cam.transform.rotation : Quaternion.identity;
            Vector3 side = cam != null ? cam.transform.right : Vector3.right;
            Vector3 up = cam != null ? cam.transform.up : Vector3.up;
            float radius = Mathf.Max(CombCursor.BallWorldRadius(brush), 1e-4f);
            float dt = Time.deltaTime;
            sparkleClock += dt;
            Sprite[] tw = SparkleTwinkle();
            float headSize = radius * 0.3f;

            if (flying)
            {
                float k = Mathf.Clamp01(flightTime / Mathf.Max(settings.meteorFlightSeconds, 0.05f));
                Vector3 end = ImpactWorld(target);
                Vector3 head = Vector3.Lerp(end + startOffset, end, k);
                sparkleHead.enabled = true;
                sparkleHead.sprite = tw[(int)(sparkleClock * 12f) % tw.Length];
                Transform ht = sparkleHead.transform;
                ht.position = head;
                ht.rotation = facing;
                ht.localScale = Vector3.one * headSize;
                trailTimer += dt;
                if (trailTimer >= 0.07f)
                {
                    trailTimer = 0f;
                    float jx = ((trailNext * 37) % 11 - 5) / 5f;
                    float jy = ((trailNext * 53) % 7 - 3) / 3f;
                    trailAt[trailNext % TrailCount] = head + (side * jx + up * jy) * (headSize * 0.45f);
                    trailAge[trailNext % TrailCount] = 0f;
                    trailNext++;
                }
            }
            else sparkleHead.enabled = false;

            for (int i = 0; i < TrailCount; i++)
            {
                SpriteRenderer dust = sparkleTrail[i];
                if (trailAge[i] < 0f) { dust.enabled = false; continue; }
                trailAge[i] += dt;
                float life = trailAge[i] / 0.5f;
                if (life >= 1f) { trailAge[i] = -1f; dust.enabled = false; continue; }
                dust.enabled = true;
                dust.sprite = tw[((int)(sparkleClock * 12f) + i * 2) % tw.Length];
                dust.color = new Color(1f, 1f, 1f, 1f - life * 0.6f);
                Transform dt2 = dust.transform;
                dt2.position = trailAt[i];
                dt2.rotation = facing;
                dt2.localScale = Vector3.one * (headSize * Mathf.Lerp(0.83f, 0.3f, life));
            }

            if (Fallen != seenFallen)
            {
                seenFallen = Fallen;
                popTime = 0f;
                popKind = SparkleCandidate;
            }
            if (popTime < 0f)
            {
                for (int i = 0; i < sparklePops.Length; i++) sparklePops[i].enabled = false;
                return;
            }
            popTime += dt;
            Vector3 popAt = BoomWorld(bumpCenter, out float shrink);
            float unit = radius * shrink;
            Sprite[] sheet = popKind == 1 ? SparkleSheet(1) : popKind == 2 ? SparkleSheet(2) : popKind == 4 ? SparkleSheet(0) : null;
            if (sheet != null && sheet.Length > 0)
            {
                for (int i = 1; i < sparklePops.Length; i++) sparklePops[i].enabled = false;
                int at = (int)(popTime * sheet.Length / Mathf.Clamp(sheet.Length / 20f, 0.5f, 1f)); SparklePopFrame = at;
                if (at >= sheet.Length)
                {
                    popTime = -1f;
                    sparklePops[0].enabled = false;
                    return;
                }
                sparklePops[0].enabled = true;
                sparklePops[0].sprite = sheet[at];
                sparklePops[0].color = Color.white;
                Transform st = sparklePops[0].transform;
                st.position = popAt;
                st.rotation = facing;
                st.localScale = Vector3.one * (unit * 0.55f); // 가장 큰 칸이 공 지름의 4분의 1쯤
                return;
            }
            float p = popTime / 0.45f;
            if (p >= 1f)
            {
                popTime = -1f;
                for (int i = 0; i < sparklePops.Length; i++) sparklePops[i].enabled = false;
                return;
            }
            for (int i = 0; i < sparklePops.Length; i++)
            {
                SpriteRenderer star = sparklePops[i];
                star.enabled = true;
                star.sprite = tw[((int)(popTime * 14f) + i) % tw.Length];
                star.color = new Color(1f, 1f, 1f, 1f - p * p);
                Transform pt = star.transform;
                pt.rotation = facing;
                if (i == 0)
                {
                    pt.position = popAt;
                    pt.localScale = Vector3.one * (unit * 0.51f * Mathf.Lerp(1.3f, 0.6f, p));
                }
                else
                {
                    float angle = (i - 1) * (Mathf.PI * 2f / (sparklePops.Length - 1)) + 0.5f;
                    float dist = unit * 0.55f * (1f - (1f - p) * (1f - p));
                    float hop = unit * 0.18f * Mathf.Sin(p * Mathf.PI);
                    pt.position = popAt + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * dist + up * hop;
                    pt.localScale = Vector3.one * (unit * 0.3f * Mathf.Lerp(1f, 0.6f, p));
                }
            }
        }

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

            SparkleTick(settings);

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

        // 터지는 그림을 닿은 자리에 맞춘다: 효과의 원점(부딪는 점)이 화면에서 닿은 자리에 온다.
        void AnchorBoom()
        {
            if (boom == null) return;
            Transform t = boom.transform;
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam != null) t.rotation = cam.transform.rotation;
            // 모든 프레임의 피벗이 효과의 원점(부딪는 점)이다. 그 점을 닿은 자리에 두면 번쩍임이 바로 그 자리에서 나고 터지는 덩이가 거기서 위로 솟는다.
            Vector3 at = BoomWorld(bumpCenter, out float shrink);
            t.localScale = Vector3.one * (boomScale * shrink);
            t.position = at;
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
