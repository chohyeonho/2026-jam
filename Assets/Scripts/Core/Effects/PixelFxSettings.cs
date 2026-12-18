// 원본: BaronCyrus/PixelEffects Packages/com.baroncyrus.pixelfx/Runtime/PixelFxPlayer.cs, Runtime/PixelFxAsset.cs (MIT, Copyright (c) 2026 BaronCyrus (Unity port: runtime, shader, editor tools, bake script), Copyright (c) 2026 Patch (pixelfx: the effects and the renderer they are baked from), Copyright (c) 2026 Hugo Duprez)
// 원본 커밋 6fff781bb7ba26eefe31232938d8160fbd9a06ed
// 원본 코드 안의 숫자를 값 에셋 칸으로 뺀 파일이다. 값은 원본 값 그대로다.
using UnityEngine;

namespace Jam.Core.Effects
{
    /// <summary>픽셀 효과 재생의 기본값. 에셋은 Assets/ScriptableObjects/Effects/ 에 둔다.</summary>
    [CreateAssetMenu(menuName = "Jam/Effects/Pixel Fx Settings", fileName = "PixelFxSettings")]
    public sealed class PixelFxSettings : ScriptableObject
    {
        // 원본 PixelFxPlayer.cs:53 speed = 1f
        public const float DefaultSpeed = 1f;
        // 원본 PixelFxPlayer.cs:74 intensity = 1f
        public const float DefaultIntensity = 1f;
        // 원본 PixelFxPlayer.cs:59 repeatDelay (초기값 0)
        public const float DefaultRepeatDelay = 0f;
        // 원본 PixelFxPlayer.cs:202 FadeOut(float seconds = 0.3f)
        public const float DefaultFadeOutSeconds = 0.3f;
        // 원본 PixelFxPlayer.cs:71 Range(-180f, 180f)
        public const float DefaultHueShiftLimit = 180f;
        // 원본 PixelFxAsset.cs:51 frameRate = 30f
        public const float DefaultFrameRate = 30f;
        // 원본 PixelFxAsset.cs:102 return 16f
        public const float DefaultFallbackPixelsPerUnit = 16f;
        // 원본 PixelFxAsset.cs:124 time * frameRate + 1e-4f
        public const float DefaultFrameEpsilon = 1e-4f;

        [Tooltip("재생 빠르기의 기본값. 1이면 효과 자신의 프레임 속도다. (원본 PixelFxPlayer.cs:53)")]
        [Min(0f)] public float speed = DefaultSpeed;

        [Tooltip("밝기의 기본값. 1보다 크면 글로가 HDR로 넘어가 블룸을 받는다. (원본 PixelFxPlayer.cs:74)")]
        [Min(0f)] public float intensity = DefaultIntensity;

        [Tooltip("한 번짜리 효과를 되풀이할 때 사이에 쉬는 초의 기본값. (원본 PixelFxPlayer.cs:59)")]
        [Min(0f)] public float repeatDelay = DefaultRepeatDelay;

        [Tooltip("FadeOut()을 초 없이 부를 때 사라지는 데 걸리는 초. (원본 PixelFxPlayer.cs:202)")]
        [Min(0f)] public float fadeOutSeconds = DefaultFadeOutSeconds;

        [Tooltip("색상환을 돌리는 각도(HueShift)의 한계, 도. -한계부터 +한계까지다. (원본 PixelFxPlayer.cs:71)")]
        [Min(0f)] public float hueShiftLimit = DefaultHueShiftLimit;

        [Tooltip("새 효과 데이터의 초당 프레임 기본값. (원본 PixelFxAsset.cs:51)")]
        [Min(1f)] public float frameRate = DefaultFrameRate;

        [Tooltip("효과에 프레임이 없을 때 쓰는 픽셀 수/월드 단위. (원본 PixelFxAsset.cs:102)")]
        [Min(1f)] public float fallbackPixelsPerUnit = DefaultFallbackPixelsPerUnit;

        [Tooltip("시간을 프레임 번호로 바꿀 때 더하는 작은 값. 떠다니는 소수 오차로 한 프레임 늦게 보이지 않게 한다. (원본 PixelFxAsset.cs:124)")]
        [Min(0f)] public float frameEpsilon = DefaultFrameEpsilon;
    }
}
