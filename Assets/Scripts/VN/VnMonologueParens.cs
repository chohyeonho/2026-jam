using System.Collections.Generic;
using Yarn.Markup;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대본에서 #monologue 꼬리표가 붙은 줄(이정의 독백)은 화면에 대사 글 양 끝에 괄호를 붙여 보인다. 예: (알겠어요. 바로 갈게요.)
    /// 대본의 글과 화자 이름은 그대로이고, 이 줄을 대사 창(LinePresenter)이 받기 전에 줄의 글(line.Text)만 바꾼다.
    /// 그래서 글자가 한 자씩 나오는 연출은 괄호까지 한 글로 받아, 여는 괄호가 맨 처음, 닫는 괄호가 맨 끝에 나온다.
    /// 이미 '('로 시작하고 ')'로 끝나는 줄에는 겹쳐 붙이지 않는다.
    /// VisualNovelStage가 Awake에서 붙인다. 대사 표시기 목록에서 대사 창보다 앞에 선다. 셈은 줄이 올 때만 한다.
    /// </summary>
    public sealed class VnMonologueParens : DialoguePresenterBase
    {
        /// <summary>독백 줄의 꼬리표(대본에는 #monologue 로 쓴다).</summary>
        public const string Tag = "monologue";

        public void Init(DialogueRunner runner)
        {
            if (runner == null) return;
            var presenters = new List<DialoguePresenterBase> { this };
            foreach (DialoguePresenterBase p in runner.DialoguePresenters)
            {
                if (p != null && p != this) presenters.Add(p);
            }
            runner.DialoguePresenters = presenters;
        }

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            // DialogueRunner는 표시기를 목록 차례로 불러, 대사 창과 선택지 창은 이 뒤에 바뀐 글을 받는다.
            if (line != null && IsMonologue(line.Metadata)) line.Text = Wrap(line.Text);
            return YarnTask.CompletedTask;
        }

        /// <summary>줄의 꼬리표 가운데 monologue가 있는가.</summary>
        public static bool IsMonologue(string[] metadata)
        {
            if (metadata == null) return false;
            foreach (string tag in metadata)
            {
                if (tag == null) continue;
                string t = tag.Trim().TrimStart('#');
                if (t == Tag) return true;
            }
            return false;
        }

        /// <summary>
        /// 화자 이름 뒤의 대사 글을 괄호로 감싼다. 이미 괄호로 감싸여 있거나 글이 없으면 그대로 돌려준다.
        /// 화자 이름 칸(character)은 괄호 앞에서 끝나 그대로다. 독백 줄에는 다른 꾸밈 표시가 없어 다른 칸의 자리는 옮기지 않는다.
        /// </summary>
        public static MarkupParseResult Wrap(MarkupParseResult text)
        {
            string plain = text.Text ?? "";
            int start = 0;
            if (text.TryGetAttributeWithName("character", out MarkupAttribute character))
                start = character.Position + character.Length;
            if (start < 0) start = 0;
            if (start > plain.Length) start = plain.Length;

            int first = start;
            while (first < plain.Length && char.IsWhiteSpace(plain[first])) first++;
            int end = plain.Length;
            while (end > first && char.IsWhiteSpace(plain[end - 1])) end--;
            if (first >= end) return text;
            if (plain[first] == '(' && plain[end - 1] == ')') return text;

            string wrapped = plain.Substring(0, first) + "(" + plain.Substring(first, end - first) + ")" + plain.Substring(end);
            return new MarkupParseResult(wrapped, new List<MarkupAttribute>(text.Attributes));
        }
    }
}
