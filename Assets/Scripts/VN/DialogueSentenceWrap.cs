using TMPro;
using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대사 글(TMP)에 붙어, 글이 바뀌면 그려지기 바로 앞에 문장 단위 줄바꿈과, 두 줄로 넘치는 줄의 쉼표 줄바꿈(DialogueWrap)을 넣는다.
    /// 독백 괄호(VnMonologueParens)는 대사 창이 줄을 받기 전에 붙으므로, 괄호까지 붙은 글로 잰다.
    /// 대본의 글은 그대로이고 화면에 그리는 글만 바뀐다.
    /// 끝난 글 전체로 줄을 잡고 띄어쓰기 한 칸을 줄바꿈 한 자로 바꾸므로 글자 수가 같아,
    /// 한 자씩 보이는 연출(보이는 글자 수만 늘린다)에서 글자가 다음 줄로 튀지 않는다.
    /// VisualNovelStage가 대사 창(LinePresenter)의 글에 붙인다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialogueSentenceWrap : MonoBehaviour
    {
        TMP_Text label;
        string seen;
        float seenWidth;

        void OnEnable()
        {
            label = GetComponent<TMP_Text>();
            Canvas.preWillRenderCanvases += Apply;
        }

        void OnDisable()
        {
            Canvas.preWillRenderCanvases -= Apply;
        }

        /// <summary>지금 글에 줄바꿈을 넣는다. 글도 너비도 그대로면 아무것도 하지 않는다.</summary>
        public void Apply()
        {
            if (label == null) return;
            float width = label.rectTransform.rect.width;
            if (width <= 0f) return;
            string now = label.text;
            if (now == seen && Mathf.Approximately(width, seenWidth)) return;

            // 문장 끝에서 나누고, 그래도 두 줄로 넘치는 줄은 쉼표에서 나눈다. 쉼표가 여럿이면 그려지는 너비로 두 줄이 가장 비슷한 쉼표를 고른다.
            string wrapped = DialogueWrap.Wrap(now, s => label.GetPreferredValues(s).x <= width + 0.5f, s => label.GetPreferredValues(s).x);
            // 너비를 재느라 TMP 안의 글이 바뀌었을 수 있어, 같은 글이어도 다시 넣는다. 보이는 글자 수는 지킨다.
            int visible = label.maxVisibleCharacters;
            label.SetText(wrapped);
            label.maxVisibleCharacters = visible;
            seen = wrapped;
            seenWidth = width;
        }
    }
}
