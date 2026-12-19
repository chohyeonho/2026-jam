// 꼬리 빛. 꼬리를 당길 수 있다는 것을 글자, 화살표, 손가락 그림 없이 꼬리의 반짝임과 색만으로 보인다.
// - 꼬리가 다 자란 순간(HairyBallGoal.TailPopped) 꼬리가 한 번 짧게 반짝인다: 꼬리 색이 밝은 띠 쪽으로 올랐다 내려오고, 꼬리 둘레에 작은 흰 픽셀 별 몇 개가 한 번 커졌다 사라진다. 화면 전체 번쩍임이나 흔들림은 없다.
// - 다 모여 나온 꼬리는 뽑힐 때까지 보라 몸통과 다른 따뜻한 분홍빛 금색 세 띠로 칠한다(덜 모인 꼬리와 몸통은 제 색).
// - 그 뒤 꼬리를 잡기 전까지 꼬리 색이 맥박 주기(약 1초)로 밝아졌다 돌아오고(숨쉬기), 꼬리 옆 끝과 털 올 끝의 크림빛 테두리가 같은 주기로 두꺼워졌다 얇아진다.
//   꼬리 둘레에는 작은 별이 하나씩 엇갈려 반짝인다. 마우스가 꼬리 위에 있으면 한 단계 더 밝고 테두리가 더 두껍다(조작 안내가 떠 있으면 막힌다).
// - 잡으면 숨쉬기를 멈추고, 놓아서 고무줄처럼 제자리로 돌아오면 문이 열릴 때까지(TailPullLayer.IsOut) 다시 숨쉰다.
// 밝기는 꼬리와 꼬리 털 올의 재질 값 _BandShift를 조각마다(MaterialPropertyBlock) 밝은 쪽으로 밀어 그림체의 띠와 점묘 그대로 한두 띠 밝힌다.
// 색과 테두리는 같은 블록의 _GlowOn, _GlowRim, _Glow*색(FurBody, FurStrand 셰이더)으로 넣고, 그 네 색은 화면 팔레트에도 든다(BallFaceLayer.cs의 Apply).
// 값은 HairyBallSettings의 '꼬리 빛' 칸에서 읽는다. 깜빡임은 1초에 세 번을 넘지 않는다(맥박과 반짝임 주기는 1/3초 아래로 내려가지 않는다).
// BallCatBootstrap이 꼬리 당기기 층(TailPullLayer)과 함께 공에 붙인다. 씬 파일은 고치지 않는다.
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeforeJam.HairyBall
{
    public sealed class TailGlow : MonoBehaviour
    {
        public const string StarName = "Tail Glow Star";
        /// <summary>깜빡임의 가장 빠른 빠르기(1초에 몇 번).</summary>
        public const float MaxBlinksPerSecond = 3f;
        static readonly int BandShiftId = Shader.PropertyToID("_BandShift");
        static readonly int GlowOnId = Shader.PropertyToID("_GlowOn");
        static readonly int GlowRimId = Shader.PropertyToID("_GlowRim");
        static readonly int GlowLightId = Shader.PropertyToID("_GlowLight");
        static readonly int GlowMidId = Shader.PropertyToID("_GlowMid");
        static readonly int GlowDeepId = Shader.PropertyToID("_GlowDeep");
        static readonly int GlowRimColorId = Shader.PropertyToID("_GlowRimColor");

        HairyBallGoal goal;
        TailPullLayer pull;
        BallCatParts parts;
        MaterialPropertyBlock block;
        Transform[] stars;
        SpriteRenderer[] starRenderers;
        Texture2D starTexture;
        Sprite starSprite;
        bool revealed;
        bool wasBreathing;
        float flashElapsed = -1f;
        float breathElapsed;
        float glow;
        float rim;
        bool? hoverForCheck;

        /// <summary>꼬리가 다 자라 꼬리 빛이 시작됐는지.</summary>
        public bool IsRevealed => revealed;
        /// <summary>지금 나온 순간의 반짝임 중인지.</summary>
        public bool IsFlashing => flashElapsed >= 0f && flashElapsed < FlashSecondsOf(Settings);
        /// <summary>지금 숨쉬는 중인지(꼬리가 나왔고, 당길 수 있고, 잡거나 돌아가는 중이 아니고, 아직 뽑히지 않았다).</summary>
        public bool IsBreathing => revealed && pull != null && pull.IsActive && !pull.IsOut && !pull.IsGrabbing && !pull.IsSnapping;
        /// <summary>지금 꼬리 색을 밝은 쪽으로 민 양(_BandShift에서 뺀 값).</summary>
        public float Glow => glow;
        /// <summary>확인용: 마우스 대신 '꼬리 위에 올림'을 정한다. null이면 마우스를 읽는다.</summary>
        public bool? HoverForCheck { get => hoverForCheck; set => hoverForCheck = value; }

        HairyBallSettings Settings => goal != null ? goal.Settings : null;

        static float FlashSecondsOf(HairyBallSettings s) => s != null ? s.tailGlowFlashSeconds : 0.4f;
        static float PulseSecondsOf(HairyBallSettings s) => s != null ? s.tailGlowPulseSeconds : 1f;

        /// <summary>지금 꼬리가 꼬리 빛 색(따뜻한 분홍빛 금색)인지: 다 모여 나왔고 아직 뽑히지 않았다. 덜 모인 꼬리와 몸통은 제 색이다.</summary>
        public bool IsTinted => revealed && !(pull != null && pull.IsOut);
        /// <summary>지금 빛 테두리의 몫(0~1, 셰이더의 _GlowRim).</summary>
        public float Rim => rim;

        /// <summary>빛 테두리의 몫: 숨쉬는 동안 min에서 max 사이를 맥박 몫 breath(0~1)만큼 오가고, 마우스를 올리면 hoverRim을 더한다. 숨쉬지 않을 때(잡거나 돌아가는 중)는 min이다. 0~1로 자른다.</summary>
        public static float RimShare(float breath, bool breathing, bool hovering, float min, float max, float hoverRim)
        {
            if (!breathing) return Mathf.Clamp01(min);
            float r = Mathf.Lerp(min, max, Mathf.Clamp01(breath)) + (hovering ? Mathf.Max(hoverRim, 0f) : 0f);
            return Mathf.Clamp01(r);
        }

        /// <summary>반짝임 별 index의 몫 0~1: 별마다 한 번(period초)의 때를 count로 엇갈려, 그 별의 차례에 반 사인으로 한 번 커졌다 사라진다. 주기는 1/MaxBlinksPerSecond 아래로 내려가지 않는다.</summary>
        public static float Twinkle(float elapsed, int index, int count, float period)
        {
            if (count <= 0) return 0f;
            float p = Mathf.Max(period, 1f / MaxBlinksPerSecond);
            // 별 하나가 period 동안 반짝이고, 다음 별이 그 절반 뒤에 시작한다: 늘 한두 별이 떠 있다.
            float cycle = p * 0.5f * count + p * 0.5f;
            float t = Mathf.Repeat(Mathf.Max(elapsed, 0f) - index * p * 0.5f, cycle);
            return FlashScale(t, p);
        }

        /// <summary>반짝임의 몫 0~1: elapsed(초)가 0에서 duration까지 갈 때 0에서 1로 올랐다가 0으로 내린다(반 사인, 한 번). 그 밖은 0.</summary>
        public static float FlashScale(float elapsed, float duration)
        {
            if (duration <= 0f || elapsed < 0f || elapsed >= duration) return 0f;
            return Mathf.Sin(Mathf.PI * elapsed / duration);
        }

        /// <summary>숨쉬기의 몫 0~1: 0에서 시작해 주기 period(초)의 가운데에서 1, 끝에서 다시 0. 주기는 1/MaxBlinksPerSecond 아래로 내려가지 않는다.</summary>
        public static float Breath(float elapsed, float period)
        {
            float p = Mathf.Max(period, 1f / MaxBlinksPerSecond);
            return 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Mathf.Max(elapsed, 0f) / p);
        }

        /// <summary>꼬리 색을 밝은 쪽으로 미는 양. 나온 순간의 반짝임과 (숨쉬기 + 올림) 중 큰 쪽이다. 숨쉬지 않을 때는 올림도 없다.</summary>
        public static float GlowBands(float flashElapsed, float breathElapsed, bool breathing, bool hovering,
            float flashSeconds, float flashBands, float breathSeconds, float breathBands, float hoverBands)
        {
            float flash = Mathf.Max(flashBands, 0f) * FlashScale(flashElapsed, flashSeconds);
            float rest = breathing ? Mathf.Max(breathBands, 0f) * Breath(breathElapsed, breathSeconds) + (hovering ? Mathf.Max(hoverBands, 0f) : 0f) : 0f;
            return Mathf.Max(flash, rest);
        }

        void Start()
        {
            Find();
        }

        void Find()
        {
            if (pull == null) pull = GetComponent<TailPullLayer>();
            if (parts == null) parts = GetComponent<BallCatParts>();
            if (goal != null) return;
            goal = GetComponent<HairyBallGoal>();
            if (goal == null) goal = FindAnyObjectByType<HairyBallGoal>();
            if (goal != null) goal.TailPopped += OnTailPopped;
        }

        void OnDestroy()
        {
            if (goal != null) goal.TailPopped -= OnTailPopped;
            if (stars != null)
                foreach (Transform star in stars)
                    if (star != null) Destroy(star.gameObject);
            if (starSprite != null) Destroy(starSprite);
            if (starTexture != null) Destroy(starTexture);
        }

        void OnTailPopped(Vector3 position, Vector3 direction) => Reveal();

        /// <summary>꼬리가 다 자란 순간과 같다: 한 번 반짝이고 숨쉬기를 시작한다. TailPopped가 부르고, 확인할 때는 직접 부른다.</summary>
        public void Reveal()
        {
            Find();
            HairyBallSettings s = Settings;
            if (revealed || (s != null && !s.tailGlowEnabled)) return;
            revealed = true;
            flashElapsed = 0f;
            breathElapsed = 0f;
        }

        /// <summary>확인용: 나온 순간에서 seconds초 지난 자리로 시간을 옮긴다(반짝임과 숨쉬기 둘 다).</summary>
        public void SetTimeForCheck(float seconds)
        {
            flashElapsed = seconds;
            breathElapsed = seconds;
        }

        void Update()
        {
            if (!revealed) return;
            float dt = Time.unscaledDeltaTime;
            if (flashElapsed >= 0f) flashElapsed += dt;
            bool breathing = IsBreathing;
            // 놓아서 제자리로 돌아온 뒤 다시 숨쉴 때는 어두운 끝에서부터 천천히 시작한다.
            if (breathing && !wasBreathing && flashElapsed >= FlashSecondsOf(Settings)) breathElapsed = 0f;
            else if (breathing) breathElapsed += dt;
            wasBreathing = breathing;
        }

        /// <summary>지금 '마우스가 꼬리 위에 있음'으로 보는지. 조작 안내가 떠 있는 동안(MinigameHelp.BlocksMouse)은 늘 false다.</summary>
        public bool IsHovered => Hovering();

        bool Hovering()
        {
            // 조작 안내가 떠 있는 동안은 마우스를 올려도 밝아지지 않는다(확인용 값보다 먼저 본다).
            if (MinigameHelp.BlocksMouse) return false;
            if (hoverForCheck.HasValue) return hoverForCheck.Value;
            Mouse mouse = Mouse.current;
            return mouse != null && pull != null && pull.IsPointerOnTail(mouse.position.ReadValue());
        }

        // 꼬리가 이번 프레임에 놓인 뒤(BallCatParts.LateUpdate 뒤일 수도 앞일 수도 있다) 색과 별을 놓는다. 색은 재질 값이라 순서와 상관없다.
        void LateUpdate()
        {
            if (!revealed || parts == null) return;
            HairyBallSettings s = Settings;
            float flashSeconds = FlashSecondsOf(s);
            bool breathing = IsBreathing;
            bool hovering = breathing && Hovering();
            float pulse = PulseSecondsOf(s);
            float target = s == null ? 0f : GlowBands(flashElapsed, breathElapsed, breathing, hovering,
                flashSeconds, s.tailGlowFlashBands, pulse, s.tailGlowBreathBands, s.tailGlowHoverBands);
            float rimTarget = s == null ? 0f : RimShare(Breath(breathElapsed, pulse), breathing, hovering, s.tailGlowRimMin, s.tailGlowRimMax, s.tailGlowHoverRim);
            // 올림과 잡기에서 값이 뚝 바뀌지 않게 짧게 따라간다. 반짝임과 숨쉬기의 곡선은 거의 그대로다.
            float follow = s != null ? s.tailGlowFollowSeconds : 0.06f;
            float k = follow <= 0f ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime / follow);
            glow = Mathf.Lerp(glow, target, k);
            rim = Mathf.Lerp(rim, rimTarget, k);
            if (pull != null && pull.IsOut) { glow = target; rim = rimTarget; }
            bool tinted = IsTinted && s != null;
            Paint(parts.Tail, glow, tinted, rim, s);
            Paint(parts.TailFur, glow, tinted, rim, s);
            float flash = FlashScale(flashElapsed, flashSeconds);
            if (flash > 0f) PlaceStars(s, s != null ? s.tailGlowFlashStars : 5, s != null ? s.tailGlowStarSize : 0.2f, i => flash);
            else if (breathing && s != null) PlaceStars(s, s.tailGlowTwinkleStars, s.tailGlowTwinkleSize, i => Twinkle(breathElapsed, i, s.tailGlowTwinkleStars, s.tailGlowTwinkleSeconds));
            else PlaceStars(s, 0, 0f, null);
        }

        // 조각의 재질 값 _BandShift를 재질의 값에서 amount만큼 밝은 쪽(작은 쪽)으로 민다. 조각에 이미 넣은 다른 값(_Tone)은 그대로 둔다.
        // 다 모인 꼬리(tinted)면 꼬리 빛 색과 빛 테두리 몫(rimShare)도 넣는다. 색은 sRGB 값 그대로 Vector로 넘긴다(셰이더가 털 팔레트와 같은 셈으로 바꾼다).
        void Paint(GameObject part, float amount, bool tinted, float rimShare, HairyBallSettings s)
        {
            if (part == null) return;
            var target = part.GetComponent<Renderer>();
            if (target == null || target.sharedMaterial == null || !target.sharedMaterial.HasProperty(BandShiftId)) return;
            if (block == null) block = new MaterialPropertyBlock();
            target.GetPropertyBlock(block);
            block.SetFloat(BandShiftId, target.sharedMaterial.GetFloat(BandShiftId) - amount);
            block.SetFloat(GlowOnId, tinted ? 1f : 0f);
            block.SetFloat(GlowRimId, tinted ? rimShare : 0f);
            if (tinted)
            {
                block.SetVector(GlowLightId, Raw(s.tailGlowLight));
                block.SetVector(GlowMidId, Raw(s.tailGlowMid));
                block.SetVector(GlowDeepId, Raw(s.tailGlowDeep));
                block.SetVector(GlowRimColorId, Raw(s.tailGlowRimColor));
            }
            target.SetPropertyBlock(block);
        }

        static Vector4 Raw(Color c) => new Vector4(c.r, c.g, c.b, 0f);

        // 나온 순간의 작은 별: 꼬리 뿌리에서 끝까지 고르게, 꼬리 양옆으로 번갈아 놓고 반짝임 몫만큼 키운다. 반짝임이 끝나면 숨긴다.
        // 다 모인 뒤 잡기 전까지는 같은 별(크기만 작게)이 별마다 때를 엇갈려 하나씩 반짝인다(scaleOf가 별마다 몫을 준다).
        void PlaceStars(HairyBallSettings s, int count, float starSize, System.Func<int, float> scaleOf)
        {
            Camera cam = pull != null ? pull.ViewCamera : Camera.main;
            bool show = scaleOf != null && count > 0 && cam != null && parts.TryGetTailLine(out Vector3 _, out Vector3 _, out Vector3 _);
            if (!show)
            {
                if (starRenderers != null)
                    foreach (SpriteRenderer r in starRenderers)
                        if (r != null) r.enabled = false;
                return;
            }
            BuildStars(count);
            parts.TryGetTailLine(out Vector3 root, out Vector3 middle, out Vector3 tip);
            float size = starSize * Mathf.Abs(parts.transform.lossyScale.x);
            float side = parts.TailThicknessWorld * 0.9f;
            Vector3 along = tip - root;
            Vector3 across = Vector3.Cross(cam.transform.forward, along.sqrMagnitude > 1e-8f ? along.normalized : cam.transform.up).normalized;
            for (int i = 0; i < stars.Length; i++)
            {
                float t = stars.Length == 1 ? 0.6f : 0.25f + 0.75f * i / (stars.Length - 1);
                Vector3 onLine = t < 0.5f ? Vector3.Lerp(root, middle, t * 2f) : Vector3.Lerp(middle, tip, (t - 0.5f) * 2f);
                Vector3 at = onLine + across * (i % 2 == 0 ? side : -side);
                // 별마다 크기를 조금 달리해 고르게 찍힌 무늬로 보이지 않게 한다.
                float own = i % 3 == 0 ? 1f : i % 3 == 1 ? 0.75f : 0.6f;
                stars[i].position = at;
                stars[i].rotation = cam.transform.rotation;
                float scale = scaleOf(i);
                stars[i].localScale = Vector3.one * Mathf.Max(size * own * scale, 1e-4f);
                starRenderers[i].enabled = scale > 0f;
            }
        }

        void BuildStars(int count)
        {
            if (stars != null && stars.Length == count) return;
            if (stars != null)
                foreach (Transform star in stars)
                    if (star != null) Destroy(star.gameObject);
            if (starSprite == null) starSprite = MakeStarSprite(out starTexture);
            stars = new Transform[count];
            starRenderers = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(StarName);
                go.layer = gameObject.layer;
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = starSprite;
                r.sortingOrder = 10;
                r.enabled = false;
                stars[i] = go.transform;
                starRenderers[i] = r;
            }
        }

        // 7x7 칸의 십자 별(가운데가 밝고 팔 끝이 옅다). 한 변이 월드 길이 1이 되게 픽셀 단위를 잡는다.
        static Sprite MakeStarSprite(out Texture2D texture)
        {
            const int n = 7;
            texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = StarName };
            var pixels = new Color32[n * n];
            var core = new Color32(255, 255, 250, 255);
            var arm = new Color32(255, 247, 214, 255);
            var tipColor = new Color32(255, 240, 200, 150);
            for (int i = 0; i < n; i++)
            {
                int d = Mathf.Abs(i - n / 2);
                Color32 c = d == 0 ? core : d == 3 ? tipColor : arm;
                pixels[(n / 2) * n + i] = c;
                pixels[i * n + n / 2] = c;
            }
            pixels[(n / 2 - 1) * n + n / 2 - 1] = arm;
            pixels[(n / 2 - 1) * n + n / 2 + 1] = arm;
            pixels[(n / 2 + 1) * n + n / 2 - 1] = arm;
            pixels[(n / 2 + 1) * n + n / 2 + 1] = arm;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
    }
}
