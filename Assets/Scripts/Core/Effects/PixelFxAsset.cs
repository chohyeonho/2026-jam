// 원본: BaronCyrus/PixelEffects Packages/com.baroncyrus.pixelfx/Runtime/PixelFxAsset.cs (MIT, Copyright (c) 2026 BaronCyrus (Unity port: runtime, shader, editor tools, bake script), Copyright (c) 2026 Patch (pixelfx: the effects and the renderer they are baked from), Copyright (c) 2026 Hugo Duprez)
// 원본 커밋 6fff781bb7ba26eefe31232938d8160fbd9a06ed
// 바꾼 것: 이름공간, 숫자 셋(30, 16, 1e-4)을 PixelFxSettings 상수로 뺐다. 이 에셋은 효과 하나의 프레임만 담는다(원본도 그렇다).
// 원본 .asset 파일은 원본 스크립트 GUID를 가리키므로 옮기지 않고, 2단계에서 편집기 코드로 이 클래스의 에셋을 새로 만든다.
using System;
using UnityEngine;

namespace Jam.Core.Effects
{
    /// <summary>효과 안의 맞는 순간: 언제 닿고 얼마나 센지. 시간은 첫 프레임부터의 초다.</summary>
    [Serializable]
    public struct PixelFxHit
    {
        [Tooltip("첫 프레임부터의 초.")]
        public float time;

        [Tooltip("닿는 순간 모든 것을 멈추는 초(히트스톱).")]
        public float freeze;

        [Tooltip("화면을 흔드는 초.")]
        public float shake;

        [Tooltip("화면을 흔드는 폭, 효과 픽셀 단위.")]
        public float amplitude;

        [Tooltip("맞은 쪽을 밀어내는 세기(아무도 밀지 않으면 0).")]
        public float push;
    }

    /// <summary>구워 둔 픽셀 효과 하나: 프레임, 재생 빠르기, 맞는 순간. PixelFxPlayer로 재생한다.</summary>
    [CreateAssetMenu(menuName = "Jam/Effects/Pixel Fx Asset", fileName = "PixelFx")]
    public sealed class PixelFxAsset : ScriptableObject
    {
        [Tooltip("\"category/name\", pixelfx 안의 효과 id.")]
        public string id;

        public string displayName;

        [TextArea(2, 6)]
        public string description;

        public string category;

        public string[] tags = Array.Empty<string>();

        [Tooltip("재생 순서의 프레임. 한 프레임이 여러 번 나올 수 있다.")]
        public Sprite[] frames = Array.Empty<Sprite>();

        [Tooltip("초당 프레임. 기본값은 PixelFxSettings.DefaultFrameRate(원본 PixelFxAsset.cs:51).")]
        [Min(1f)]
        public float frameRate = PixelFxSettings.DefaultFrameRate;

        [Tooltip("루프는 이음매 없이 되풀이되고, 한 번짜리는 끝까지 재생하고 끝난다.")]
        public bool loop;

        [Tooltip("효과 캔버스, 픽셀.")]
        public Vector2Int size;

        [Tooltip("캔버스 위 효과의 원점, 왼쪽 위 모서리부터의 픽셀. 모든 프레임의 피벗이 여기다.")]
        public Vector2Int origin;

        [Tooltip("화면을 채우게 만든 16:9 효과: 날씨, 화면 전환, 임팩트 프레임.")]
        public bool fullScreen;

        [Tooltip("효과가 가장 잘 보이는 프레임. 편집기 미리보기에 쓴다.")]
        public int previewFrame;

        [Tooltip("프레임을 그릴 머티리얼. 시트는 글로가 구워진 premultiplied라 PixelFX/Sprite 셰이더가 필요하다.")]
        public Material material;

        [Header("Acting")]
        [Tooltip("캐릭터가 연기하는 동작의 일부다. 아래 시간이 언제인지 말한다.")]
        public bool acted;

        [Tooltip("첫 프레임 전 캐릭터가 준비 동작을 시작하는 초.")]
        public float windup;

        [Tooltip("마지막 프레임 뒤 캐릭터가 회복하는 초.")]
        public float recovery;

        [Tooltip("캐릭터 몸 위에 그려져 따라다니는 효과(얼음, 독, 스캔선).")]
        public bool onBody;

        [Tooltip("맞는 순간들, 순서대로.")]
        public PixelFxHit[] hits = Array.Empty<PixelFxHit>();

        public int FrameCount => frames != null ? frames.Length : 0;

        public float Duration => frameRate > 0f ? FrameCount / frameRate : 0f;

        public float PixelsPerUnit
        {
            get
            {
                if (frames != null)
                    for (int i = 0; i < frames.Length; i++)
                        if (frames[i] != null)
                            return frames[i].pixelsPerUnit;
                return PixelFxSettings.DefaultFallbackPixelsPerUnit; // 원본 PixelFxAsset.cs:102
            }
        }

        public Bounds LocalBounds
        {
            get
            {
                float ppu = PixelsPerUnit;
                var min = new Vector2(-origin.x, origin.y - size.y) / ppu;
                var max = new Vector2(size.x - origin.x, origin.y) / ppu;
                return new Bounds((min + max) * 0.5f, max - min);
            }
        }

        /// <summary>그 시간에 보이는 프레임. 루프는 돌아가고, 한 번짜리는 마지막 프레임에 머문다.</summary>
        public int FrameAt(float time, bool looping)
        {
            int n = FrameCount;
            if (n == 0)
                return -1;
            int i = Mathf.FloorToInt(time * frameRate + PixelFxSettings.DefaultFrameEpsilon); // 원본 PixelFxAsset.cs:124
            if (looping)
                return ((i % n) + n) % n;
            return Mathf.Clamp(i, 0, n - 1);
        }

        public Sprite GetFrame(int index)
        {
            return frames != null && index >= 0 && index < frames.Length ? frames[index] : null;
        }

        public Sprite PreviewSprite => GetFrame(Mathf.Clamp(previewFrame, 0, Mathf.Max(0, FrameCount - 1)));
    }
}
