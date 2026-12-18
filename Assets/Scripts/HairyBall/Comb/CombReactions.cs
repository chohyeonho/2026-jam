// 빗의 작은 감정 반응. 파티클과 화면 흔들림은 쓰지 않는다.
// 느낌표: 영점 찾기가 다시 센 뒤 지수가 0이 아닌 털이 뾰족하게 솟는 지점이 새로 생기거나 20도 넘게 옮겨 갔으면, 공 앞쪽일 때 그 곁에 1초.
// 땀방울과 당황 얼굴: 지점 가까이(잡는 반경의 2.5배 안)서 빗질을 시작했는데 잡지 못했거나, 잡은 지점을 꼬리 목표 반경에 닿기 전에 놓쳤을 때 0.8초.
// 십자 반짝이와 웃는 얼굴: 정리가 끝났을 때(HairyBallGoal.Cleared) 지점 자리와 빗 둘레에 반짝이 4~5개를 1.2초, 그 뒤로 빗은 계속 웃는다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeforeJam.HairyBall.Comb
{
    public class CombReactions : MonoBehaviour
    {
        const float ExclamationSeconds = 1f;
        const float SweatSeconds = 0.8f;
        const float SparkleSeconds = 1.2f;
        const float MovedDegrees = 20f;
        const float NearFactor = 2.5f;
        const int MaxExclamations = 3;
        const float DefaultGrabRadius = 15f;
        const float DefaultGoalRadius = 20f;

        class Mark
        {
            public RectTransform rect;
            public Image image;
            public bool onBall;
            public Vector3 local;
            public Vector2 offset;
            public float start;
            public float until;
            public bool sparkle;
        }

        CombCursor comb;
        HairyBallBrush brush;
        ZeroFinder finder;
        HairyBallGoal goal;
        HairyBallSettings settings;
        RectTransform canvasRect;
        RectTransform sweatRect;
        Image sweatImage;
        float sweatStart;
        float sweatUntil = -1f;
        readonly List<Vector3> lastZeros = new List<Vector3>();
        readonly List<Mark> marks = new List<Mark>();
        bool wasGrabbing;
        Vector3 lastGrabbed;

        public int ExclamationsShown { get; private set; }
        public int SweatsShown { get; private set; }
        public int SparklesShown { get; private set; }
        public int ActiveMarks => marks.Count;
        public bool SweatVisible => sweatImage != null && sweatImage.enabled;

        public void Init(CombCursor comb, HairyBallBrush brush, RectTransform canvasRect)
        {
            this.comb = comb;
            this.brush = brush;
            this.canvasRect = canvasRect;
            finder = brush.GetComponent<ZeroFinder>();
            if (finder == null) finder = FindFirstObjectByType<ZeroFinder>();
            goal = brush.GetComponent<HairyBallGoal>();
            if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();
            HairyBallSettings[] all = Resources.FindObjectsOfTypeAll<HairyBallSettings>();
            settings = all.Length > 0 ? all[0] : null;
            if (finder != null)
            {
                finder.Found += OnFound;
                Remember(finder.Spikes);
            }
            if (goal != null) goal.Cleared += OnCleared;

            var go = new GameObject("Sweat", typeof(RectTransform), typeof(Image));
            sweatRect = (RectTransform)go.transform;
            // 빗과 함께 돌지 않게 빗이 아니라 캔버스에 붙이고, 화면 기준으로 똑바로 세운다.
            sweatRect.SetParent(canvasRect, false);
            sweatRect.anchorMin = Vector2.zero;
            sweatRect.anchorMax = Vector2.zero;
            sweatRect.pivot = new Vector2(0f, 1f);
            sweatImage = go.GetComponent<Image>();
            sweatImage.sprite = CombArt.Sweat;
            sweatImage.raycastTarget = false;
            sweatImage.enabled = false;
        }

        void OnDestroy()
        {
            if (finder != null) finder.Found -= OnFound;
            if (goal != null) goal.Cleared -= OnCleared;
        }

        float GrabRadius => settings != null && settings.grabRadius > 0f ? settings.grabRadius : DefaultGrabRadius;
        float GoalRadius => settings != null && settings.goalRadiusDegrees > 0f ? settings.goalRadiusDegrees : DefaultGoalRadius;
        Vector3 Tail => goal != null ? goal.TailDirection : HairyBallGoal.TailOf(settings);
        bool IsCleared => goal != null && goal.IsCleared;

        void OnFound()
        {
            if (finder == null) return;
            // 느낌표는 솟는 곳에만 띄운다. 털이 빙 돌기만 하는 지점은 빠진다.
            IReadOnlyList<Zero> zeros = finder.Spikes;
            if (!IsCleared)
            {
                int shown = 0;
                for (int i = 0; i < zeros.Count && shown < MaxExclamations; i++)
                {
                    if (zeros[i].index == 0) continue;
                    Vector3 z = zeros[i].position.normalized;
                    if (NearestAngle(lastZeros, z) <= MovedDegrees) continue;
                    if (ShowExclamation(z)) shown++;
                }
            }
            Remember(zeros);
        }

        void OnCleared()
        {
            if (comb != null) comb.SetHappy(true);
            ShowSparkle();
        }

        void Remember(IReadOnlyList<Zero> zeros)
        {
            lastZeros.Clear();
            for (int i = 0; i < zeros.Count; i++)
                if (zeros[i].index != 0) lastZeros.Add(zeros[i].position.normalized);
        }

        static float NearestAngle(List<Vector3> list, Vector3 at)
        {
            float best = 180f;
            for (int i = 0; i < list.Count; i++) best = Mathf.Min(best, Vector3.Angle(list[i], at));
            return best;
        }

        /// <summary>장의 로컬 단위 구 위 자리 local 곁에 느낌표를 1초 띄운다. 공 뒤쪽이거나 곁에 이미 떠 있으면 띄우지 않는다. 띄웠으면 true.</summary>
        public bool ShowExclamation(Vector3 local)
        {
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam == null || brush == null || local.sqrMagnitude < 1e-12f) return false;
            local = local.normalized;
            if (!CombCursor.FacesCamera(brush, CombCursor.BallWorldPoint(brush, local), cam)) return false;
            for (int i = 0; i < marks.Count; i++)
                if (!marks[i].sparkle && marks[i].onBall && Vector3.Angle(marks[i].local, local) < 25f) return false;
            float now = Time.unscaledTime;
            AddMark(CombArt.Exclamation, true, local, new Vector2(4f, 6f), now, now + ExclamationSeconds, false);
            ExclamationsShown++;
            return true;
        }

        /// <summary>당황한 빗에 땀방울을 0.8초 붙인다.</summary>
        public void ShowSweat()
        {
            sweatStart = Time.unscaledTime;
            sweatUntil = sweatStart + SweatSeconds;
            if (comb != null) comb.HoldFace(CombFace.Panic, SweatSeconds);
            SweatsShown++;
            UpdateSweat();
        }

        /// <summary>지점 자리(남은 지점, 없으면 꼬리 자리)와 빗 둘레에 십자 반짝이를 1.2초 띄우고 빗을 웃게 한다.</summary>
        public void ShowSparkle()
        {
            float now = Time.unscaledTime;
            if (comb != null) comb.HoldFace(CombFace.Happy, SparkleSeconds);
            int made = 0;
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam != null && brush != null)
            {
                var spots = new List<Vector3>();
                if (finder != null)
                {
                    IReadOnlyList<Zero> zeros = finder.Zeros;
                    for (int i = 0; i < zeros.Count; i++)
                        if (zeros[i].index != 0) spots.Add(zeros[i].position.normalized);
                }
                if (spots.Count == 0) spots.Add(Tail);
                for (int i = 0; i < spots.Count && made < 2; i++)
                {
                    if (!CombCursor.FacesCamera(brush, CombCursor.BallWorldPoint(brush, spots[i]), cam)) continue;
                    AddMark(CombArt.Sparkle, true, spots[i], Vector2.zero, now, now + SparkleSeconds, true);
                    made++;
                }
            }
            // 빗 둘레. 빗 픽셀 단위로 빗 기준점(빗살 한가운데)에서 화면 기준으로 떨어진 자리(빗과 함께 돌지 않는다), 조금씩 늦게 켜진다.
            Vector2[] around = { new Vector2(-16f, 8f), new Vector2(15f, 11f), new Vector2(17f, 0f), new Vector2(-4f, 14f) };
            for (int i = 0; i < around.Length && made < 5; i++, made++)
                AddMark(CombArt.Sparkle, false, Vector3.zero, around[i], now + 0.08f * (i + 1), now + SparkleSeconds, true);
            SparklesShown++;
        }

        void AddMark(Sprite sprite, bool onBall, Vector3 local, Vector2 offset, float start, float until, bool sparkle)
        {
            var go = new GameObject(sprite.name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvasRect, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.enabled = false;
            var mark = new Mark { rect = rect, image = image, onBall = onBall, local = local, offset = offset, start = start, until = until, sparkle = sparkle };
            marks.Add(mark);
            UpdateMark(mark, Time.unscaledTime);
        }

        void LateUpdate()
        {
            WatchStrokes();
            float now = Time.unscaledTime;
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                Mark m = marks[i];
                if (m.rect == null || now >= m.until)
                {
                    if (m.rect != null) Destroy(m.rect.gameObject);
                    marks.RemoveAt(i);
                    continue;
                }
                UpdateMark(m, now);
            }
            UpdateSweat();
        }

        // 빗질 시작과 놓침을 본다. HairyBallBrush는 Update에서 잡으니 LateUpdate에서 읽으면 이 프레임 값이다.
        void WatchStrokes()
        {
            if (brush == null) return;
            bool grabbing = brush.IsGrabbing;
            Mouse mouse = Mouse.current;
            if (!IsCleared && !grabbing && mouse != null && mouse.leftButton.wasPressedThisFrame
                && TryBallPoint(mouse.position.ReadValue(), out Vector3 at)
                && NearestAngle(lastZeros, at) < GrabRadius * NearFactor)
                ShowSweat();
            if (!IsCleared && wasGrabbing && !grabbing && Vector3.Angle(lastGrabbed, Tail) > GoalRadius)
                ShowSweat();
            wasGrabbing = grabbing;
            if (grabbing) lastGrabbed = brush.GrabbedZero;
        }

        bool TryBallPoint(Vector2 screen, out Vector3 local)
        {
            local = Vector3.zero;
            Camera cam = CombCursor.ViewCamera(brush);
            if (cam == null) return false;
            if (!Physics.Raycast(cam.ScreenPointToRay(screen), out RaycastHit hit, 100f)) return false;
            if (hit.collider.gameObject != brush.gameObject) return false;
            Vector3 p = brush.transform.InverseTransformPoint(hit.point);
            if (p.sqrMagnitude < 1e-12f) return false;
            local = p.normalized;
            return true;
        }

        void UpdateMark(Mark m, float now)
        {
            int scale = comb != null ? comb.PixelScale : 2;
            m.rect.sizeDelta = m.image.sprite.rect.size * scale;
            bool show = now >= m.start;
            Vector2 at;
            if (m.onBall)
            {
                Camera cam = CombCursor.ViewCamera(brush);
                if (cam == null || brush == null)
                {
                    m.image.enabled = false;
                    return;
                }
                Vector3 world = CombCursor.BallWorldPoint(brush, m.local);
                show &= CombCursor.FacesCamera(brush, world, cam);
                at = cam.WorldToScreenPoint(world);
            }
            else at = comb != null && comb.CombRect != null ? comb.CombRect.anchoredPosition : Vector2.zero;
            at += m.offset * scale;
            // 느낌표는 처음 0.1초 한 칸 위로 튀고, 반짝이는 끝 0.4초 동안 깜박인다.
            if (!m.sparkle && now - m.start < 0.1f) at.y += scale;
            if (m.sparkle && m.until - now < 0.4f) show &= Mathf.FloorToInt(now * 12f) % 2 == 0;
            m.rect.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
            m.image.enabled = show;
        }

        void UpdateSweat()
        {
            if (sweatImage == null) return;
            float now = Time.unscaledTime;
            bool show = now < sweatUntil;
            sweatImage.enabled = show;
            if (!show) return;
            int scale = comb != null ? comb.PixelScale : 2;
            sweatRect.sizeDelta = new Vector2(3f, 5f) * scale;
            // 빗 자리의 화면 오른쪽 위(빗이 어느 쪽으로 돌아도 닿지 않는 거리)에 떠서, 0.25초마다 한 칸씩 흘러내린다.
            int drip = Mathf.Min(2, Mathf.FloorToInt((now - sweatStart) / 0.25f));
            Vector2 combAt = comb != null && comb.CombRect != null ? comb.CombRect.anchoredPosition : Vector2.zero;
            Vector2 at = combAt + new Vector2(14f, 10f - drip) * scale;
            sweatRect.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
        }
    }
}
