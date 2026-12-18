// 원본: BaronCyrus/PixelEffects Packages/com.baroncyrus.pixelfx/Runtime/PixelFxPlayer.cs (MIT, Copyright (c) 2026 BaronCyrus (Unity port: runtime, shader, editor tools, bake script), Copyright (c) 2026 Patch (pixelfx: the effects and the renderer they are baked from), Copyright (c) 2026 Hugo Duprez)
// 원본 커밋 6fff781bb7ba26eefe31232938d8160fbd9a06ed
// 바꾼 것:
// - 이름공간을 Jam.Core.Effects로, AddComponentMenu를 Jam/Effects로 바꿨다.
// - 원본의 숫자(1, 1, 0, 0.3, 180)를 PixelFxSettings 칸으로 뺐다. settings가 비면 원본 값 상수를 쓴다.
// - 원본의 recycle(PixelFx 풀이 쓰는 칸)은 PixelFx.cs를 베끼지 않아 뺐다. 그 밖의 재생 로직은 그대로다.
// - 무거운 곳: Renderer 속성이 부를 때마다 UnityEngine.Object의 null 비교를 하던 것을 Awake에서 한 번 잡아 두게 했다.
//   HueShift 범위를 settings에서 읽을 때도 매 프레임이 아니라 값을 넣을 때만 읽는다.
// - 효과 목록 전체(PixelFxLibrary)는 원본 PixelFxPlayer도 참조하지 않는다. 이 컴포넌트는 효과 하나(PixelFxAsset)의 프레임만 잡는다.
using System;
using UnityEngine;
using UnityEngine.Events;

namespace Jam.Core.Effects
{
    /// <summary>PixelFxAsset 하나를 SpriteRenderer에 재생한다: 효과 자신의 속도로 프레임을 넘기고, 되풀이하거나 끝나고, 맞는 순간을 알린다.</summary>
    [AddComponentMenu("Jam/Effects/Pixel Fx Player")]
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public sealed class PixelFxPlayer : MonoBehaviour
    {
        public enum LoopMode
        {
            /// <summary>효과가 만들어진 대로: 루프는 되풀이, 한 번짜리는 한 번.</summary>
            Auto,
            /// <summary>늘 되풀이. 한 번짜리는 RepeatDelay 뒤 다시 시작한다.</summary>
            Loop,
            /// <summary>늘 한 번 재생하고 끝난다.</summary>
            Once,
        }

        public enum EndAction
        {
            None,
            Hide,
            Deactivate,
            Destroy,
        }

        [Serializable]
        public sealed class HitEvent : UnityEvent<PixelFxHit> { }

        static readonly int HueShiftId = Shader.PropertyToID("_HueShift");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        [Tooltip("기본값 에셋. 비면 원본 값(PixelFxSettings의 상수)을 쓴다.")]
        [SerializeField] PixelFxSettings settings;

        [Tooltip("재생할 효과 하나.")]
        [SerializeField] PixelFxAsset effect;

        [Tooltip("컴포넌트가 켜질 때마다 재생을 시작한다.")]
        [SerializeField] bool playOnEnable = true;

        [Tooltip("Auto: 만들어진 대로. Loop: 늘 되풀이. Once: 늘 한 번.")]
        [SerializeField] LoopMode loopMode = LoopMode.Auto;

        [Tooltip("재생 빠르기. 1이 효과 자신의 프레임 속도다.")]
        [SerializeField, Min(0f)] float speed = PixelFxSettings.DefaultSpeed;

        [Tooltip("Time.timeScale이 0이어도 재생한다(메뉴, 시간 배율로 하는 히트스톱).")]
        [SerializeField] bool unscaledTime;

        [Tooltip("한 번짜리를 되풀이할 때 사이에 쉬는 초.")]
        [SerializeField, Min(0f)] float repeatDelay = PixelFxSettings.DefaultRepeatDelay;

        [Tooltip("효과가 끝나면 오브젝트를 어떻게 할지.")]
        [SerializeField] EndAction whenFinished = EndAction.Hide;

        [Tooltip("맞는 순간마다 그 순간이 말하는 만큼 멈춘다(효과 자신의 히트스톱).")]
        [SerializeField] bool hitStop;

        [Tooltip("효과의 머티리얼을 SpriteRenderer에 넣는다. 시트가 premultiplied라 기본 스프라이트 머티리얼로는 잘못 그려진다.")]
        [SerializeField] bool useEffectMaterial = true;

        [Tooltip("모든 색을 색상환에서 이만큼 돌린다, 도.")]
        [SerializeField, Range(-PixelFxSettings.DefaultHueShiftLimit, PixelFxSettings.DefaultHueShiftLimit)] float hueShift;

        [Tooltip("밝기. 1보다 크면 글로가 HDR로 넘어가 블룸을 받는다.")]
        [SerializeField, Min(0f)] float intensity = PixelFxSettings.DefaultIntensity;

        [Tooltip("효과 안의 맞는 순간마다 부른다. 카메라 흔들기(Impulse)를 여기 잇는다.")]
        [SerializeField] HitEvent onHit = new HitEvent();

        [Tooltip("효과가 끝날 때 부른다(루프는 멈출 때 끝난다).")]
        [SerializeField] UnityEvent onFinished = new UnityEvent();

        SpriteRenderer rend;
        MaterialPropertyBlock block;
        float time, freezeLeft, waitLeft, fadeLeft = -1f, fadeTime, fadeFrom;
        int shown = -1, nextHit;
        bool playing, paused;

        /// <summary>맞는 순간마다 부른다. UnityEvent OnHit과 같은 때에 함께 난다.</summary>
        public event Action<PixelFxPlayer, PixelFxHit> Hit;

        /// <summary>효과가 끝날 때 부른다.</summary>
        public event Action<PixelFxPlayer> Finished;

        public HitEvent OnHit => onHit;
        public UnityEvent OnFinished => onFinished;

        public PixelFxSettings Settings { get => settings; set => settings = value; }

        public PixelFxAsset Effect
        {
            get => effect;
            set
            {
                if (effect == value)
                    return;
                effect = value;
                ApplyMaterial();
                if (playing)
                    Play();
                else
                    ShowPreview();
            }
        }

        // 고친 곳: 원본은 부를 때마다 rend != null(UnityEngine.Object 비교)을 했다. Awake에서 잡고, 그 전(편집기 OnValidate 따위)에만 찾는다.
        public SpriteRenderer Renderer
        {
            get
            {
                if (ReferenceEquals(rend, null))
                    rend = GetComponent<SpriteRenderer>();
                return rend;
            }
        }

        public bool PlayOnEnable { get => playOnEnable; set => playOnEnable = value; }
        public LoopMode Loop { get => loopMode; set => loopMode = value; }
        public float Speed { get => speed; set => speed = Mathf.Max(0f, value); }
        public bool UnscaledTime { get => unscaledTime; set => unscaledTime = value; }
        public float RepeatDelay { get => repeatDelay; set => repeatDelay = Mathf.Max(0f, value); }
        public EndAction WhenFinished { get => whenFinished; set => whenFinished = value; }
        public bool HitStop { get => hitStop; set => hitStop = value; }

        public bool UseEffectMaterial
        {
            get => useEffectMaterial;
            set { useEffectMaterial = value; ApplyMaterial(); }
        }

        /// <summary>색상환을 돌리는 각도, -한계부터 +한계까지(한계는 settings.hueShiftLimit, 원본 180).</summary>
        public float HueShift
        {
            get => hueShift;
            set
            {
                float limit = settings != null ? settings.hueShiftLimit : PixelFxSettings.DefaultHueShiftLimit;
                hueShift = Mathf.Clamp(value, -limit, limit);
                ApplyBlock();
            }
        }

        public float Intensity
        {
            get => intensity;
            set { intensity = Mathf.Max(0f, value); ApplyBlock(); }
        }

        public bool IsPlaying => playing;
        public bool IsPaused => paused;
        public bool IsFrozen => freezeLeft > 0f;
        public float PlaybackTime => time;
        public int Frame => shown;

        public bool IsLooping => effect != null && (loopMode == LoopMode.Loop || (loopMode == LoopMode.Auto && effect.loop));

        /// <summary>settings의 기본값(빠르기, 밝기, 쉬는 초)을 이 컴포넌트에 넣는다.</summary>
        public void ApplyDefaults()
        {
            if (settings == null)
                return;
            speed = settings.speed;
            intensity = settings.intensity;
            repeatDelay = settings.repeatDelay;
        }

        /// <summary>첫 프레임부터 재생한다.</summary>
        public void Play()
        {
            EndFade();
            time = 0f;
            freezeLeft = 0f;
            waitLeft = 0f;
            nextHit = 0;
            paused = false;
            shown = -1;
            if (effect == null || effect.FrameCount == 0)
            {
                playing = false;
                return;
            }
            ApplyMaterial();
            ApplyBlock();
            Renderer.enabled = true;
            playing = true;
            Show(0);
        }

        /// <summary>다른 효과를 첫 프레임부터 재생한다.</summary>
        public void Play(PixelFxAsset fx)
        {
            effect = fx;
            Play();
        }

        public void Pause() => paused = true;
        public void Resume() => paused = false;

        public void Stop()
        {
            if (playing)
                Finish();
        }

        /// <summary>settings.fadeOutSeconds(원본 0.3초)에 걸쳐 사라지고 멈춘다.</summary>
        public void FadeOut() => FadeOut(settings != null ? settings.fadeOutSeconds : PixelFxSettings.DefaultFadeOutSeconds);

        /// <summary>seconds에 걸쳐 사라지고 멈춘다. 루프를 튀지 않게 끝내는 길이다.</summary>
        public void FadeOut(float seconds)
        {
            if (!playing)
                return;
            if (seconds <= 0f)
            {
                Finish();
                return;
            }
            if (fadeLeft >= 0f)
                return;
            fadeTime = fadeLeft = seconds;
            fadeFrom = Renderer.color.a;
        }

        public void Seek(float seconds)
        {
            if (effect == null || effect.FrameCount == 0)
                return;
            float length = effect.Duration;
            time = IsLooping && length > 0f ? Mathf.Repeat(seconds, length) : Mathf.Clamp(seconds, 0f, length);
            freezeLeft = 0f;
            waitLeft = 0f;
            nextHit = 0;
            var hits = effect.hits;
            while (hits != null && nextHit < hits.Length && hits[nextHit].time < time)
                nextHit++;
            Show(effect.FrameAt(time, false));
        }

        /// <summary>재생을 이만큼(초) 앞으로 민다. Update가 매 프레임 부른다.</summary>
        public void Tick(float deltaTime)
        {
            if (!playing || effect == null || deltaTime <= 0f)
                return;

            if (fadeLeft >= 0f)
            {
                fadeLeft -= deltaTime;
                if (fadeLeft <= 0f)
                {
                    Finish();
                    return;
                }
                SetAlpha(fadeFrom * (fadeLeft / fadeTime));
            }

            if (freezeLeft > 0f)
            {
                freezeLeft -= deltaTime;
                if (freezeLeft > 0f)
                    return;
                deltaTime = -freezeLeft;
                freezeLeft = 0f;
            }

            if (waitLeft > 0f)
            {
                waitLeft -= deltaTime;
                if (waitLeft > 0f)
                    return;
                deltaTime = -waitLeft;
                waitLeft = 0f;
                time = 0f;
                nextHit = 0;
            }

            float length = effect.Duration;
            time += deltaTime;
            if (!RaiseHits())
                return;

            if (freezeLeft <= 0f && time >= length)
            {
                if (!IsLooping)
                {
                    Show(effect.FrameCount - 1);
                    Finish();
                    return;
                }
                if (!effect.loop && repeatDelay > 0f)
                {
                    waitLeft = repeatDelay;
                    shown = -1;
                    Renderer.sprite = null;
                    return;
                }
                time = length > 0f ? time % length : 0f;
                nextHit = 0;
                if (!RaiseHits())
                    return;
            }

            Show(effect.FrameAt(time, false));
        }

        // 다다른 맞는 순간을 알린다. 듣는 쪽이 효과를 멈추거나 다시 시작하면 false.
        bool RaiseHits()
        {
            var fx = effect;
            var hits = fx.hits;
            while (hits != null && nextHit < hits.Length && hits[nextHit].time <= time)
            {
                var hit = hits[nextHit++];
                float at = time;
                Hit?.Invoke(this, hit);
                onHit.Invoke(hit);
                if (!playing || effect != fx || time < at)
                    return false;
                if (hitStop && hit.freeze > 0f)
                {
                    time = hit.time;
                    freezeLeft = hit.freeze;
                    break;
                }
            }
            return true;
        }

        void Finish()
        {
            bool faded = fadeLeft >= 0f || fadeTime > 0f;
            playing = false;
            paused = false;
            freezeLeft = 0f;
            waitLeft = 0f;
            if (faded)
            {
                shown = -1;
                Renderer.sprite = null;
                EndFade();
            }

            Finished?.Invoke(this);
            onFinished.Invoke();
            if (playing || this == null)
                return;

            switch (whenFinished)
            {
                case EndAction.Hide:
                    Renderer.enabled = false;
                    break;
                case EndAction.Deactivate:
                    gameObject.SetActive(false);
                    break;
                case EndAction.Destroy:
                    Destroy(gameObject);
                    break;
            }
        }

        void Show(int frame)
        {
            if (frame == shown)
                return;
            shown = frame;
            Renderer.sprite = effect != null ? effect.GetFrame(frame) : null;
        }

        void ShowPreview()
        {
            if (effect == null)
                return;
            shown = -1;
            var sprite = effect.PreviewSprite;
            if (Renderer.sprite != sprite)
                Renderer.sprite = sprite;
        }

        void SetAlpha(float a)
        {
            var c = Renderer.color;
            c.a = a;
            Renderer.color = c;
        }

        void EndFade()
        {
            if (fadeTime > 0f)
                SetAlpha(fadeFrom);
            fadeLeft = -1f;
            fadeTime = 0f;
        }

        void ApplyMaterial()
        {
            if (!useEffectMaterial || effect == null || effect.material == null)
                return;
            if (Renderer.sharedMaterial != effect.material)
                Renderer.sharedMaterial = effect.material;
        }

        void ApplyBlock()
        {
            bool custom = !Mathf.Approximately(hueShift, 0f) || !Mathf.Approximately(intensity, 1f);
            if (!custom && !Renderer.HasPropertyBlock())
                return;
            if (block == null)
                block = new MaterialPropertyBlock();
            Renderer.GetPropertyBlock(block);
            block.SetFloat(HueShiftId, hueShift);
            block.SetFloat(IntensityId, intensity);
            Renderer.SetPropertyBlock(block);
        }

        void Awake()
        {
            rend = GetComponent<SpriteRenderer>();
        }

        void OnEnable()
        {
            ApplyMaterial();
            ApplyBlock();
            if (playOnEnable)
                Play();
        }

        void OnDisable()
        {
            EndFade();
            playing = false;
            paused = false;
        }

        void Update()
        {
            if (!playing || paused)
                return;
            Tick((unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) * speed);
        }

#if UNITY_EDITOR
        void Reset()
        {
            ApplyDefaults();
        }

        void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null)
                    return;
                ApplyMaterial();
                ApplyBlock();
                if (!Application.isPlaying)
                    ShowPreview();
            };
        }
#endif
    }
}
