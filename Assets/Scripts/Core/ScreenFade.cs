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

        /// <summary>검은 판이 화면에 올라와 있으면 참(어두워지는 중, 다 덮인 때, 걷히는 중). 다 걷히면 거짓.</summary>
        public static bool IsCovering => instance != null && instance.cover != null && instance.cover.enabled;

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
        }

        /// <summary>화면을 어둡게 한다. 끝나면 onDone을 부르고 Task가 끝난다.</summary>
        public Task FadeOut(Action onDone = null) => FadeTo(1f, onDone);

        /// <summary>화면을 밝게 한다. 끝나면 onDone을 부르고 Task가 끝난다.</summary>
        public Task FadeIn(Action onDone = null) => FadeTo(0f, onDone);

        Task FadeTo(float alpha, Action onDone)
        {
            var done = new TaskCompletionSource<bool>();

            // 앞 페이드는 끝으로 보내 그 Task도 끝나게 한다.
            if (tween != null && tween.IsActive())
            {
                tween.Kill(true);
            }

            cover.enabled = true;
            cover.raycastTarget = true; // 페이드 중에는 아래 UI를 누르지 못한다.

            tween = DOTween.To(() => cover.color.a, SetAlpha, alpha, FadePauseSettings.Current.FadeDuration)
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
