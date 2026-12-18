// <<portalwarp 배경>>의 차원문을 빠져나가는 일렁이는 전환.
// 지금 화면을 한 장 잡아 맨 위 캔버스에 띄우고, 셰이더(BeforeJam/VN/PortalWarp)로 물결처럼 일렁이며 가운데로 돌아 빨려 들어가듯 흐리게 한다.
// 가장 흐린 때에 배경을 바꾸고, 새 배경 그림에 같은 셰이더를 걸어 일렁임 속에서 또렷해지게 한 뒤 잡은 화면을 걷는다.
// 화면을 흔들거나 번쩍이게 하지 않는다. 검게 덮지 않고 짙은 보랏빛으로만 흐려, 미니게임 들어갈 때의 검은 전환(ScreenFade)과 갈린다.
// 셰이더는 Assets/Art/Stage/VN/Resources/VnPortalWarp.shader 에 있고 Resources 로 불러 빌드에도 든다.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.VN
{
    public sealed class VnPortalWarp : MonoBehaviour
    {
        public const string ShaderResource = "VnPortalWarp";
        public const string ShaderName = "BeforeJam/VN/PortalWarp";
        /// <summary>빨려 들어가며 흐려지는 앞 절반의 초.</summary>
        public const float OutSeconds = 0.6f;
        /// <summary>새 화면이 또렷해지는 뒤 절반의 초.</summary>
        public const float InSeconds = 0.6f;
        // 뒤 절반에서 잡은 앞 화면이 걷히는 구간(뒤 절반의 비율).
        const float SnapshotFade = 0.4f;
        // 맨 위 캔버스의 차례. 엔딩 화면(30000)과 ScreenFade 보다 아래, VN 화면보다 위.
        const int OverlayOrder = 29000;
        // 일렁임 물결이 흐르는 빠르기(라디안/초).
        const float RippleSpeed = 9f;

        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int PhaseId = Shader.PropertyToID("_Phase");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int UVRectId = Shader.PropertyToID("_UVRect");

        /// <summary>전환 중이면 참.</summary>
        public bool Running { get; private set; }
        /// <summary>지금 일렁임의 세기. 0은 또렷함, 1은 가장 흐린 때.</summary>
        public float Strength { get; private set; }
        /// <summary>이번 전환에서 배경을 이미 바꿨으면 참.</summary>
        public bool Swapped { get; private set; }
        /// <summary>마지막 전환이 시작부터 끝까지 걸린 초(실제 시간).</summary>
        public float LastSeconds { get; private set; }

        float startedAt;
        GameObject overlay;
        Texture2D shot;
        Material snapMaterial;
        Material backMaterial;
        Image warpedBackground;
        Material backgroundBefore;
        readonly List<CanvasGroup> hidden = new List<CanvasGroup>();
        readonly List<float> hiddenAlpha = new List<float>();

        /// <summary>전환을 시작한다. 이미 하는 중이거나 셰이더가 없으면 배경만 바꾸고 거짓.</summary>
        public bool Begin(Image background, Action swap, IEnumerable<CanvasGroup> dialogue)
        {
            if (Running) return false;
            Shader shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null) shader = Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("VnPortalWarp: 셰이더 " + ShaderName + "가 없어 일렁임 없이 배경만 바꾼다", this);
                swap?.Invoke();
                return false;
            }
            pendingSwap = swap;
            StartCoroutine(Run(shader, background, swap, dialogue));
            return true;
        }

        Action pendingSwap;

        /// <summary>
        /// 하는 중인 전환을 끝 상태로 건너뛴다. 아직 배경을 바꾸지 않았으면 바꾸고, 잡은 화면과 일렁임을 걷고 대사 창을 되돌린다.
        /// 대사 창이 내려간 동안 넘김 입력이 오면 VisualNovelStage가 부른다. 하는 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public void Skip()
        {
            if (!Running) return;
            StopAllCoroutines();
            if (!Swapped)
            {
                pendingSwap?.Invoke();
                Swapped = true;
            }
            Strength = 0f;
            Cleanup();
            LastSeconds = Time.realtimeSinceStartup - startedAt;
            Running = false;
        }

        IEnumerator Run(Shader shader, Image background, Action swap, IEnumerable<CanvasGroup> dialogue)
        {
            Running = true;
            Swapped = false;
            Strength = 0f;
            startedAt = Time.realtimeSinceStartup;

            // 대사 창을 내린다. 끝나면 그 전의 투명도로 돌려놓는다.
            hidden.Clear();
            hiddenAlpha.Clear();
            if (dialogue != null)
            {
                foreach (CanvasGroup group in dialogue)
                {
                    if (group == null || hidden.Contains(group)) continue;
                    hidden.Add(group);
                    hiddenAlpha.Add(group.alpha);
                    group.alpha = 0f;
                }
            }

            // 대사 창이 내려간 화면을 한 장 잡는다. 게임 화면이 그려지지 않아 끝 프레임이 오지 않으면 짙은 빛깔 한 장으로 대신한다.
            shot = null;
            bool captured = false;
            StartCoroutine(Capture(() => captured = true));
            float waitUntil = Time.realtimeSinceStartup + 0.3f;
            while (!captured && Time.realtimeSinceStartup < waitUntil) yield return null;
            if (shot == null)
            {
                shot = new Texture2D(2, 2);
                Color fill = new Color(0.16f, 0.08f, 0.26f, 1f);
                shot.SetPixels(new[] { fill, fill, fill, fill });
                shot.Apply();
            }

            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            snapMaterial = new Material(shader);
            snapMaterial.SetFloat(AspectId, aspect);
            snapMaterial.SetVector(UVRectId, new Vector4(0f, 0f, 1f, 1f));
            RawImage snapshot = BuildOverlay(shot, snapMaterial);

            // 앞 절반: 지금 화면이 일렁이며 가운데로 빨려 들어가듯 흐려진다.
            float t = 0f;
            while (t < OutSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / OutSeconds);
                Strength = k * k; // 처음엔 느리게, 끝으로 갈수록 빨리 빨려 든다.
                Apply(snapMaterial, Strength);
                yield return null;
            }
            Strength = 1f;
            Apply(snapMaterial, 1f);

            // 가장 흐린 때에 배경을 바꾸고, 새 배경 그림에도 같은 일렁임을 가장 세게 건다.
            swap?.Invoke();
            Swapped = true;
            if (background != null && background.sprite != null)
            {
                warpedBackground = background;
                backgroundBefore = background.material == background.defaultMaterial ? null : background.material;
                backMaterial = new Material(shader);
                RectTransform rect = background.rectTransform;
                float backAspect = rect.rect.height > 0f ? rect.rect.width / rect.rect.height : aspect;
                backMaterial.SetFloat(AspectId, backAspect);
                Vector4 outer = UnityEngine.Sprites.DataUtility.GetOuterUV(background.sprite);
                backMaterial.SetVector(UVRectId, new Vector4(outer.x, outer.y, outer.z - outer.x, outer.w - outer.y));
                Apply(backMaterial, 1f);
                background.material = backMaterial;
            }

            // 뒤 절반: 새 화면이 일렁임 속에서 또렷해지고, 잡아 둔 앞 화면은 앞쪽에서 걷힌다.
            t = 0f;
            while (t < InSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / InSeconds);
                float ease = 1f - (1f - k) * (1f - k);
                Strength = 1f - ease;
                if (backMaterial != null) Apply(backMaterial, Strength);
                Apply(snapMaterial, 1f);
                if (snapshot != null)
                {
                    Color c = snapshot.color;
                    c.a = 1f - Mathf.Clamp01(k / SnapshotFade);
                    snapshot.color = c;
                }
                yield return null;
            }

            Strength = 0f;
            Cleanup();
            LastSeconds = Time.realtimeSinceStartup - startedAt;
            Running = false;
        }

        IEnumerator Capture(Action done)
        {
            yield return new WaitForEndOfFrame();
            // Linear 색 공간에서 CaptureScreenshotAsTexture 는 이미 sRGB 로 바뀐 화면 값을 선형 텍스처에 담아 준다.
            // 그대로 그리면 샘플할 때 풀리지 않고 출력 때 sRGB 로 한 번 더 바뀌어 허옇게 바랜다.
            // 같은 값을 sRGB 텍스처(linear: false)에 옮겨, 샘플할 때 선형으로 풀리게 한다.
            Texture2D raw = ScreenCapture.CaptureScreenshotAsTexture();
            shot = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, false, false);
            shot.wrapMode = raw.wrapMode;
            shot.filterMode = raw.filterMode;
            shot.SetPixels32(raw.GetPixels32());
            shot.Apply(false, false);
            Destroy(raw);
            done();
        }

        RawImage BuildOverlay(Texture texture, Material material)
        {
            overlay = new GameObject("Portal Warp", typeof(RectTransform));
            Canvas canvas = overlay.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = OverlayOrder;

            var go = new GameObject("Snapshot", typeof(RectTransform));
            go.transform.SetParent(overlay.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            RawImage image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.material = material;
            image.raycastTarget = false;
            return image;
        }

        static void Apply(Material material, float strength)
        {
            material.SetFloat(StrengthId, strength);
            material.SetFloat(PhaseId, Time.time * RippleSpeed);
        }

        void Cleanup()
        {
            if (warpedBackground != null && warpedBackground.material == backMaterial) warpedBackground.material = backgroundBefore;
            warpedBackground = null;
            backgroundBefore = null;
            if (overlay != null) Destroy(overlay);
            overlay = null;
            if (shot != null) Destroy(shot);
            shot = null;
            if (snapMaterial != null) Destroy(snapMaterial);
            snapMaterial = null;
            if (backMaterial != null) Destroy(backMaterial);
            backMaterial = null;
            for (int i = 0; i < hidden.Count; i++)
                if (hidden[i] != null) hidden[i].alpha = hiddenAlpha[i];
            hidden.Clear();
            hiddenAlpha.Clear();
        }

        // 꺼지거나 파괴되면 코루틴이 멈추므로, 여기서 걷고 기다리는 명령을 풀어 준다.
        void OnDisable()
        {
            Cleanup();
            Running = false;
        }
    }
}
