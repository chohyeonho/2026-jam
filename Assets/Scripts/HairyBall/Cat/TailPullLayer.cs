// 꼬리 당기기. 정리가 끝난 뒤(HairyBallGoal.IsCleared) 왼쪽 끌기는 빗기가 아니라 꼬리 당기기다:
// 화면에 보이는 꼬리 둘레를 왼쪽 단추로 잡고 끌면 꼬리 끝이 포인터를 따라오고(뿌리는 공에 붙은 채 BallCatParts.TailPullTipLocal까지 휘어 이어진다), 꼬리 가운데에서 문턱만큼 떨어진 곳까지 끌면(방향은 보지 않는다) 뽑혀 미니게임이 끝난다(HairyBallGoal.FinishAfterPull).
// 꼬리는 뽑혀 나가지 않는다: 충분히 당긴 그 순간 꼬리 끝이 그 자리에 멈추고(그 뒤로 마우스를 움직여도 그대로다), 단추를 놓는 순간 놓은 고무줄처럼 퉁 하고 제자리로 돌아가며 그때 클리어가 이어진다(터짐, 차원문이 열리는 방아쇠 PulledOut, 끝내기). 아래에서 '뽑힘', IsOut, PulledOut 은 이 '충분히 당김'을 뜻한다. 덜 당기고 놓으면 같은 탄성으로 약하게 되돌아가고 클리어되지 않는다. 꼬리가 공 뒤에 가려 있으면 잡히지 않으니, 오른쪽 끌기로 공을 돌려 꼬리를 찾는다(돌리기는 그대로다).
// 정리가 끝난 뒤에는 빗질 입력을 막는다(HairyBallBrush.InputBlocked, TailPullLogic.BlocksComb). 꼬리가 아닌 곳을 왼쪽으로 끌면 아무 일도 없다.
// 꼬리를 잡을 수 있음은 꼬리에서 되풀이해 나오는 픽셀 효과로 알리고, 다 뽑는 순간 한 번 크게 터뜨린다. 셈은 TailPullLogic(순수 함수)이 한다.
// BallCatBootstrap이 꼬리(BallCatParts)를 붙이는 공에 함께 붙인다. 씬 파일은 고치지 않는다.
using System;
using DG.Tweening;
using Jam.Core.Effects;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeforeJam.HairyBall
{
    public class TailPullLayer : MonoBehaviour
    {
        public const string HintName = "Tail Pull Hint";
        public const string BurstName = "Tail Pull Burst";
        /// <summary>조작 안내 줄의 이름(씬의 글 상자)과, 정리가 끝난 뒤 그 줄에 넣는 글.</summary>
        public const string ControlsLabelName = "ControlsLabel";
        public const string ControlsText = "왼쪽 끌기: 꼬리 당기기 / 오른쪽 끌기: 돌기";
        /// <summary>다 뽑은 뒤 퍼즐을 닫기까지 두는 시간(초). 터지는 효과가 보일 틈이다.</summary>
        public const float FinishDelaySeconds = 1f;

        readonly TailPullState state = new TailPullState();
        HairyBallGoal goal;
        BallCatParts parts;
        HairyBallBrush brush;
        Camera viewCamera;
        PixelFxPlayer hint;
        PixelFxPlayer burst;
        bool hintOn;
        bool controlsSet;
        int lookFrame = -1000;
        Vector3 tipLocal; // 당겨진 꼬리 끝이 갈 자리(공 로컬)
        bool hasTip;
        // 누른 순간 만든 평면: 그때의 꼬리 뿌리를 지나고 카메라 화면과 평행하다(월드). 놓을 때까지 그대로 쓴다.
        Vector3 planePoint, planeNormal;
        Vector3 grabPoint; // 누른 순간 마우스 광선이 그 평면과 만난 점
        Vector3 lastPoint; // 마지막으로 만난 점(광선이 평면과 만나지 않으면 이 값을 쥔다)
        bool hasPlane;
        // 쉬는 꼬리의 끝 자리(공 로컬). 퉁 돌아갈 때 이 자리를 조금 지나쳤다가 떨며 멎는다.
        Vector3 restTipLocal;
        // 쉬는 꼬리의 가운데(뿌리와 끝 사이 가운데, 공 로컬). 당긴 양은 드래그 평면 위에서 이 점에서 포인터까지의 거리로 센다.
        Vector3 centerLocal;
        bool hasRest;
        // 퉁 돌아가는 탄성을 돌리는 DOTween 트윈과 그 값.
        Tween snapTween;
        float snapValue;

        /// <summary>당기기가 켜져 있는지(정리가 끝났고 설정이 켜져 있다).</summary>
        public bool IsActive => state.Enabled;
        /// <summary>지금 꼬리를 잡고 있는지.</summary>
        public bool IsGrabbing => state.Grabbing;
        /// <summary>놓은 꼬리가 고무줄처럼 제자리로 돌아가는 중인지.</summary>
        public bool IsSnapping => state.Snapping;
        /// <summary>당긴 양 0~1.</summary>
        public float Pulled => state.Pulled;
        /// <summary>꼬리가 다 뽑혔는지.</summary>
        public bool IsOut => state.IsOut;
        /// <summary>충분히 당긴 뒤 아직 단추를 놓지 않아 꼬리가 그 자리에 멈춰 있는지.</summary>
        public bool IsHolding => state.Holding;
        /// <summary>꼬리가 다 뽑힌 순간 한 번.</summary>
        public event Action PulledOut;
        /// <summary>꼬리에서 되풀이해 나오는 효과. 아직 만들지 않았으면 null.</summary>
        public PixelFxPlayer Hint => hint;
        /// <summary>다 뽑는 순간 터지는 효과. 아직 만들지 않았으면 null.</summary>
        public PixelFxPlayer Burst => burst;
        /// <summary>되풀이 효과가 지금 나오는 중인지.</summary>
        public bool IsHintShown => hintOn;

        /// <summary>화면 좌표를 셈할 카메라. 비우면 Camera.main이다.</summary>
        public Camera ViewCamera
        {
            get => viewCamera != null ? viewCamera : Camera.main;
            set => viewCamera = value;
        }

        bool Find()
        {
            if (goal != null && parts != null) return true;
            if (Time.frameCount - lookFrame < 15) return false;
            lookFrame = Time.frameCount;
            if (parts == null) parts = GetComponent<BallCatParts>();
            if (brush == null) brush = GetComponent<HairyBallBrush>();
            if (goal == null) goal = GetComponent<HairyBallGoal>();
            if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();
            return goal != null && parts != null;
        }

        void Update()
        {
            if (!Find()) return;
            Refresh();
            Mouse mouse = Mouse.current;
            // 조작 안내가 떠 있는 동안(MinigameHelp.BlocksMouse)은 꼬리를 잡지도 끌지도 않는다.
            if (mouse != null && state.Enabled && !MinigameHelp.BlocksMouse)
            {
                Vector2 pointer = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame) Begin(pointer);
                else if (mouse.leftButton.isPressed) Drag(pointer);
                else if (mouse.leftButton.wasReleasedThisFrame) End();
            }
            HairyBallSettings settings = goal.Settings;
            // 놀이 중에는 돌아가는 탄성을 DOTween 트윈이 돌린다(편집기 시험에서는 state.Tick이 같은 곡선으로 센다).
            state.ExternalSnap = Application.isPlaying;
            if (state.ExternalSnap && state.Snapping && (snapTween == null || !snapTween.IsActive())) StartSnapTween();
            state.Tick(Time.deltaTime, settings != null ? settings.tailPullReturnSeconds : 0.25f);
            Apply();
        }

        // 설정과 정리 끝을 읽어 당기기를 켜고 끈다. 켜져 있는 씬에서는 꼬리가 뽑히기 전까지 목표가 퍼즐을 닫지 않게 한다.
        void Refresh()
        {
            HairyBallSettings settings = goal.Settings;
            bool on = settings != null && settings.tailPullEnabled;
            // 충분히 당겨 멈춰 있는 동안(놓기 전)에도 닫지 않는다. 놓은 뒤 OnOut이 끝내기를 청한다.
            goal.HoldFinish = on && (!state.IsOut || state.Grabbing);
            state.Enabled = on && goal.IsCleared;
            if (!state.Enabled && state.Grabbing && state.End()) OnOut();
            if (state.Enabled && !controlsSet) SetControlsText();
        }

        // 정리가 끝난 뒤에는 맨 아래 조작 안내 줄(씬의 ControlsLabel)을 꼬리 당기기 글로 바꾼다. 한 번만 한다.
        void SetControlsText()
        {
            controlsSet = true;
            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (text.name == ControlsLabelName) text.text = ControlsText;
        }

        // 당긴 양을 꼬리 길이와 빗질 막기에 옮긴다.
        void Apply()
        {
            HairyBallSettings settings = goal.Settings;
            // 꼬리는 길이 배율로 늘이지 않고, 뿌리에서 포인터 쪽 끝점까지 이어지게 한다(길이는 당긴 거리만큼이다).
            parts.TailStretch = 1f;
            // 따라가는 몫(1: 포인터 자리, 0: 제자리, 0 아래: 제자리를 지나침)만큼 쉬는 끝 자리와 포인터 자리 사이에 끝점을 둔다. 꼬리는 언제나 뿌리에 붙어 있다.
            if (hasRest)
            {
                parts.TailPullTipLocal = restTipLocal + (tipLocal - restTipLocal) * (hasTip ? state.Follow : 0f);
                parts.TailPullFollow = hasTip && (state.Grabbing || state.Snapping) ? 1f : 0f;
            }
            else
            {
                parts.TailPullTipLocal = tipLocal;
                parts.TailPullFollow = hasTip ? Mathf.Clamp01(state.Follow) : 0f;
            }
            if (brush != null) brush.InputBlocked = TailPullLogic.BlocksComb(state.Enabled, state.Grabbing);
        }

        // 꼬리와 공의 화면 자리. 꼬리가 나오지 않았거나 카메라가 없으면 false.
        bool TryScreen(out Vector2 root, out Vector2 tip, out float reach, out bool rootFacing, out Vector2 ballCenter, out float ballRadius)
        {
            root = tip = ballCenter = Vector2.zero;
            reach = ballRadius = 0f;
            rootFacing = false;
            Camera cam = ViewCamera;
            if (cam == null || parts == null || !parts.TryGetTailLine(out Vector3 rootWorld, out Vector3 _, out Vector3 tipWorld)) return false;
            Vector3 rootScreen = cam.WorldToScreenPoint(rootWorld);
            Vector3 tipScreen = cam.WorldToScreenPoint(tipWorld);
            if (rootScreen.z <= 0f || tipScreen.z <= 0f) return false;
            root = rootScreen;
            tip = tipScreen;
            Transform ball = parts.transform;
            Vector3 center = ball.position;
            float worldRadius = Mathf.Abs(ball.lossyScale.x);
            ballCenter = cam.WorldToScreenPoint(center);
            ballRadius = ((Vector2)cam.WorldToScreenPoint(center + cam.transform.up * worldRadius) - ballCenter).magnitude;
            // 굵기는 꼬리 가운데 자리에서 화면 픽셀로 바꾼다.
            Vector3 mid = (rootWorld + tipWorld) * 0.5f;
            float thickness = ((Vector2)cam.WorldToScreenPoint(mid + cam.transform.up * parts.TailThicknessWorld) - (Vector2)cam.WorldToScreenPoint(mid)).magnitude;
            HairyBallSettings settings = goal != null ? goal.Settings : null;
            reach = thickness * (settings != null ? settings.tailPullGrabScale : 1.5f);
            rootFacing = Vector3.Dot(parts.TailDirectionWorld, (cam.transform.position - center).normalized) > 0f;
            return true;
        }

        /// <summary>지금 화면에서 꼬리의 뿌리와 끝 자리(픽셀). 꼬리가 나오지 않았으면 false. 확인과 연출용.</summary>
        public bool TryGetTailOnScreen(out Vector2 root, out Vector2 tip)
        {
            return TryScreen(out root, out tip, out float _, out bool _, out Vector2 _, out float _);
        }

        /// <summary>화면 자리 pointer(픽셀)가 지금 꼬리를 잡을 수 있는 자리인지(누르면 잡히는 곳). 꼬리 빛(TailGlow)이 마우스를 올렸는지 볼 때 쓴다. 상태는 바꾸지 않는다.</summary>
        public bool IsPointerOnTail(Vector2 pointer)
        {
            if (!state.Enabled || !TryScreen(out Vector2 root, out Vector2 tip, out float reach, out bool rootFacing, out Vector2 ballCenter, out float ballRadius)) return false;
            return TailPullLogic.CanGrab(pointer, root, tip, reach, rootFacing, ballCenter, ballRadius);
        }

        /// <summary>화면 자리 pointer에서 왼쪽 단추를 누른 것과 같다. 꼬리를 잡았으면 true. 입력 대신 부를 수 있다.</summary>
        public bool Begin(Vector2 pointer)
        {
            if (!Find()) return false;
            Refresh();
            if (!TryScreen(out Vector2 root, out Vector2 tip, out float reach, out bool rootFacing, out Vector2 ballCenter, out float ballRadius)) return false;
            // 꼬리가 쉬고 있을 때의 끝 자리를 적어 둔다(돌아가는 중에 다시 잡으면 앞서 적은 자리를 쓴다).
            // 꼬리 가운데(쉬는 꼬리의 뿌리와 끝 사이 가운데, TryScreen이 굵기를 재는 자리와 같다)도 함께 적는다. 당긴 양은 여기서 센다.
            if (!state.Grabbing && !state.Snapping && parts.TryGetTailLine(out Vector3 restRootWorld, out Vector3 _, out Vector3 restTipWorld))
            {
                restTipLocal = parts.transform.InverseTransformPoint(restTipWorld);
                centerLocal = parts.transform.InverseTransformPoint((restRootWorld + restTipWorld) * 0.5f);
                hasRest = true;
            }
            bool grabbed = state.Begin(pointer, root, tip, reach, rootFacing, ballCenter, ballRadius);
            if (grabbed)
            {
                KillSnapTween();
                SetPlaneAt(pointer);
                SetTip(pointer);
            }
            Apply();
            return grabbed;
        }

        /// <summary>잡은 채 화면 자리 pointer로 끈 것과 같다. 이번에 꼬리가 다 뽑혔으면 true.</summary>
        public bool Drag(Vector2 pointer)
        {
            if (!Find() || !state.Grabbing) return false;
            // 충분히 당겨 멈춘 뒤(Holding)에는 마우스를 어디로 움직여도 꼬리 끝 자리와 모양을 그대로 둔다. 단추를 놓아야 퉁 돌아간다(End).
            if (state.Holding) return false;
            Camera cam = ViewCamera;
            HairyBallSettings settings = goal.Settings;
            float height = cam != null ? cam.pixelHeight : Screen.height;
            float full = (settings != null ? settings.tailPullDistance : 0.45f) * height;
            // 뽑힘은 누른 순간 만든 평면 위에서 '꼬리 가운데(쉬는 꼬리의 뿌리와 끝 사이 가운데)에서 꼬리 끝(지금 교점)까지의 거리'로 본다. 방향은 보지 않고, 어디를 잡았든 같다. 문턱은 화면 몫(tailPullDistance x 화면 높이)을 그 평면의 월드 길이로 바꾼 값이다.
            // 화면 가장자리에 닿은 것은 따로 치지 않는다: 충분히 당겼는지는 이 거리 하나로만 정한다.
            bool popped;
            if (hasPlane && cam != null && TryPlaneHeight(cam, out float planeHeight))
            {
                Ray ray = cam.ScreenPointToRay(pointer);
                if (TailPullLogic.RayOnPlane(ray.origin, ray.direction, planePoint, planeNormal, out Vector3 now)) lastPoint = now;
                float fullWorld = (settings != null ? settings.tailPullDistance : 0.45f) * planeHeight;
                popped = state.DragPulled(TailPullLogic.PulledFromCenter(CenterOnPlane(), lastPoint, fullWorld));
            }
            else
            {
                popped = state.Drag(pointer, full);
            }
            SetTip(pointer);
            Apply();
            // 닿은 순간의 끝 자리가 멈출 자리다. 터짐과 끝내기, PulledOut은 단추를 놓아 퉁 돌아가기 시작할 때(End) 한다.
            return popped;
        }

        // 쉬는 꼬리의 가운데(지금 공 자리로 옮긴 centerLocal)를 누른 순간 만든 평면 위로 내린 점. 적어 둔 가운데가 없으면 누른 순간의 뿌리다.
        Vector3 CenterOnPlane()
        {
            if (parts == null || !hasRest) return planePoint;
            Vector3 centerWorld = parts.transform.TransformPoint(centerLocal);
            return centerWorld - planeNormal * Vector3.Dot(centerWorld - planePoint, planeNormal);
        }

        // 누른 순간: 그때의 꼬리 뿌리를 지나고 카메라 화면과 평행한 평면을 만들고, 마우스 광선이 그 평면과 만난 점을 적어 둔다. 광선은 빗(HairyBallBrush)과 같은 길(ScreenPointToRay)이다.
        void SetPlaneAt(Vector2 pointer)
        {
            hasPlane = false;
            Camera cam = ViewCamera;
            if (cam == null || parts == null || !parts.TryGetTailLine(out Vector3 rootWorld, out Vector3 _, out Vector3 _)) return;
            planePoint = rootWorld;
            planeNormal = cam.transform.forward;
            Ray ray = cam.ScreenPointToRay(pointer);
            if (!TailPullLogic.RayOnPlane(ray.origin, ray.direction, planePoint, planeNormal, out grabPoint)) return;
            lastPoint = grabPoint;
            hasPlane = true;
        }

        // 화면 높이가 그 평면 위에서 차지하는 월드 길이. 화면 아래 가운데와 위 가운데의 광선이 평면과 만나는 두 점 사이다.
        bool TryPlaneHeight(Camera cam, out float height)
        {
            height = 0f;
            Ray low = cam.ViewportPointToRay(new Vector3(0.5f, 0f, 0f));
            Ray high = cam.ViewportPointToRay(new Vector3(0.5f, 1f, 0f));
            if (!TailPullLogic.RayOnPlane(low.origin, low.direction, planePoint, planeNormal, out Vector3 a)) return false;
            if (!TailPullLogic.RayOnPlane(high.origin, high.direction, planePoint, planeNormal, out Vector3 b)) return false;
            height = (b - a).magnitude;
            return height > 1e-5f;
        }

        // 꼬리 끝이 갈 자리를 포인터에서 구한다: 마우스 광선이 누른 순간 만든 평면과 만나는 점이고, 공 안이나 뒤면 같은 광선 위에서 공 겉보다 조금 카메라 쪽이다(TailPullLogic.TipOnPlane).
        // 공 로컬 좌표로 적어 두어, 놓은 뒤 되돌아가는 동안 공이 돌아도 꼬리가 공과 함께 돈다. 광선이 평면과 만나지 않으면 마지막 자리를 그대로 둔다.
        void SetTip(Vector2 pointer)
        {
            Camera cam = ViewCamera;
            if (cam == null || parts == null || !parts.TryGetTailLine(out Vector3 rootWorld, out Vector3 _, out Vector3 _)) return;
            Ray ray = cam.ScreenPointToRay(pointer);
            Transform ball = parts.transform;
            float radius = Mathf.Abs(ball.lossyScale.x);
            Vector3 through = hasPlane ? planePoint : rootWorld;
            Vector3 facing = hasPlane ? planeNormal : cam.transform.forward;
            if (!TailPullLogic.TipOnPlane(ray.origin, ray.direction, through, facing, ball.position, radius, parts.TailThicknessWorld * 0.5f, out Vector3 tipWorld)) return;
            tipLocal = ball.InverseTransformPoint(tipWorld);
            hasTip = true;
        }

        // 꼬리가 놓은 고무줄처럼 퉁 하고 제자리로 돌아간다: 빠르게 돌아가 제자리를 조금 지나쳤다가 두어 번 떨며 멎는다(DOTween, Ease.OutElastic). 충분히 당겨 클리어된 순간과 덜 당기고 놓은 때에 같이 쓴다.
        void StartSnapTween()
        {
            KillSnapTween();
            snapValue = state.Follow;
            snapTween = DOTween.To(() => snapValue, v => { snapValue = v; state.SetFollow(v); }, 0f, TailPullLogic.SnapSeconds)
                .SetEase(Ease.OutElastic, TailPullLogic.SnapAmplitude, TailPullLogic.SnapPeriodSeconds)
                .SetUpdate(true)
                .OnComplete(() => state.FinishSnap());
        }

        void KillSnapTween()
        {
            if (snapTween != null && snapTween.IsActive()) snapTween.Kill();
            snapTween = null;
        }

        /// <summary>왼쪽 단추를 놓은 것과 같다.</summary>
        public void End()
        {
            bool held = state.End();
            hasPlane = false;
            if (goal != null && parts != null) Apply();
            // 충분히 당겨 멈춰 있던 꼬리를 놓았다: 꼬리가 퉁 돌아가기 시작한 뒤에 터짐, 끝내기, PulledOut이 이어진다.
            if (held && goal != null && parts != null) OnOut();
        }

        // 다 뽑힌 순간: 되풀이 효과를 거두고 한 번 터뜨리고, 목표에 끝내기를 청한다.
        void OnOut()
        {
            StopHint();
            HairyBallSettings settings = goal.Settings;
            if (settings != null && settings.tailPullEffect && settings.tailPullBurstEffect != null && parts.TryGetTailLine(out Vector3 root, out Vector3 _, out Vector3 _))
            {
                if (burst == null) burst = MakeFx(BurstName);
                burst.Loop = PixelFxPlayer.LoopMode.Once;
                burst.WhenFinished = PixelFxPlayer.EndAction.Hide;
                burst.UnscaledTime = true;
                burst.Speed = 1f;
                burst.Effect = settings.tailPullBurstEffect;
                Place(burst, root, settings.tailPullBurstSize);
                burst.Play();
            }
            goal.HoldFinish = false;
            goal.FinishAfterPull(FinishDelaySeconds);
            try
            {
                PulledOut?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        // 꼬리가 이번 프레임에 놓인 뒤 효과를 꼬리에 붙인다. 꼬리와 함께 움직인다.
        void LateUpdate()
        {
            if (goal == null || parts == null) return;
            HairyBallSettings settings = goal.Settings;
            bool show = state.Enabled && !state.IsOut && settings != null && settings.tailPullEffect && settings.tailPullHintEffect != null
                && ViewCamera != null && parts.TryGetTailLine(out Vector3 _, out Vector3 _, out Vector3 _);
            if (!show)
            {
                StopHint();
                return;
            }
            parts.TryGetTailLine(out Vector3 root, out Vector3 middle, out Vector3 tip);
            if (hint == null) hint = MakeFx(HintName);
            hint.Loop = PixelFxPlayer.LoopMode.Loop;
            hint.WhenFinished = PixelFxPlayer.EndAction.Hide;
            hint.UnscaledTime = true;
            hint.Speed = settings.tailPullHintSpeed;
            hint.RepeatDelay = settings.tailPullHintPause;
            if (hint.Effect != settings.tailPullHintEffect) hint.Effect = settings.tailPullHintEffect;
            // 꼬리 가운데와 끝 사이에 둔다.
            Place(hint, Vector3.Lerp(middle, tip, 0.5f), settings.tailPullHintSize);
            if (!hintOn || !hint.IsPlaying)
            {
                hint.Play();
                hintOn = true;
            }
        }

        void StopHint()
        {
            if (!hintOn) return;
            hintOn = false;
            if (hint != null) hint.Stop();
        }

        PixelFxPlayer MakeFx(string fxName)
        {
            var go = new GameObject(fxName);
            go.layer = gameObject.layer;
            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = 10;
            var player = go.AddComponent<PixelFxPlayer>();
            player.PlayOnEnable = false;
            return player;
        }

        // 효과 그림의 한가운데가 at에 오고 높이가 size(월드)가 되게, 카메라를 보게 놓는다. 프레임의 피벗은 효과의 원점이라 그림 한가운데와의 차이만큼 민다.
        void Place(PixelFxPlayer fx, Vector3 at, float size)
        {
            Camera cam = ViewCamera;
            if (fx == null || fx.Effect == null || cam == null) return;
            // 그림의 테두리는 프레임 스프라이트에서 읽는다(피벗 기준의 실제 칸). 프레임이 없을 때만 에셋의 캔버스 값을 쓴다.
            Sprite frame = fx.Effect.GetFrame(0);
            Bounds bounds = frame != null ? frame.bounds : fx.Effect.LocalBounds;
            float scale = Mathf.Max(size, 0.01f) / Mathf.Max(bounds.size.y, 1e-4f);
            Transform t = fx.transform;
            t.rotation = cam.transform.rotation;
            t.localScale = Vector3.one * scale;
            t.position = at - t.rotation * (bounds.center * scale);
        }

        void OnDisable()
        {
            if (brush != null) brush.InputBlocked = false;
            if (goal != null) goal.HoldFinish = false;
            if (parts != null)
            {
                parts.TailStretch = 1f;
                parts.TailPullFollow = 0f;
            }
        }

        void OnDestroy()
        {
            if (hint != null) Destroy(hint.gameObject);
            if (burst != null) Destroy(burst.gameObject);
        }
    }
}
