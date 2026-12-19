using System;
using System.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeforeJam.Core
{
    /// <summary>
    /// 화면 전체를 덮는 페이드. 실행 때 스스로 DontDestroyOnLoad 오브젝트와 맨 위 캔버스를 만든다.
    /// 페이드는 시간 배율과 상관없이(unscaled) 돈다. 값은 FadePauseSettings에서 읽는다.
    /// </summary>
    public sealed class ScreenFade : MonoBehaviour
    {
        static ScreenFade instance;

        Image cover;
        Tween tween;
        bool loading;

        /// <summary>하나뿐인 페이드. 없으면 지금 만든다.</summary>
        public static ScreenFade Instance
        {
            get
            {
                EnsureCreated();
                return instance;
            }
        }

        /// <summary>LoadScene이 어둡게, 로드, 밝게를 도는 중이면 참.</summary>
        public static bool IsLoading => instance != null && instance.loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            EnsureCreated();
        }

        static void EnsureCreated()
        {
            if (instance != null)
            {
                return;
            }

            var go = new GameObject("[ScreenFade]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ScreenFade>();
            instance.Build(FadePauseSettings.Current);
        }

        void Build(FadePauseSettings settings)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = settings.FadeSortingOrder;
            gameObject.AddComponent<GraphicRaycaster>();

            var coverObject = new GameObject("Cover", typeof(RectTransform));
            coverObject.transform.SetParent(transform, false);
            var rect = (RectTransform)coverObject.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            cover = coverObject.AddComponent<Image>();
            Color color = settings.FadeColor;
            color.a = 0f;
            cover.color = color;
            cover.raycastTarget = false;
            cover.enabled = false;

            BuildBackdropCamera();
        }

        /// <summary>장면을 바꾸는 동안 늘 그리는 카메라. 없으면 앞 장면 카메라가 꺼지고 새 장면 카메라가 켜지기 전 프레임에
        /// 그리는 카메라가 하나도 없어, 편집기는 'Display 1 No cameras rendering'을 띄우고 빌드는 깜빡인다.</summary>
        public Camera Backdrop { get; private set; }

        /// <summary>
        /// 이 DontDestroyOnLoad 오브젝트 아래에 검은 바탕만 그리는 카메라를 둔다. 아무 층도 비추지 않고(culling mask 없음),
        /// 가장 낮은 depth라 다른 카메라가 있는 프레임에는 그 카메라들이 위에 그리고, 없는 프레임에만 검은 화면이 남는다.
        /// 오디오 리스너도 MainCamera 태그도 두지 않아 소리와 Camera.main을 건드리지 않는다. 암전 덮개는 Overlay 캔버스라 이 위에 그린다.
        /// </summary>
        void BuildBackdropCamera()
        {
            var cameraObject = new GameObject("Backdrop Camera");
            cameraObject.transform.SetParent(transform, false);
            var cam = cameraObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
            cam.depth = BackdropDepth;
            cam.orthographic = true;
            cam.useOcclusionCulling = false;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.targetDisplay = 0;
            Backdrop = cam;
        }

        /// <summary>바탕 카메라의 depth. 어느 장면 카메라보다 먼저 그린다.</summary>
        public const float BackdropDepth = -100f;

        /// <summary>화면을 어둡게 한다. 끝나면 onDone을 부르고 Task가 끝난다.</summary>
        public Task FadeOut(Action onDone = null) => FadeTo(1f, onDone);

        /// <summary>화면을 밝게 한다. 끝나면 onDone을 부르고 Task가 끝난다.</summary>
        public Task FadeIn(Action onDone = null) => FadeTo(0f, onDone);

        /// <summary>화면을 seconds초 동안 어둡게 한다. 암전 전환(VisualNovelStage.Blackout)이 짧은 길이로 쓴다.</summary>
        public Task FadeOut(float seconds) => FadeTo(1f, null, seconds);

        /// <summary>화면을 seconds초 동안 밝게 한다. 암전 전환(VisualNovelStage.Blackout)이 짧은 길이로 쓴다.</summary>
        public Task FadeIn(float seconds) => FadeTo(0f, null, seconds);

        /// <summary>HoldDark로 어두운 채 두어, 다음 FadeInHeld를 기다리는 중이면 참.</summary>
        public bool IsHeldDark => heldDark;

        /// <summary>화면이 다 덮여 있으면 참(페이드가 도는 중이 아니고 덮개가 다 어둡다).</summary>
        public bool IsDark => cover != null && cover.enabled && cover.color.a >= 1f && (tween == null || !tween.IsActive());

        // HoldDark로 어두운 채 둔 화면. 다음 FadeInHeld가 밝게 한다. 다른 페이드가 오면 그것을 따르고 풀린다.
        bool heldDark;

        /// <summary>
        /// 어두운 화면을 밝히지 않고 그대로 둔다. 밝히는 것은 다음 FadeInHeld(VN에서는 다음 대사 줄이 뜰 때)다.
        /// 어두운 동안 대본의 다음 명령(배경, 초상)이 화면을 갈아 두어, 앞 화면이 다시 보이지 않는다.
        /// </summary>
        public void HoldDark()
        {
            heldDark = true;
        }

        /// <summary>HoldDark로 어두운 채 둔 화면이면 밝게 한다. 아니면 아무것도 하지 않는다.</summary>
        public static void FadeInHeld()
        {
            if (instance == null || !instance.heldDark) return;
            _ = instance.FadeIn();
        }

        Task FadeTo(float alpha, Action onDone) => FadeTo(alpha, onDone, FadePauseSettings.Current.FadeDuration);

        Task FadeTo(float alpha, Action onDone, float seconds)
        {
            var done = new TaskCompletionSource<bool>();
            heldDark = false;

            // 앞 페이드는 끝으로 보내 그 Task도 끝나게 한다.
            if (tween != null && tween.IsActive())
            {
                tween.Kill(true);
            }

            cover.enabled = true;
            cover.raycastTarget = true; // 페이드 중에는 아래 UI를 누르지 못한다.

            tween = DOTween.To(() => cover.color.a, SetAlpha, alpha, Mathf.Max(0f, seconds))
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    tween = null;
                    SetAlpha(alpha);
                    if (alpha <= 0f)
                    {
                        cover.raycastTarget = false;
                        cover.enabled = false;
                    }

                    onDone?.Invoke();
                    done.TrySetResult(true);
                });

            return done.Task;
        }

        void SetAlpha(float alpha)
        {
            Color color = cover.color;
            color.a = alpha;
            cover.color = color;
        }

        /// <summary>어둡게, 씬 로드(Single), 밝게. name은 씬 이름이나 빌드 목록의 경로.</summary>
        public static void LoadScene(string name)
        {
            _ = LoadSceneAsync(name);
        }

        /// <summary>LoadScene과 같고, 밝게까지 끝나면 Task가 끝난다.</summary>
        public static async Task LoadSceneAsync(string name)
        {
            ScreenFade fade = Instance;
            if (fade.loading)
            {
                Debug.LogWarning($"ScreenFade: 씬을 넘기는 중이라 '{name}'은 열지 않는다.");
                return;
            }

            fade.loading = true;
            try
            {
                await fade.FadeOut();

                AsyncOperation load = SceneManager.LoadSceneAsync(name, LoadSceneMode.Single);
                if (load == null)
                {
                    Debug.LogError($"ScreenFade: 씬 '{name}'을 열지 못했다. 빌드 목록에 넣었는지 본다.");
                }
                else
                {
                    await WhenDone(load);
                }

                await fade.FadeIn();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                fade.loading = false;
            }
        }

        /// <summary>AsyncOperation이 끝나면 끝나는 Task.</summary>
        public static Task WhenDone(AsyncOperation operation)
        {
            var done = new TaskCompletionSource<bool>();
            if (operation == null || operation.isDone)
            {
                done.TrySetResult(true);
            }
            else
            {
                operation.completed += _ => done.TrySetResult(true);
            }

            return done.Task;
        }

        void OnDestroy()
        {
            if (tween != null && tween.IsActive())
            {
                tween.Kill();
            }

            if (instance == this)
            {
                instance = null;
            }
        }
    }
}
