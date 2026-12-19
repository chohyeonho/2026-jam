// <<portalwarp 배경>>의 차원문을 빠져나가는 일렁이는 전환.
// 지금 화면을 한 장 잡아 맨 위 캔버스에 띄우고, 셰이더(BeforeJam/VN/PortalWarp)로 물결처럼 일렁이며 가운데로 돌아 빨려 들어가듯 흐리게 한다.
// 가장 흐린 때에 배경을 바꾸고, 새 배경 그림에 같은 셰이더를 걸어 일렁임 속에서 또렷해지게 한 뒤 잡은 화면을 걷는다.
// 화면을 흔들거나 번쩍이게 하지 않는다. 검게 덮지 않고 짙은 보랏빛으로만 흐려, 미니게임 들어갈 때의 검은 전환(ScreenFade)과 갈린다.
// 셰이더는 Assets/Art/Stage/VN/Resources/VnPortalWarp.shader 에 있고 Resources 로 불러 빌드에도 든다.
// 끝 처리는 Finish 한 곳에 모은다. 전환이 끝까지 가든, 눌러 건너뛰든(Skip), 중간에 예외가 나든, 꺼지든 Finish 가 불려
// 배경을 (아직 안 바꿨으면) 한 번만 바꾸고, 잡은 화면과 일렁임을 걷고, 대사 창을 되돌리고, Running 을 거짓으로 하고, 끝 신호(Begin 의 finished)를 한 번 보낸다.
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

        /// <summary>
        /// 시험용. 참이면 다음 전환에서 배경을 바꾼 바로 뒤에 예외를 한 번 던지고 거짓으로 돌아간다.
        /// 배경 바꾸기(swap) 안에서 예외가 나도 전환이 끝나고 대본이 다음 줄로 가는지 시험이 본다(NoUntieRealPlay).
        /// </summary>
        public static bool ThrowAfterNextSwapForTests;

        /// <summary>전환 중이면 참.</summary>
        public bool Running { get; private set; }
        /// <summary>지금 일렁임의 세기. 0은 또렷함, 1은 가장 흐린 때.</summary>
        public float Strength { get; private set; }
        /// <summary>이번 전환에서 배경을 이미 바꿨으면(바꾸기를 불렀으면) 참.</summary>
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
        Action pendingSwap;
        Action onFinished;
        readonly List<CanvasGroup> hidden = new List<CanvasGroup>();
        readonly List<float> hiddenAlpha = new List<float>();

        /// <summary>
        /// 전환을 시작한다. 이미 하는 중이거나 셰이더가 없으면 배경만 바꾸고 거짓.
        /// finished 는 이 전환이 어떻게 끝나든(끝까지, 건너뛰기, 예외, 꺼짐) 꼭 한 번 불린다. 참을 돌려준 뒤에만 기다리면 된다.
        /// </summary>
        public bool Begin(Image background, Action swap, IEnumerable<CanvasGroup> dialogue, Action finished = null)
        {
            if (Running)
            {
                Debug.LogWarning("VnPortalWarp: 전환이 이미 돌고 있어 일렁임 없이 배경만 바꾼다", this);
                InvokeSafely(swap);
                return false;
            }
            Shader shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null) shader = Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("VnPortalWarp: 셰이더 " + ShaderName + "가 없어 일렁임 없이 배경만 바꾼다", this);
                InvokeSafely(swap);
                return false;
            }

            Running = true;
            Swapped = false;
            Strength = 0f;
            startedAt = Time.realtimeSinceStartup;
            pendingSwap = swap;
            onFinished = finished;
            try
            {
                StartCoroutine(Run(shader, background, dialogue));
            }
            catch (Exception e)
            {
                // 꺼진 오브젝트라 코루틴을 못 띄우는 때 등. 배경만 바꾸고 바로 끝낸다.
                Debug.LogException(e, this);
                Finish(true);
                return false;
            }
            return true;
        }

        /// <summary>
        /// 하는 중인 전환을 끝 상태로 건너뛴다. 코루틴을 먼저 멈추고 Finish 로 끝낸다:
        /// 아직 배경을 바꾸지 않았으면 그때 한 번 바꾸고(이미 바꿨으면 다시 부르지 않는다), 잡은 화면과 일렁임을 걷고 대사 창을 되돌린다.
        /// 대사 창이 내려간 동안 넘김 입력이 오면 VisualNovelStage가 부른다. 하는 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public void Skip()
        {
            if (!Running) return;
            StopAllCoroutines();
            Finish(true);
        }

        IEnumerator Run(Shader shader, Image background, IEnumerable<CanvasGroup> dialogue)
        {
            // 여기서 예외가 나면 Unity 가 그 예외를 콘솔에 남기고, finally 의 Finish 가 전환을 끝낸다.
            try
            {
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
                SwapOnce();
                WarpBackground(shader, background, aspect);

                // 뒤 절반: 새 화면이 일렁임 속에서 또렷해지고, 잡아 둔 앞 화면은 앞쪽에서 걷힌다.
                t = 0f;
                while (t < InSeconds)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / InSeconds);
                    float ease = 1f - (1f - k) * (1f - k);
                    Strength = 1f - ease;
                    if (backMaterial != null) Apply(backMaterial, Strength);
                    if (snapMaterial != null) Apply(snapMaterial, 1f);
                    if (snapshot != null)
                    {
                        Color c = snapshot.color;
                        c.a = 1f - Mathf.Clamp01(k / SnapshotFade);
                        snapshot.color = c;
                    }
                    yield return null;
                }
            }
            finally
            {
                Finish(true);
            }
        }

        // 배경 바꾸기를 이번 전환에서 한 번만 부른다. 부르기 전에 Swapped 를 참으로 해, 안에서 예외가 나도 다시 부르지 않는다.
        void SwapOnce()
        {
            if (Swapped) return;
            Swapped = true;
            Action swap = pendingSwap;
            pendingSwap = null;
            InvokeSafely(swap);
        }

        void InvokeSafely(Action swap)
        {
            try
            {
                swap?.Invoke();
                if (ThrowAfterNextSwapForTests)
                {
                    ThrowAfterNextSwapForTests = false;
                    throw new InvalidOperationException("VnPortalWarp: 시험이 일부러 던진 예외(배경을 바꾼 바로 뒤)");
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        // 새 배경 그림에 일렁임을 건다. 여기서 예외가 나면 남기고 일렁임 없이 간다(배경은 이미 바뀌었다).
        void WarpBackground(Shader shader, Image background, float aspect)
        {
            try
            {
                if (background == null || background.sprite == null) return;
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
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
        }

        /// <summary>
        /// 전환의 끝 처리 한 곳. 하는 중이 아니면 아무것도 하지 않는다(그래서 몇 번 불려도 한 번만 끝난다).
        /// swap 이 참이면 아직 안 바꾼 배경을 바꾼다. 무엇이 예외를 내도 Running 은 거짓이 되고 끝 신호는 간다.
        /// </summary>
        void Finish(bool swap)
        {
            if (!Running) return;
            try
            {
                if (swap) SwapOnce();
                Strength = 0f;
                Cleanup();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
            }
            finally
            {
                LastSeconds = Time.realtimeSinceStartup - startedAt;
                pendingSwap = null;
                Running = false;
                Action done = onFinished;
                onFinished = null;
                if (done != null)
                {
                    try { done(); }
                    catch (Exception e) { Debug.LogException(e, this); }
                }
            }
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

        // 대사 창부터 되돌리고(가장 먼저, 창이 숨은 채 남지 않게), 그다음 잡은 화면과 일렁임을 걷는다.
        void Cleanup()
        {
            for (int i = 0; i < hidden.Count; i++)
                if (hidden[i] != null) hidden[i].alpha = hiddenAlpha[i];
            hidden.Clear();
            hiddenAlpha.Clear();
            if (overlay != null) Destroy(overlay);
            overlay = null;
            if (warpedBackground != null && warpedBackground.material == backMaterial) warpedBackground.material = backgroundBefore;
            warpedBackground = null;
            backgroundBefore = null;
            if (shot != null) Destroy(shot);
            shot = null;
            if (snapMaterial != null) Destroy(snapMaterial);
            snapMaterial = null;
            if (backMaterial != null) Destroy(backMaterial);
            backMaterial = null;
        }

        // 꺼지거나 파괴되면 코루틴이 멈추므로, 여기서 걷고 기다리는 명령을 풀어 준다(끝 신호를 보낸다).
        // 꺼지는 때(씬을 내릴 때 등)에는 예전처럼 배경을 바꾸지 않는다.
        void OnDisable()
        {
            Finish(false);
        }
    }
}
