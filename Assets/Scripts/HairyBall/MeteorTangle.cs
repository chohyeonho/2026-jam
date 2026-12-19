// 별똥별. 처음 빗은 뒤부터 meteorIntervalSeconds마다 공 겉의 랜덤한 한 곳(보이는 면이든 뒤쪽이든)으로 흰 반짝이 하나가 화면 밖에서 meteorFlightSeconds 동안 날아와 닿는다.
// 보이는 것은 모두 코드로 그린 픽셀 그림이다(받은 그림을 쓰지 않는다): 흰 십자 반짝이(11x11칸, 여섯 프레임으로 깜박인다)가 머리이고 뒤로 작은 가루가 따라온다. 칸마다 짙은 보라 한 픽셀 테두리가 있어 밝은 털 위에서도 읽힌다.
// 닿는 순간 닿은 자리에서 '팡' 하고 터진다: 가운데에 흰 동그란 퐁 하나가 meteorPopFlashSeconds 동안 커졌다 꺼지고, 작은 별과 반짝이 조각 meteorPopStars개(흰색, 아주 연한 노랑, 연한 분홍)가 고리 안쪽으로 톡 튀어(처음에 빠르고 곧 느려진다) meteorPopSeconds 안에 작아지며 스러진다.
// 같은 순간 털 끝 높이에 이어진 흰 픽셀 띠 고리(마디 meteorRingDots개, 굵기 두 칸)가 닿은 자리에서 meteorRingSeconds 동안 meteorRingRadius(뭉치는 반지름을 넘지 않는다)까지 커지며 옅어져 사라진다. 화면 흔들림과 화면 번쩍임은 없다.
// 닿으면 둘레(meteorRadius) 털이 흐트러져(meteorStrength) 다시 뭉치고, 같은 순간 그 자리 털 뭉치가 톡 솟았다 내려앉고 한 번 더 작게 튀었다 앉는다(HairRenderer.Bump, MeteorTangleLogic.HopCurve). 보이는 움직임만이다.
// 뭉친 자리의 털은 빗어 풀기 전까지 엉킨 결(소용돌이로 돌고 엇갈리며 다발 둘에 하나가 삐죽 서고 한 띠 어두운 결)로 그려져 둘레의 가지런한 털과 다르게 보인다(HairRenderer.SetTangles). 그리는 법만 바꾸고 진행률 셈에는 들지 않는다.
// 털이 흐트러지면 진행률은 꼬리 목표(HairyBallGoal)가 여느 때처럼 다시 세어 내려간다. 느낌표 규칙은 그대로다. 정리가 끝나면(IsCleared) 더 띄우지 않고 날던 것도 거둔다.
// 언제, 어디에, 어떻게 흐트러지는가의 셈은 MeteorTangleLogic(순수 함수)에 있다. 값은 HairyBallSettings의 meteor 칸들이다.
// 그림은 공 앞의 월드에 카메라를 보는 스프라이트라 픽셀 처리 앞에 그려지고, 공 뒤로 가면 공에 가려진다.
// 닿는 자리는 공 겉의 그 점이 화면에 보이는 바로 그 자리다(깊이만 카메라 쪽으로 당긴다). 터지는 것은 공 전체보다 카메라 쪽에 두어 털에 묻히지 않고, 프레임마다 그 점을 다시 찾아 놓으므로 공이 돌면 같이 돈다.
// 씬 파일은 고치지 않는다. MeteorTangleWatch가 빗(HairyBallBrush)이 있는 씬에서 meteorEnabled가 켜져 있으면 붙인다.
using BeforeJam.Core;
using BeforeJam.HairyBall.Comb;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // 털(HairRenderer.LateUpdate)이 이번 프레임의 털을 그린 뒤에 뽈록을 얹는다
    public class MeteorTangle : MonoBehaviour
    {
        const int SortingOrder = 100;
        // 날아오는 반짝이와 닿는 별을 두는 깊이: 공 중심에서 카메라 쪽으로 공 반지름의 이만큼. 공 겉(1)과 털, 뽈록보다 앞이다.
        const float PopLift = 1.5f;
        // 반짝이 그림 한 변의 흰 칸 수와 팔 길이의 끝(가운데에서 잰 칸 수). 그림은 테두리 한 칸씩을 더해 13x13이다.
        const int Texels = 11;
        const int MaxArm = 5;
        // 머리가 깜박이는 빠르기(초당 프레임)와 여섯 프레임의 팔 길이.
        const float TwinkleRate = 12f;
        // 가장 작은 프레임도 팔 4칸이라 어느 순간에 보아도 네 갈래가 또렷이 읽힌다.
        static readonly int[] HeadArms = { 5, 5, 4, 5, 5, 4 };
        // 닿을 때 둘레로 튀는 작은 별과 조각의 크기(공 반지름의 몫). 날아오는 반짝이의 크기(meteorSparkleSize)를 키워도 튀는 것은 그대로 둔다.
        const float PopSmallSize = 0.31f;
        // 흰 고리 띠를 두는 높이: 공 겉(1)에서 털결 가닥이 나갈 수 있는 높이(HairRenderer.MaxHeight 0.05)만큼 바깥, 곧 털 끝이다.
        const float RingHeight = 0.05f;
        // 띠는 털 끝 자리와 같은 화면 자리에 두되, 깊이는 날아오는 반짝이와 같은 PopLift 깊이(공 전체와 솟은 털 뭉치보다 카메라 쪽)에 둔다.
        // 털 끝에서 조금만 당기면, 닿은 자리가 정면에서 비껴 있을 때 카메라 선에서 먼 쪽 반 둘레가 닿은 자리에서 솟은 털 뭉치 뒤에 묻혀 안 보였다.
        // 띠 굵기(픽셀 처리의 칸). 칸 평균을 내는 픽셀 처리에서도 띠를 가로지르는 칸 하나는 꼭 흰 띠로만 찬다. 두 칸을 넘기지 않는다.
        const float RingCells = 2f;
        // 픽셀 처리(HairyBallPixel.mat의 _GridWidth)가 화면 가로를 나누는 칸 수. 띠 굵기를 칸으로 맞추는 데 쓴다.
        const float RingGridWidth = 240f;
        // 가운데 동그란 퐁의 두 프레임 반지름(칸). 작은 것이 먼저, 큰 것이 다음이다.
        static readonly int[] PuffRadii = { 2, 4 };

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
        float popTime = -1f;
        float ringTime = -1f;
        Transform ring;
        SpriteRenderer[] ringDots;
        Transform root;
        Transform meteor;
        SpriteRenderer head;
        SpriteRenderer[] dust;
        Transform pop;
        SpriteRenderer popPuff;
        SpriteRenderer[] popSmall;
        Sprite[] stars; // 팔 길이 0(점 하나)부터 MaxArm까지
        Sprite[] puffs; // 가운데 동그란 퐁의 두 프레임
        Sprite ringBand; // 흰 고리 띠의 한 마디: 한 칸짜리 흰 그림을 마디 길이와 띠 굵기로 늘인다
        Color bakedFill;
        Color bakedOutline;
        int lookFrame = -1000;

        // 별똥별로 뭉친 자리마다 그때 흐트러뜨린 털(장의 정점 번호)과 흐트러진 벡터를 적어 둔다. 장이 바뀔 때마다 그 털 가운데
        // 아직 그 벡터에서 meteorTangleCombedDegrees 안에 있는 몫(아직 엉킨 몫)을 세어 털 그림(HairRenderer.SetTangles)에 준다.
        // 그리는 법만 바꾸는 데 쓰고 장의 벡터나 진행률(HairyBallGoal)에는 넣지 않는다. 다 풀리면(몫이 TangleGone 아래) 지운다.
        const int MaxTangles = 6;
        const float TangleGone = 0.2f;
        class TangleMark
        {
            public Vector3 center;
            public int[] indices;
            public Vector3[] vectors;
        }
        readonly System.Collections.Generic.List<TangleMark> tangleMarks = new System.Collections.Generic.List<TangleMark>();
        readonly System.Collections.Generic.List<Vector4> tangleDraw = new System.Collections.Generic.List<Vector4>();
        SphereField watchedField;

        /// <summary>별똥별로 뭉쳐 아직 빗어 풀지 않은 자리 수. 확인용이다.</summary>
        public int TangledSpots => tangleMarks.Count;

        /// <summary>지금 별똥별이 날아오는 중인지.</summary>
        public bool IsFlying => flying;
        /// <summary>지금 닿은 자리의 털이 부풀어 있는 중인지.</summary>
        public bool IsBumping => bumpTime >= 0f;
        /// <summary>지금 닿은 자리에 별이 떠 있는 중인지.</summary>
        public bool IsPopping => popTime >= 0f;
        /// <summary>지금 닿은 자리에 흰 고리가 커지고 있는 중인지.</summary>
        public bool IsRinging => ringTime >= 0f;
        /// <summary>지금까지 닿은 별똥별 수. 확인용이다.</summary>
        public int Fallen { get; private set; }
        /// <summary>이 판에 들어올 때 읽은 진 횟수(숨은 완화). 확인용이다.</summary>
        public int EasingLosses => easingLosses;
        int easingLosses;
        /// <summary>마지막으로 겨눈 자리(공의 로컬 좌표, 단위 벡터).</summary>
        public Vector3 Target => target;

        public void Init(HairyBallBrush brush)
        {
            this.brush = brush;
            goal = brush != null ? brush.GetComponent<HairyBallGoal>() : null;
            field = brush != null ? brush.GetComponent<SphereField>() : null;
            hair = brush != null ? brush.GetComponent<HairRenderer>() : null;
            sinceLast = 0f;
            // 숨은 완화: 이 판에 들어올 때까지 진 횟수(MeteorEasing). 간격의 하한과 상한에 곱할 배수를 정한다.
            easingLosses = MeteorEasing.Losses;
            flying = false;
            bumpTime = -1f;
            popTime = -1f;
            ringTime = -1f;
        }

        /// <summary>랜덤의 씨앗을 준다. 같은 씨앗이면 같은 차례로 같은 자리에 떨어진다. 주지 않으면 설정의 meteorSeed(0이면 판마다 다른 씨앗)를 쓴다.</summary>
        public void Reseed(int seed)
        {
            rng = new System.Random(seed);
        }

        void OnDestroy()
        {
            if (watchedField != null) watchedField.Changed -= OnFieldChanged;
            watchedField = null;
            if (root != null) Destroy(root.gameObject);
            DropStars();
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
            // 바탕 간격(하한과 상한이 같다)에 진 횟수의 배수만 곱한다. 0번 졌으면 바탕 간격 그대로다.
            MeteorEasing.Bounds(settings, easingLosses, out float intervalLow, out float intervalHigh);
            float interval = Mathf.Lerp(intervalLow, intervalHigh, 0.5f);
            bool fire = MeteorTangleLogic.Step(ref sinceLast, Time.deltaTime, interval, settings.meteorEnabled, brush.FieldChanges > 0, cleared);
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
            HairyBallSettings settings = brush.Settings;
            target = direction.normalized;
            flying = true;
            flightTime = 0f;

            // 날아오기 시작하는 곳: 닿을 자리에서 화면 위 가장자리 바로 밖까지 올라간 높이, 옆으로 그 0.6배. 그래서 나는 동안 거의 내내 화면 안에 보인다.
            Camera cam = CombCursor.ViewCamera(brush);
            Vector3 end = PopWorld(target, out float shrink);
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

            EnsureMeteor(settings);
            meteor.gameObject.SetActive(true);
            PlaceMeteor(0f, settings);

            MeteorSoundSettings sound = MeteorSoundSettings.Current;
            SoundManager.PlaySfx(sound.FlyClip, sound.FlyVolume);
        }

        void LateUpdate()
        {
            if (brush == null) return;
            HairyBallSettings settings = brush.Settings;
            if (settings == null) return;

            if (popTime >= 0f)
            {
                popTime += Time.deltaTime;
                if (popTime >= Mathf.Max(settings.meteorPopSeconds, 0.05f))
                {
                    popTime = -1f;
                    if (pop != null) pop.gameObject.SetActive(false);
                }
                else PlacePop(settings);
            }

            if (ringTime >= 0f)
            {
                ringTime += Time.deltaTime;
                if (ringTime >= Mathf.Max(settings.meteorRingSeconds, 0.05f))
                {
                    ringTime = -1f;
                    if (ring != null) ring.gameObject.SetActive(false);
                }
                else PlaceRing(settings);
            }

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
                    else PlaceMeteor(k, settings);
                }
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
                else if (hair != null) hair.Bump(bumpCenter, settings.meteorBumpRadius > 0f ? Mathf.Min(settings.meteorBumpRadius, settings.meteorRadius) : settings.meteorRadius, settings.meteorBumpHeight * MeteorTangleLogic.HopCurve(k)); // 털 뭉치는 뭉치는 둘레보다 좁게, 닿은 자리 둘레에서만 톡 솟았다 한 번 더 작게 튄다
            }
        }

        // 닿았다: 팡, 둘레 털 흐트러뜨리기, 뽈록 시작.
        void Land(HairyBallSettings settings)
        {
            flying = false;
            HideMeteor();
            Fallen++;
            bumpCenter = target;

            MeteorSoundSettings sound = MeteorSoundSettings.Current;
            SoundManager.PlaySfx(sound.LandClip, sound.LandVolume);

            EnsurePop(settings);
            pop.gameObject.SetActive(true);
            popTime = 0f;
            PlacePop(settings);

            EnsureRing(settings);
            ring.gameObject.SetActive(true);
            ringTime = 0f;
            PlaceRing(settings);

            if (field != null && field.IsReady)
            {
                float mean = field.MeanLength();
                if (mean < 1e-4f) mean = 1f;
                var vertices = field.Vertices;
                var vectors = field.Vectors;
                bool any = false;
                var touched = new System.Collections.Generic.List<int>();
                var touchedVectors = new System.Collections.Generic.List<Vector3>();
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector3 v = MeteorTangleLogic.Scrambled(vertices[i], vectors[i], target, settings.meteorRadius, settings.meteorStrength, mean, out bool changed);
                    if (!changed) continue;
                    field.SetVector(i, v);
                    touched.Add(i);
                    touchedVectors.Add(v);
                    any = true;
                }
                if (any) AddTangle(target, touched, touchedVectors);
                if (any) field.NotifyChanged();
            }

            bumpTime = 0f;
        }

        // 뭉친 자리 하나를 적고 장을 지켜본다. 자리가 MaxTangles를 넘으면 가장 오래된 것을 지운다.
        void AddTangle(Vector3 center, System.Collections.Generic.List<int> indices, System.Collections.Generic.List<Vector3> vectors)
        {
            if (watchedField != field)
            {
                if (watchedField != null) watchedField.Changed -= OnFieldChanged;
                watchedField = field;
                if (watchedField != null) watchedField.Changed += OnFieldChanged;
            }
            if (tangleMarks.Count >= MaxTangles) tangleMarks.RemoveAt(0);
            tangleMarks.Add(new TangleMark { center = center.normalized, indices = indices.ToArray(), vectors = vectors.ToArray() });
            RefreshTangles();
        }

        void OnFieldChanged() => RefreshTangles();

        // 뭉친 자리마다 아직 엉킨 몫을 세어 털 그림에 준다. 그리는 데만 쓴다.
        void RefreshTangles()
        {
            if (field == null || brush == null || brush.Settings == null) return;
            float combed = brush.Settings.meteorTangleCombedDegrees;
            var vectors = field.Vectors;
            tangleDraw.Clear();
            for (int t = tangleMarks.Count - 1; t >= 0; t--)
            {
                TangleMark mark = tangleMarks[t];
                int still = 0, counted = 0;
                for (int k = 0; k < mark.indices.Length; k++)
                {
                    int i = mark.indices[k];
                    if (i < 0 || i >= vectors.Count) continue;
                    counted++;
                    if (Vector3.Angle(vectors[i], mark.vectors[k]) <= combed) still++;
                }
                float left = counted > 0 ? (float)still / counted : 0f;
                if (left < TangleGone)
                {
                    tangleMarks.RemoveAt(t);
                    continue;
                }
                // 엉킨 몫이 TangleGone에서 1로 오를 때 그림의 세기가 0에서 1로 부드럽게 오른다.
                float draw = Mathf.SmoothStep(0f, 1f, (left - TangleGone) / (1f - TangleGone));
                tangleDraw.Add(new Vector4(mark.center.x, mark.center.y, mark.center.z, draw));
            }
            if (hair != null) hair.SetTangles(tangleDraw);
        }

        // 공의 로컬 방향 direction 자리가 닿는 곳의 월드 좌표. 공이 돌면 따라 돈다.
        // 카메라에서 보이는 면이면 화면에서 그 점과 똑같은 자리에, 깊이만 카메라 쪽으로 당겨 놓는다. 안 보이는 면이면 그 점 그대로라 공에 가려진다.
        // 날아오는 반짝이가 닿는 곳이자 닿는 별을 놓는 곳. 보이는 면이면 화면에서 닿은 자리 그대로이고, 깊이는 공 전체보다 카메라 쪽(공 중심에서 반지름의 PopLift배 앞)이라 공이나 털에 묻히지 않는다.
        // 가까워진 만큼 커 보이지 않게 크기에 곱할 몫(shrink)을 함께 준다. 안 보이는 면이면 그 점 그대로라 공에 가려진다.
        Vector3 PopWorld(Vector3 direction, out float shrink)
        {
            shrink = 1f;
            Vector3 center = CombCursor.BallCenter(brush);
            Vector3 point = CombCursor.BallWorldPoint(brush, direction);
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam == null) return point;
            if (Vector3.Dot(point - center, cam.transform.position - center) <= 0f) return point;
            Vector3 screen = cam.WorldToScreenPoint(point);
            float centerDepth = cam.WorldToScreenPoint(center).z;
            float depth = Mathf.Max(centerDepth - CombCursor.BallWorldRadius(brush) * PopLift, cam.nearClipPlane + 0.01f);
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

        void DropStars()
        {
            DropSprites(stars);
            DropSprites(puffs);
            DropSprites(ringBand != null ? new[] { ringBand } : null);
            stars = null;
            puffs = null;
            ringBand = null;
        }

        static void DropSprites(Sprite[] sprites)
        {
            if (sprites == null) return;
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                Texture2D tex = sprites[i].texture;
                Destroy(sprites[i]);
                if (tex != null) Destroy(tex);
            }
        }

        // 반짝이 그림들을 설정의 색으로 만든다. 색이 바뀌면 다시 만든다.
        void EnsureStars(HairyBallSettings settings)
        {
            if (stars != null && stars[0] != null && puffs != null && ringBand != null && bakedFill == settings.meteorSparkleColor && bakedOutline == settings.meteorOutlineColor) return;
            DropStars();
            bakedFill = settings.meteorSparkleColor;
            bakedOutline = settings.meteorOutlineColor;
            stars = new Sprite[MaxArm + 1];
            for (int arm = 0; arm <= MaxArm; arm++) stars[arm] = BuildStar(arm, bakedFill, bakedOutline);
            puffs = new Sprite[PuffRadii.Length];
            for (int i = 0; i < puffs.Length; i++) puffs[i] = BuildPuff(PuffRadii[i], bakedFill, bakedOutline);
            ringBand = BuildBand(bakedFill);
        }

        /// <summary>흰 고리 띠의 한 마디 그림: 한 칸짜리 꽉 찬 fill 색 그림이다(한 변이 1). 필터는 Point다.</summary>
        public static Sprite BuildBand(Color fill)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "MeteorRingBand",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixels32(new[] { (Color32)fill });
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = tex.name;
            return sprite;
        }

        /// <summary>네 갈래 반짝이 한 칸을 그린다: 가운데에서 위아래와 양옆으로 arm칸씩 뻗은 십자에 가운데가 도톰한 마름모(반지름 arm/2칸), 그 둘레 한 칸의 테두리. 나머지는 투명하고 필터는 Point다. arm이 0이면 점 하나다.</summary>
        public static Sprite BuildStar(int arm, Color fill, Color outline)
        {
            return Build(arm, fill, outline, false);
        }

        /// <summary>동그란 퐁 한 칸을 그린다: 반지름 radius칸의 꽉 찬 동그라미와 그 둘레 한 칸의 테두리. 반짝이와 같은 13x13 그림이다.</summary>
        public static Sprite BuildPuff(int radius, Color fill, Color outline)
        {
            return Build(radius, fill, outline, true);
        }

        static Sprite Build(int arm, Color fill, Color outline, bool round)
        {
            int side = Texels + 2;
            int c = side / 2;
            arm = Mathf.Clamp(arm, 0, MaxArm);
            var tex = new Texture2D(side, side, TextureFormat.RGBA32, false)
            {
                name = (round ? "MeteorPuff" : "MeteorStar") + arm,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var on = new bool[side * side];
            for (int y = 0; y < side; y++)
            {
                for (int x = 0; x < side; x++)
                {
                    int dx = Mathf.Abs(x - c), dy = Mathf.Abs(y - c);
                    on[y * side + x] = round
                        ? dx * dx + dy * dy <= arm * arm + arm
                        : (dx == 0 && dy <= arm) || (dy == 0 && dx <= arm) || dx + dy <= arm / 2;
                }
            }
            var pixels = new Color32[side * side];
            Color32 fill32 = fill;
            Color32 outline32 = outline;
            var clear = new Color32(outline32.r, outline32.g, outline32.b, 0);
            for (int y = 0; y < side; y++)
            {
                for (int x = 0; x < side; x++)
                {
                    int i = y * side + x;
                    if (on[i]) { pixels[i] = fill32; continue; }
                    bool near = (x > 0 && on[i - 1]) || (x < side - 1 && on[i + 1]) || (y > 0 && on[i - side]) || (y < side - 1 && on[i + side]);
                    pixels[i] = near ? outline32 : clear;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, side, side), new Vector2(0.5f, 0.5f), Texels);
            sprite.name = tex.name;
            return sprite;
        }

        SpriteRenderer NewPiece(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.layer = brush.gameObject.layer;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            return renderer;
        }

        // 날아오는 것: 머리 반짝이 하나와 뒤따르는 가루들.
        void EnsureMeteor(HairyBallSettings settings)
        {
            EnsureStars(settings);
            int count = Mathf.Clamp(settings.meteorDustCount, 0, 24);
            if (meteor != null && dust != null && dust.Length == count) return;
            EnsureRoot();
            if (meteor != null) Destroy(meteor.gameObject);
            var go = new GameObject("Meteor");
            go.transform.SetParent(root, false);
            meteor = go.transform;
            head = NewPiece(meteor, "Sparkle", SortingOrder + 1);
            dust = new SpriteRenderer[count];
            for (int i = 0; i < count; i++) dust[i] = NewPiece(meteor, "Dust", SortingOrder);
        }

        // 닿는 것: 가운데 동그란 퐁 하나와 바깥으로 튀는 작은 별, 조각들.
        void EnsurePop(HairyBallSettings settings)
        {
            EnsureStars(settings);
            int count = Mathf.Clamp(settings.meteorPopStars, 0, 12);
            if (pop != null && popSmall != null && popSmall.Length == count) return;
            EnsureRoot();
            if (pop != null) Destroy(pop.gameObject);
            var go = new GameObject("Meteor Pop");
            go.transform.SetParent(root, false);
            pop = go.transform;
            popPuff = NewPiece(pop, "Puff", SortingOrder + 3);
            popSmall = new SpriteRenderer[count];
            for (int i = 0; i < count; i++) popSmall[i] = NewPiece(pop, "Small Star", SortingOrder + 2);
        }

        // 흰 고리: 털 끝 높이에서 커지는 이어진 흰 픽셀 띠. 마디 meteorRingDots개를 이어 둥근 띠 하나로 그린다.
        void EnsureRing(HairyBallSettings settings)
        {
            EnsureStars(settings);
            int count = Mathf.Clamp(settings.meteorRingDots, 6, 64);
            if (ring != null && ringDots != null && ringDots.Length == count) return;
            EnsureRoot();
            if (ring != null) Destroy(ring.gameObject);
            var go = new GameObject("Meteor Ring");
            go.transform.SetParent(root, false);
            ring = go.transform;
            ringDots = new SpriteRenderer[count];
            for (int i = 0; i < count; i++) ringDots[i] = NewPiece(ring, "Ring Dot", SortingOrder + 1);
        }

        // 흰 고리를 그린다. 닿은 점(bumpCenter)에서 공 겉으로 잰 각거리 RingAngle의 둘레를 털 끝 높이(공 겉에서 RingHeight 바깥)에서 따라가며
        // 마디 meteorRingDots개를 이어 끊김 없는 흰 띠로 놓는다. 마디는 카메라를 보는 납작한 띠 조각이라 화면에서 굵기가 늘 RingCells칸이고,
        // 둘레는 공 겉을 따르므로 비스듬한 자리에서는 납작한 고리로 보인다. 마디는 털 끝 자리의 화면 자리 그대로 PopLift 깊이에 두어 솟은 털 뭉치에 묻히지 않고,
        // 털 끝 자리가 카메라에서 공 뒤쪽을 보면 그 마디는 그리지 않는다(공 뒤로 넘어간 부분은 가려진다).
        // 끝 크기는 meteorRingRadius이되 뭉치는 반지름(meteorRadius)을 넘지 않는다. 커지는 동안 RingFade(1 - k^meteorRingFadePower)만큼 옅어지고, k가 meteorRingThinFrom을 넘으면 마디 둘에 하나를 빼어 픽셀로 성기게 스러진다.
        void PlaceRing(HairyBallSettings settings)
        {
            if (ring == null || ringDots == null || ringBand == null) return;
            float k = Mathf.Clamp01(ringTime / Mathf.Max(settings.meteorRingSeconds, 0.05f));
            float angle = MeteorTangleLogic.RingAngle(k, Mathf.Min(settings.meteorRingRadius, settings.meteorRadius));
            Vector3 c = bumpCenter.sqrMagnitude > 1e-12f ? bumpCenter.normalized : Vector3.up;
            Vector3 u = Vector3.Cross(c, Mathf.Abs(c.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 v = Vector3.Cross(c, u);
            float ballRadius = CombCursor.BallWorldRadius(brush);
            Vector3 center = CombCursor.BallCenter(brush);
            Camera cam = CombCursor.ViewCamera(brush);
            Quaternion facing = cam != null ? cam.transform.rotation : Quaternion.identity;
            Vector3 forward = facing * Vector3.forward;
            Vector3 eye = cam != null ? cam.transform.position : center;
            float front = cam != null ? Mathf.Max(Vector3.Dot(center - eye, forward) - ballRadius * PopLift, 1e-3f) : 0f;
            float width = Mathf.Max(RingCellWorld(cam, front, ballRadius) * RingCells, 1e-4f);
            var color = new Color(1f, 1f, 1f, MeteorTangleLogic.RingFade(k, settings.meteorRingFadePower));
            float thinFrom = settings.meteorRingThinFrom;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            int n = ringDots.Length;
            Vector3 first = RingPoint(c, u, v, cos, sin, 0f, center, cam, forward, front, out bool firstSeen);
            Vector3 a = first;
            bool aSeen = firstSeen;
            for (int i = 0; i < n; i++)
            {
                bool bSeen = firstSeen;
                Vector3 b = first;
                if (i + 1 < n) b = RingPoint(c, u, v, cos, sin, (i + 1) / (float)n * Mathf.PI * 2f, center, cam, forward, front, out bSeen);
                SpriteRenderer piece = ringDots[i];
                Vector3 chord = b - a;
                Vector3 across = chord - forward * Vector3.Dot(chord, forward);
                float length = across.magnitude;
                piece.enabled = aSeen && bSeen && length > 1e-6f && (k < thinFrom || i % 2 == 0);
                piece.sprite = ringBand;
                piece.color = color;
                if (length > 1e-6f)
                {
                    Transform t = piece.transform;
                    t.position = (a + b) * 0.5f;
                    // 띠 조각의 가로(x)가 화면에서 마디를 따라가고 앞(z)이 카메라를 본다. 끝마다 굵기 반만큼 더 늘여 이음매가 비지 않는다.
                    t.rotation = Quaternion.LookRotation(forward, Vector3.Cross(forward, across / length));
                    t.localScale = new Vector3(length + width, width, 1f);
                }
                a = b;
                aSeen = bSeen;
            }
        }

        // 고리 둘레 phi 자리의 털 끝 점이 화면에 놓이는 자리를, 카메라에서 앞으로 front 깊이(PopLift 깊이)에 옮긴 월드 좌표.
        // 화면 자리는 털 끝 그대로이고 깊이만 공과 털 뭉치보다 앞이다. seen은 그 털 끝 자리가 카메라를 보는 면에 있는가다.
        Vector3 RingPoint(Vector3 c, Vector3 u, Vector3 v, float cos, float sin, float phi, Vector3 center, Camera cam, Vector3 forward, float front, out bool seen)
        {
            Vector3 dir = c * cos + (u * Mathf.Cos(phi) + v * Mathf.Sin(phi)) * sin;
            Vector3 surface = CombCursor.BallWorldPoint(brush, dir);
            Vector3 tip = center + (surface - center) * (1f + RingHeight);
            if (cam == null) { seen = true; return tip; }
            Vector3 eye = cam.transform.position;
            Vector3 toEye = cam.orthographic ? -forward : (eye - tip).normalized;
            seen = Vector3.Dot(surface - center, toEye) > 0f;
            float depth = Vector3.Dot(tip - eye, forward);
            if (cam.orthographic) return tip + forward * (front - depth);
            return eye + (tip - eye) * (front / Mathf.Max(depth, 1e-3f));
        }

        // 카메라에서 앞으로 depth 깊이에서 픽셀 처리의 한 칸이 월드로 얼마인가. 카메라가 없으면 공 반지름의 0.025(털결 높이 0.05가 두 칸쯤)로 본다.
        static float RingCellWorld(Camera cam, float depth, float ballRadius)
        {
            if (cam == null) return ballRadius * 0.025f;
            float height = cam.orthographic
                ? cam.orthographicSize * 2f
                : 2f * Mathf.Max(depth, 1e-3f) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return height * Mathf.Max(cam.aspect, 1e-3f) / RingGridWidth;
        }

        void HideMeteor()
        {
            if (meteor != null) meteor.gameObject.SetActive(false);
        }

        // 별똥별을 길의 k(0 시작 ~ 1 닿음) 자리에 놓는다. 머리 반짝이가 앞이고 가루가 온 쪽으로 줄지어 옅어진다.
        void PlaceMeteor(float k, HairyBallSettings settings)
        {
            if (meteor == null || head == null || stars == null) return;
            Vector3 end = PopWorld(target, out float shrink);
            Vector3 at = Vector3.Lerp(end + startOffset, end, Mathf.Clamp01(k));
            Vector3 back = startOffset.sqrMagnitude > 1e-12f ? startOffset.normalized : Vector3.up;
            // 날아오는 반짝이도 닿는 별과 같은 깊이(공 전체보다 카메라 쪽)에 둔다: 옆쪽에 떨어질 때 공 가운데의 털 뒤로 숨지 않는다.
            float unit = Mathf.Max(CombCursor.BallWorldRadius(brush) * shrink * settings.meteorSparkleSize, 1e-4f);
            Camera cam = CombCursor.ViewCamera(brush);
            Quaternion facing = cam != null ? cam.transform.rotation : Quaternion.identity;
            Vector3 across = Vector3.Cross(back, facing * Vector3.forward);
            across = across.sqrMagnitude > 1e-12f ? across.normalized : facing * Vector3.right;
            int tick = (int)(flightTime * TwinkleRate);

            head.sprite = stars[HeadArms[tick % HeadArms.Length]];
            Transform ht = head.transform;
            ht.position = at;
            ht.rotation = facing;
            ht.localScale = Vector3.one * unit;

            for (int i = 0; i < dust.Length; i++)
            {
                int n = i + 1;
                float f = n / (float)dust.Length;
                float sway = ((n * 37) % 7 - 3) / 3f * 0.16f;
                int arm = n <= 2 ? ((tick + n) % 2 == 0 ? 2 : 1) : ((tick + n) % 2 == 0 ? 1 : 0);
                dust[i].sprite = stars[arm];
                dust[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.5f, f));
                Transform t = dust[i].transform;
                t.position = at + back * (unit * (0.5f + n * 0.42f)) + across * (unit * sway);
                t.rotation = facing;
                t.localScale = Vector3.one * unit;
            }
        }

        // 팡을 그린다. 닿은 점(bumpCenter)을 프레임마다 다시 찾아 놓으므로 공이 돌면 같이 돈다.
        // 가운데 동그란 퐁은 meteorPopFlashSeconds 동안만 있다: 작은 동그라미로 떴다가 큰 동그라미가 되고 꺼진다.
        // 작은 별(짝수 번째)과 조각(홀수 번째)은 닿은 점에서 바깥으로 튄다: 처음에 빠르고 곧 느려지며, 옅어지지 않고 칸이 줄어 스러진다. 조각은 별보다 덜 나가고 먼저 꺼진다.
        void PlacePop(HairyBallSettings settings)
        {
            if (pop == null || popPuff == null || stars == null || puffs == null) return;
            float k = Mathf.Clamp01(popTime / Mathf.Max(settings.meteorPopSeconds, 0.05f));
            Vector3 at = PopWorld(bumpCenter, out float shrink);
            float radius = CombCursor.BallWorldRadius(brush) * shrink;
            Camera cam = CombCursor.ViewCamera(brush);
            Quaternion facing = cam != null ? cam.transform.rotation : Quaternion.identity;

            float flash = Mathf.Max(settings.meteorPopFlashSeconds, 0f);
            popPuff.enabled = popTime < flash;
            popPuff.sprite = puffs[popTime < flash * 0.4f ? 0 : 1];
            Transform st = popPuff.transform;
            st.position = at;
            st.rotation = facing;
            st.localScale = Vector3.one * Mathf.Max(radius * settings.meteorPopSize, 1e-4f);

            float rest = 1f - k;
            float outward = 1f - rest * rest * rest;
            for (int i = 0; i < popSmall.Length; i++)
            {
                bool star = i % 2 == 0;
                float angle = (i + 0.5f + ((i * 37) % 5 - 2) * 0.09f) / popSmall.Length * Mathf.PI * 2f;
                Vector3 dir = facing * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                float reach = star ? 1f : 0.72f + ((i * 53) % 4) * 0.06f;
                int arm = star ? (k < 0.45f ? 2 : k < 0.75f ? 1 : 0) : (k < 0.6f ? 1 : 0);
                popSmall[i].sprite = stars[arm];
                popSmall[i].color = i % 3 == 1 ? settings.meteorPopYellow : i % 3 == 2 ? settings.meteorPopPink : Color.white;
                popSmall[i].enabled = star || k < 0.85f;
                Transform t = popSmall[i].transform;
                t.position = at + dir * (radius * settings.meteorPopSpread * reach * Mathf.Lerp(0.15f, 1f, outward));
                t.rotation = facing;
                t.localScale = Vector3.one * Mathf.Max(radius * PopSmallSize, 1e-4f);
            }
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
