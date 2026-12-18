using System;
using UnityEngine;

namespace Core.AimChoice
{
    /// <summary>
    /// 과녁식 선택의 규칙 셈: 숨, 과호흡, 흔들림 폭, 째깍 박자, 모듈 안 시간 배율.
    /// 그림도 입력도 모른다. 부르는 쪽이 프레임마다 Step에 흐른 초와 오른쪽 단추를 넘긴다.
    /// Time.timeScale은 건드리지 않고, 느려짐은 TimeScale로만 알린다.
    /// </summary>
    public sealed class AimRules
    {
        readonly AimChoiceSettings settings;
        float breath = 1f;
        float hyperLeft;
        float swayMultiplier = 1f;
        float clock;
        bool holding;

        /// <summary>숨을 참기 시작하면 true, 놓거나 숨이 닳으면 false.</summary>
        public event Action<bool> BreathHoldChanged;
        /// <summary>숨이 다 닳아 과호흡이 시작될 때.</summary>
        public event Action HyperventilationStarted;
        /// <summary>과호흡이 끝나 다시 숨을 참을 수 있게 될 때.</summary>
        public event Action HyperventilationEnded;
        /// <summary>째깍 박자마다.</summary>
        public event Action Ticked;

        public AimRules(AimChoiceSettings settings)
        {
            this.settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>남은 숨, 0에서 1.</summary>
        public float Breath => breath;
        public bool IsHoldingBreath => holding;
        public bool IsHyperventilating => hyperLeft > 0f;
        /// <summary>과호흡이 끝나기까지 남은 초.</summary>
        public float HyperventilationLeft => hyperLeft;
        /// <summary>바깥에서 올린 흔들림 배율.</summary>
        public float SwayMultiplier => swayMultiplier;
        /// <summary>모듈 안 시간 배율. 숨을 참는 동안만 1보다 작다.</summary>
        public float TimeScale => holding ? settings.HoldBreathTimeScale : 1f;
        /// <summary>지금 흔들림 폭, 기준 해상도 픽셀. 숨을 참는 동안 0.</summary>
        public float SwayAmplitude { get; private set; }
        /// <summary>째깍 출렁임, 박자 순간 1에서 다음 박자까지 0으로 줄어든다.</summary>
        public float TickPhasePulse { get; private set; }

        /// <summary>흔들림 배율을 바깥에서 정한다. 장면이 재촉할수록 올린다. 1이 기본이다.</summary>
        public void SetSwayMultiplier(float multiplier)
        {
            swayMultiplier = Mathf.Max(0f, multiplier);
        }

        /// <summary>숨을 가득 채우고 과호흡과 박자를 처음으로 돌린다. 흔들림 배율은 그대로 둔다.</summary>
        public void Reset()
        {
            breath = 1f;
            hyperLeft = 0f;
            clock = 0f;
            SetHolding(false);
            SwayAmplitude = ComputeSway();
        }

        /// <summary>한 프레임을 셈한다. deltaTime은 실제로 흐른 초다(모듈 배율을 곱하기 전).</summary>
        public void Step(float deltaTime, bool holdPressed)
        {
            if (deltaTime < 0f)
            {
                deltaTime = 0f;
            }

            float beat = settings.TickInterval;
            float before = clock;
            clock += deltaTime;
            if (beat > 0f)
            {
                if (Mathf.FloorToInt(clock / beat) > Mathf.FloorToInt(before / beat))
                {
                    Ticked?.Invoke();
                }

                float phase = (clock % beat) / beat;
                float fade = 1f - phase;
                TickPhasePulse = fade * fade;
            }
            else
            {
                TickPhasePulse = 0f;
            }

            if (hyperLeft > 0f)
            {
                hyperLeft -= deltaTime;
                if (hyperLeft <= 0f)
                {
                    hyperLeft = 0f;
                    HyperventilationEnded?.Invoke();
                }
            }

            bool canHold = hyperLeft <= 0f && breath > 0f;
            SetHolding(holdPressed && canHold);

            if (holding)
            {
                breath -= deltaTime / settings.BreathDuration;
                if (breath <= 0f)
                {
                    breath = 0f;
                    SetHolding(false);
                    hyperLeft = settings.HyperventilationDuration;
                    if (hyperLeft > 0f)
                    {
                        HyperventilationStarted?.Invoke();
                    }
                }
            }
            else if (hyperLeft <= 0f)
            {
                breath = Mathf.Min(1f, breath + deltaTime / settings.BreathRecoverySeconds);
            }

            SwayAmplitude = ComputeSway();
        }

        /// <summary>노이즈 시각 t의 흔들림 변위, 기준 해상도 픽셀. 폭은 SwayAmplitude다.</summary>
        public Vector2 SwayOffset(float t)
        {
            float x = Mathf.PerlinNoise(t, 0.37f) * 2f - 1f;
            float y = Mathf.PerlinNoise(0.71f, t) * 2f - 1f;
            return new Vector2(x, y) * SwayAmplitude;
        }

        float ComputeSway()
        {
            if (holding)
            {
                return 0f;
            }

            float amplitude = settings.SwayBase * swayMultiplier * (1f + settings.TickPulse * TickPhasePulse);
            if (hyperLeft > 0f)
            {
                amplitude *= settings.HyperventilationSwayMultiplier;
            }

            return Mathf.Min(amplitude, settings.SwayMax);
        }

        void SetHolding(bool value)
        {
            if (holding == value)
            {
                return;
            }

            holding = value;
            BreathHoldChanged?.Invoke(value);
        }
    }
}
