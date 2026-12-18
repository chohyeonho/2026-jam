// 씬에 HairyBallBrush가 있으면 얼굴 달린 빗 커서와 감정 반응, 빗질 소리를 만들어 붙인다.
// 처음 씬이 열린 뒤와 씬이 열릴 때마다 보니, 퍼즐 씬이 VNMain에 덧붙어 열려도 붙는다. 이미 붙은 브러시에는 다시 붙이지 않는다.
// 빗 오브젝트는 브러시의 씬에 두어, 그 씬이 닫히면 함께 사라지고 시스템 커서도 되돌아온다.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall.Comb
{
    public static class CombBootstrap
    {
        const int SortingOrder = 500;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AfterSceneLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachAll();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachAll();

        /// <summary>빗이 붙지 않은 HairyBallBrush마다 빗을 하나 붙인다. 붙인 수를 돌려준다.</summary>
        public static int AttachAll()
        {
            int made = 0;
            HairyBallBrush[] brushes = Object.FindObjectsByType<HairyBallBrush>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            CombCursor[] combs = Object.FindObjectsByType<CombCursor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (HairyBallBrush brush in brushes)
            {
                bool has = false;
                foreach (CombCursor c in combs)
                    if (c != null && c.Brush == brush) { has = true; break; }
                if (has) continue;
                Attach(brush);
                made++;
            }
            return made;
        }

        static void Attach(HairyBallBrush brush)
        {
            var root = new GameObject("Comb Overlay (HairyBall)", typeof(RectTransform));
            if (brush.gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(root, brush.gameObject.scene);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            canvas.pixelPerfect = true;
            var rect = (RectTransform)root.transform;
            var cursor = root.AddComponent<CombCursor>();
            cursor.Init(brush, rect);
            var reactions = root.AddComponent<CombReactions>();
            reactions.Init(cursor, brush, rect);
            root.AddComponent<CombSound>().Init(brush);
            root.AddComponent<CombSpark>().Init(brush);
        }
    }
}
