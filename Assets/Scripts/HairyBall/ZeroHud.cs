// 영점 찾기 결과를 화면 글로 보인다: "영점 N개, 지수 합 +S".
// 글은 TextMeshPro(TMP_Text)이고 글꼴은 프로젝트 기본(Galmuri11)을 그대로 쓴다.
using TMPro;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public class ZeroHud : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] ZeroFinder finder;

        public void Init(ZeroFinder finder)
        {
            if (this.finder != null) this.finder.Found -= Refresh;
            this.finder = finder;
            if (finder != null) finder.Found += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (finder != null) finder.Found -= Refresh;
        }

        public void Refresh()
        {
            if (label == null || finder == null) return;
            label.text = Format(finder.ZeroCount, finder.IndexSum);
        }

        public static string Format(int count, int indexSum)
        {
            string sumText = indexSum >= 0 ? "+" + indexSum : indexSum.ToString();
            return $"영점 {count}개, 지수 합 {sumText}";
        }
    }
}
