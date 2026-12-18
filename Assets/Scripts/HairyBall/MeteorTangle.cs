// 별똥별. 처음 빗은 뒤부터 meteorIntervalSeconds마다 공 겉의 랜덤한 한 곳(보이는 면이든 뒤쪽이든)으로 pixelfx 하나가 화면 밖에서 meteorFlightSeconds 동안 날아와 닿는다.
// 닿는 순간 그 자리에 터지는 pixelfx가 한 번 나고, 둘레(meteorRadius) 털이 흐트러져(meteorStrength) 다시 뭉치고, 그 자리 털이 잠깐 부풀었다 가라앉는다(HairRenderer.Bump).
// 털이 흐트러지면 진행률은 꼬리 목표(HairyBallGoal)가 여느 때처럼 다시 세어 내려간다. 느낌표 규칙은 그대로다. 정리가 끝나면(IsCleared) 더 띄우지 않고 날던 것도 거둔다.
// 언제, 어디에, 어떻게 흐트러지는가의 셈은 MeteorTangleLogic(순수 함수)에 있다. 값은 HairyBallSettings의 meteor 칸들이다.
// 효과는 빗질 스파크(CombSpark)와 같은 길로 띄운다: 공 앞의 월드에 카메라를 보는 스프라이트(PixelFxPlayer)라 픽셀 처리 앞에 그려지고, 공 뒤로 가면 공에 가려진다.
// 씬 파일은 고치지 않는다. MeteorTangleWatch가 빗(HairyBallBrush)이 있는 씬에서 meteorEnabled가 켜져 있으면 붙인다.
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
        // 닿는 자리를 공 겉보다 이만큼(공 반지름 배) 바깥에 두어 효과가 털에 묻히지 않게 한다.
        const float ImpactLift = 1.1f;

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
        PixelFxPlayer head;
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
            HairyBallSettings settings = brush.Settings;
            target = direction.normalized;
            flying = true;
            flightTime = 0f;

            // 날아오기 시작하는 곳: 닿을 자리에서 화면 위쪽으로 화면 높이만큼, 옆으로 그 0.6배. 닿을 자리가 화면 어디든 화면 밖이다.
            Camera cam = CombCursor.ViewCamera(brush);
            Vector3 end = ImpactWorld();
            if (cam != null)
            {
                Transform view = cam.transform;
                float depth = Mathf.Max(Vector3.Dot(end - view.position, view.forward), cam.nearClipPlane + 0.01f);
                float height = cam.orthographic ? cam.orthographicSize * 2f : 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float side = rng != null && rng.NextDouble() < 0.5 ? -1f : 1f;
                startOffset = view.up * height + view.right * (side * height * 0.6f);
            }
            else startOffset = Vector3.up * 5f;

            if (settings.meteorEffect != null)
            {
                if (head == null) head = NewPlayer("Meteor", PixelFxPlayer.LoopMode.Loop);
                Show(head, settings.meteorEffect, settings.meteorSize);
                PlaceHead(0f);
            }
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
                    Hide(head);
                }
                else
                {
                    flightTime += Time.deltaTime;
                    float k = flightTime / Mathf.Max(settings.meteorFlightSeconds, 0.05f);
                    if (k >= 1f) Land(settings);
                    else PlaceHead(k);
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
                else if (hair != null) hair.Bump(bumpCenter, settings.meteorRadius, settings.meteorBumpHeight * MeteorTangleLogic.BumpCurve(k));
            }
        }

        // 닿았다: 터지는 효과, 둘레 털 흐트러뜨리기, 뽈록 시작.
        void Land(HairyBallSettings settings)
        {
            flying = false;
            Hide(head);
            Fallen++;

            if (settings.meteorBoomEffect != null)
            {
                if (boom == null) boom = NewPlayer("Meteor Boom", PixelFxPlayer.LoopMode.Once);
                Show(boom, settings.meteorBoomEffect, settings.meteorBoomSize);
                Camera cam = CombCursor.ViewCamera(brush);
                boom.transform.position = ImpactWorld();
                if (cam != null) boom.transform.rotation = cam.transform.rotation;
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

            bumpCenter = target;
            bumpTime = 0f;
        }

        // 닿을 자리의 월드 좌표. 공이 돌면 따라 돈다.
        Vector3 ImpactWorld()
        {
            Vector3 center = CombCursor.BallCenter(brush);
            return center + (CombCursor.BallWorldPoint(brush, target) - center) * ImpactLift;
        }

        // 날아오는 것을 길의 k(0 시작 ~ 1 닿음) 자리에 놓고, 그림의 앞(+x)을 온 쪽으로 돌려 빛줄기가 뒤로 끌리게 한다.
        void PlaceHead(float k)
        {
            if (head == null) return;
            Vector3 end = ImpactWorld();
            Transform t = head.transform;
            t.position = Vector3.Lerp(end + startOffset, end, Mathf.Clamp01(k));
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam == null) return;
            Transform view = cam.transform;
            Vector3 back = view.InverseTransformDirection(startOffset);
            t.rotation = view.rotation * Quaternion.Euler(0f, 0f, Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg);
        }

        // 빗질 스파크(CombSpark.FreePlayer)와 같은 길로 재생기를 만든다.
        PixelFxPlayer NewPlayer(string name, PixelFxPlayer.LoopMode loop)
        {
            if (root == null)
            {
                var rootGo = new GameObject("Meteors (HairyBall)");
                if (brush.gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(rootGo, brush.gameObject.scene);
                root = rootGo.transform;
            }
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

        static void Hide(PixelFxPlayer player)
        {
            if (player == null) return;
            player.Stop();
            player.GetComponent<SpriteRenderer>().enabled = false;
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
