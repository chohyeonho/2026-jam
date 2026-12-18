#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using Core.AimChoice;
using UnityEngine;
using Yarn.Unity;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace UI.AimChoice
{
    /// <summary>어떤 과녁으로 고르는 중인가.</summary>
    public enum AimMode
    {
        None = 0,
        /// <summary>떨어지는 물건을 손으로 받는다(선택지 태그 #fall).</summary>
        Fall = 1,
        /// <summary>대화창 안에서 움직이는 선택지를 겨눠 맞힌다.</summary>
        Choice = 2,
    }

    /// <summary>
    /// Yarn의 Options Presenter 자리에 끼우는 선택지 presenter. 선택지 하나에 과녁 하나를 두고,
    /// 마우스 조준선으로 겨눠 왼쪽 단추로 쏜 과녁이 고른 선택지다. 오른쪽 단추를 누르는 동안 숨을 참아
    /// 모듈 안 시간이 느려지고 흔들림이 멈춘다. 규칙 셈은 Core.AimChoice.AimRules가 한다.
    /// Dialogue Runner의 Dialogue Presenters 목록에서 Options Presenter를 빼고 이것을 넣는다.
    /// 기반: Yarn Spinner의 DialoguePresenterBase.RunOptionsAsync (Runtime/Views/DialoguePresenterBase.cs:94).
    /// </summary>
    public sealed class AimChoicePresenter : DialoguePresenterBase
    {
        const string FallTag = "fall";
        const string WatchTag = "watch";
        const string VanishTag = "vanish";

        [Tooltip("이 장면의 값 에셋(조준, 흔들림, 숨, 시간).")]
        [SerializeField] AimChoiceSettings? settings;

        [Tooltip("과녁과 조준선이 있는 캔버스. 기준 해상도 픽셀을 화면 픽셀로 바꿀 때 이 배율을 쓴다.")]
        [SerializeField] Canvas? canvas;

        [Tooltip("과녁을 보이는 동안만 켜는 뿌리.")]
        [SerializeField] GameObject? root;

        [Tooltip("떨어지는 과녁이 움직이는 사각형. 위 끝에서 나와 아래 끝을 지나면 다시 떨어진다.")]
        [SerializeField] RectTransform? fallArea;

        [Tooltip("선택지 과녁이 움직이는 사각형. 대화창 안에 둔다.")]
        [SerializeField] RectTransform? choiceArea;

        [Tooltip("조준선. 부모 사각형 안에서 자리를 옮긴다.")]
        [SerializeField] RectTransform? crosshair;

        [Tooltip("과녁 하나의 프리팹. 선택지마다 하나씩 쓴다.")]
        [SerializeField] AimTarget? targetPrefab;

        [Tooltip("시작할 때 미리 만들어 둘 과녁 수.")]
        [SerializeField, Min(0)] int prewarmTargets = 4;

        readonly List<AimTarget> pool = new List<AimTarget>();
        readonly List<AimTarget> active = new List<AimTarget>();
        AimRules? rules;
        Camera? eventCamera;
        RectTransform? crosshairParent;
        YarnTaskCompletionSource<DialogueOption?>? pending;
        float swayTime;
        float limitTotal;
        float limitLeft;
        bool limitRunning;
        bool locked;
        Vector2 aimScreen;

        /// <summary>과녁을 보이기 시작할 때.</summary>
        public event Action<AimMode>? AimStarted;
        /// <summary>과녁을 거둘 때(맞혔거나 대화가 멈췄을 때).</summary>
        public event Action? AimEnded;
        /// <summary>쏠 때마다. 화면 픽셀 자리와 맞았는가.</summary>
        public event Action<Vector2, bool>? ShotFired;
        /// <summary>과녁을 맞혀 선택지를 골랐을 때. 맞은 과녁.</summary>
        public event Action<AimTarget>? TargetHit;
        /// <summary>#vanish 과녁을 맞혔을 때. 대답 없이 사라진다.</summary>
        public event Action<AimTarget>? TargetVanished;
        /// <summary>떨어지는 과녁을 못 받고 바닥을 지나 다시 떨어질 때.</summary>
        public event Action<AimTarget>? TargetDropped;
        /// <summary>선택지 과녁의 제한 시간이 시작될 때. 시계 창이 바늘을 한 바퀴 돌릴 초.</summary>
        public event Action<float>? TimeLimitStarted;
        /// <summary>제한 시간 안에 아무것도 못 맞혔을 때. 받는 쪽이 대화를 멈추고 다시 시작한다.</summary>
        public event Action? TimeLimitEnded;
        /// <summary>숨을 참기 시작하면 true, 그치면 false.</summary>
        public event Action<bool>? BreathHoldChanged;
        public event Action? HyperventilationStarted;
        public event Action? HyperventilationEnded;
        /// <summary>째깍 박자마다. 시계 창이나 소리가 받는다.</summary>
        public event Action? Ticked;

        /// <summary>규칙 셈. 숨, 과호흡, 흔들림을 읽는다.</summary>
        public AimRules? Rules => rules;
        public AimMode Mode { get; private set; }
        /// <summary>떨어지는 과녁을 보인 판의 수. 처음 판이 1이다.</summary>
        public int Round { get; private set; }
        /// <summary>지금 보이는 과녁들. 봇은 여기서 과녁의 ScreenPosition을 읽어 겨눈다.</summary>
        public IReadOnlyList<AimTarget> Targets => active;
        /// <summary>흔들림까지 더한 조준선의 화면 픽셀 자리. 쏘면 여기가 맞는다.</summary>
        public Vector2 CrosshairScreenPosition { get; private set; }
        /// <summary>흔들림을 빼고 마우스를 따라간 자리.</summary>
        public Vector2 AimScreenPosition => aimScreen;
        /// <summary>지금 흔들림 변위의 화면 픽셀 크기.</summary>
        public float CurrentSwayPixels { get; private set; }
        public float Breath => rules != null ? rules.Breath : 1f;
        public bool IsHoldingBreath => rules != null && rules.IsHoldingBreath;
        public bool IsHyperventilating => rules != null && rules.IsHyperventilating;
        /// <summary>모듈 안 시간 배율. 숨을 참는 동안 1보다 작다.</summary>
        public float ModuleTimeScale => rules != null ? rules.TimeScale : 1f;
        public bool IsTimeLimitRunning => limitRunning;
        public float TimeLimitTotal => limitTotal;
        public float TimeLimitLeft => limitLeft;
        /// <summary>제한 시간이 흐른 몫, 0에서 1. 시계 창 바늘이 이것으로 돈다.</summary>
        public float TimeLimitProgress => limitTotal > 0f ? 1f - limitLeft / limitTotal : 0f;

        void Awake()
        {
            if (settings == null)
            {
                Debug.LogError("AimChoicePresenter needs an AimChoiceSettings asset.", this);
                enabled = false;
                return;
            }

            rules = new AimRules(settings);
            rules.BreathHoldChanged += held => BreathHoldChanged?.Invoke(held);
            rules.HyperventilationStarted += () => HyperventilationStarted?.Invoke();
            rules.HyperventilationEnded += () => HyperventilationEnded?.Invoke();
            rules.Ticked += () => Ticked?.Invoke();

            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                eventCamera = canvas.worldCamera;
            }

            if (crosshair != null)
            {
                crosshairParent = crosshair.parent as RectTransform;
            }

            for (int i = 0; i < prewarmTargets; i++)
            {
                pool.Add(CreateTarget());
            }

            if (root != null)
            {
                root.SetActive(false);
            }
        }

        /// <summary>흔들림 배율을 바깥에서 정한다. Yarn 명령 aim_shake가 부른다. 1이 기본이다.</summary>
        public void SetSwayMultiplier(float multiplier)
        {
            rules?.SetSwayMultiplier(multiplier);
        }

        /// <summary>판 수와 숨을 처음으로 돌린다. 장면을 처음부터 다시 할 때 부른다.</summary>
        public void ResetRun()
        {
            Round = 0;
            rules?.Reset();
        }

        public override async YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken cancellationToken)
        {
            if (rules == null || settings == null)
            {
                return null;
            }

            bool anyAvailable = false;
            bool fall = false;
            for (int i = 0; i < dialogueOptions.Length; i++)
            {
                if (!dialogueOptions[i].IsAvailable)
                {
                    continue;
                }

                anyAvailable = true;
                if (HasTag(dialogueOptions[i].Line.Metadata, FallTag))
                {
                    fall = true;
                }
            }

            if (!anyAvailable)
            {
                return null;
            }

            Mode = fall ? AimMode.Fall : AimMode.Choice;
            if (fall)
            {
                Round++;
            }

            pending = new YarnTaskCompletionSource<DialogueOption?>();
            var source = pending;
            using var registration = cancellationToken.NextContentToken.Register(() => source.TrySetResult(null));

            LayOutTargets(dialogueOptions);
            locked = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                aimScreen = Mouse.current.position.ReadValue();
            }
#endif
            CrosshairScreenPosition = aimScreen;

            if (root != null)
            {
                root.SetActive(true);
            }

            limitRunning = false;
            limitTotal = 0f;
            limitLeft = 0f;
            AimStarted?.Invoke(Mode);
            if (Mode == AimMode.Choice && settings.ChoiceTimeLimit > 0f)
            {
                limitTotal = settings.ChoiceTimeLimit;
                limitLeft = limitTotal;
                limitRunning = true;
                TimeLimitStarted?.Invoke(limitTotal);
            }

            DialogueOption? chosen = await source.Task;

            for (int i = 0; i < active.Count; i++)
            {
                active[i].Release();
                pool.Add(active[i]);
            }

            active.Clear();
            limitRunning = false;
            Mode = AimMode.None;
            pending = null;
            if (root != null)
            {
                root.SetActive(false);
            }

            AimEnded?.Invoke();
            return chosen;
        }

        void Update()
        {
            if (Mode == AimMode.None || rules == null || settings == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            bool hold = false;
            bool shoot = false;
            Vector2 mouse = aimScreen;
#if ENABLE_INPUT_SYSTEM
            Mouse? m = Mouse.current;
            if (m != null)
            {
                mouse = m.position.ReadValue();
                hold = m.rightButton.isPressed;
                shoot = m.leftButton.wasPressedThisFrame;
            }
#endif
            rules.Step(dt, hold);
            float scaled = dt * rules.TimeScale;
            float pixels = canvas != null ? canvas.scaleFactor : 1f;

            aimScreen = Vector2.MoveTowards(aimScreen, mouse, settings.AimSpeed * dt);
            swayTime += dt * settings.SwayFrequency;
            Vector2 sway = rules.SwayOffset(swayTime) * pixels;
            CurrentSwayPixels = sway.magnitude;
            CrosshairScreenPosition = aimScreen + sway;
            PlaceCrosshair();

            MoveTargets(scaled);

            if (limitRunning)
            {
                limitLeft -= scaled;
                if (limitLeft <= 0f)
                {
                    limitLeft = 0f;
                    limitRunning = false;
                    locked = true;
                    TimeLimitEnded?.Invoke();
                }
            }

            if (shoot && !locked)
            {
                Shoot();
            }
        }

        void Shoot()
        {
            Vector2 point = CrosshairScreenPosition;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                AimTarget target = active[i];
                if (!target.Contains(point, eventCamera))
                {
                    continue;
                }

                locked = true;
                limitRunning = false;
                ShotFired?.Invoke(point, true);
                TargetHit?.Invoke(target);
                if (target.IsVanishing)
                {
                    TargetVanished?.Invoke(target);
                }

                pending?.TrySetResult(target.Option);
                return;
            }

            ShotFired?.Invoke(point, false);
        }

        void MoveTargets(float scaledDelta)
        {
            if (Mode == AimMode.Fall && fallArea != null)
            {
                float bottom = fallArea.rect.yMin;
                for (int i = 0; i < active.Count; i++)
                {
                    if (active[i].StepFall(scaledDelta, bottom))
                    {
                        TargetDropped?.Invoke(active[i]);
                    }

                    active[i].RefreshScreenPosition(eventCamera);
                }

                return;
            }

            if (settings == null)
            {
                return;
            }

            for (int i = 0; i < active.Count; i++)
            {
                active[i].StepDrift(scaledDelta, settings.ChoiceDriftRange, settings.ChoiceDriftSpeed);
                active[i].RefreshScreenPosition(eventCamera);
            }
        }

        void PlaceCrosshair()
        {
            if (crosshair == null || crosshairParent == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(crosshairParent, CrosshairScreenPosition, eventCamera, out Vector2 local))
            {
                crosshair.anchoredPosition = local;
            }
        }

        void LayOutTargets(DialogueOption[] options)
        {
            if (settings == null)
            {
                return;
            }

            int count = 0;
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].IsAvailable)
                {
                    count++;
                }
            }

            RectTransform? area = Mode == AimMode.Fall ? fallArea : choiceArea;
            Rect r = area != null ? area.rect : new Rect(-480f, -200f, 960f, 400f);
            int slot = 0;
            for (int i = 0; i < options.Length; i++)
            {
                DialogueOption option = options[i];
                if (!option.IsAvailable)
                {
                    continue;
                }

                AimTarget target = TakeTarget();
                if (area != null)
                {
                    target.transform.SetParent(area, false);
                }

                string[] meta = option.Line.Metadata;
                bool isWatch = HasTag(meta, WatchTag);
                target.Bind(option, i, option.Line.TextWithoutCharacterName.Text, isWatch, HasTag(meta, VanishTag));

                float x = Mathf.Lerp(r.xMin, r.xMax, (slot + 0.5f) / count);
                if (Mode == AimMode.Fall)
                {
                    float speed = settings.FallSpeed;
                    if (isWatch)
                    {
                        speed += settings.FallSpeedPerRound * Mathf.Max(0, Round - 1);
                    }

                    // 같이 떨어지지 않게 위 끝 위로 높이를 엇갈려 둔다.
                    float y = r.yMax + slot * r.height * 0.35f;
                    target.PlaceFalling(new Vector2(x, y), speed);
                }
                else
                {
                    target.PlaceDrifting(new Vector2(x, r.center.y), slot * 2.1f);
                }

                target.RefreshScreenPosition(eventCamera);
                active.Add(target);
                slot++;
            }
        }

        AimTarget TakeTarget()
        {
            int last = pool.Count - 1;
            if (last >= 0)
            {
                AimTarget t = pool[last];
                pool.RemoveAt(last);
                return t;
            }

            return CreateTarget();
        }

        AimTarget CreateTarget()
        {
            if (targetPrefab == null)
            {
                throw new InvalidOperationException("AimChoicePresenter needs a target prefab.");
            }

            Transform parent = choiceArea != null ? choiceArea : transform;
            AimTarget t = Instantiate(targetPrefab, parent);
            t.gameObject.SetActive(false);
            return t;
        }

        static bool HasTag(string[] metadata, string tag)
        {
            for (int i = 0; i < metadata.Length; i++)
            {
                if (string.Equals(metadata[i], tag, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
