using System;
using System.Collections.Generic;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대사 한 줄이 대사 창 너비를 넘칠 때 문장 끝에서 줄을 바꾼다. 셈만 한다(그리는 것은 DialogueSentenceWrap).
    /// 문장 끝은 . ! ? … 와 그 뒤의 닫는 따옴표나 괄호이고, 그 뒤 띄어쓰기 한 칸을 줄바꿈으로 바꾼다.
    /// 그래서 글자 수가 바뀌지 않아, 한 자씩 보이는 연출의 보이는 글자 수가 그대로 맞는다.
    /// </summary>
    public static class DialogueWrap
    {
        const string SentenceEnds = ".!?…。！？";
        const string Closers = "\"'”’」』)）]";

        /// <param name="text">대사 글.</param>
        /// <param name="fits">글이 대사 창 한 줄에 다 들어가는지 재는 함수.</param>
        /// <returns>
        /// 한 줄에 들어가거나, 문장이 하나뿐이거나, 이미 줄바꿈이 든 글은 그대로.
        /// 아니면 한 줄에 들어가는 만큼의 문장을 한 줄에 두고, 넘치는 문장 앞에서 줄을 바꾼 글.
        /// 문장 하나가 한 줄보다 길면 그 줄은 그대로 두어, 그리는 쪽(TMP)이 띄어쓰기 자리에서 끊는다.
        /// </returns>
        public static string Wrap(string text, Func<string, bool> fits)
        {
            if (string.IsNullOrEmpty(text) || fits == null) return text;
            if (text.IndexOf('\n') >= 0) return text;
            if (fits(text)) return text;
            List<int> breaks = BreakPoints(text);
            if (breaks.Count == 0) return text;

            char[] chars = text.ToCharArray();
            int lineStart = 0;
            int pending = -1;
            for (int k = 0; k <= breaks.Count; k++)
            {
                int end = k < breaks.Count ? breaks[k] : text.Length;
                string line = text.Substring(lineStart, end - lineStart).TrimEnd();
                if (pending >= 0 && !fits(line))
                {
                    chars[pending] = '\n';
                    lineStart = pending + 1;
                }
                pending = end;
            }
            return new string(chars);
        }

        /// <summary>줄을 바꿀 수 있는 자리: 문장 끝 뒤, 다음 문장 바로 앞의 띄어쓰기 칸.</summary>
        public static List<int> BreakPoints(string text)
        {
            var found = new List<int>();
            if (string.IsNullOrEmpty(text)) return found;
            for (int i = 1; i < text.Length - 1; i++)
            {
                if (text[i] != ' ' || text[i + 1] == ' ') continue;
                int j = i - 1;
                while (j >= 0 && text[j] == ' ') j--;
                while (j >= 0 && Closers.IndexOf(text[j]) >= 0) j--;
                if (j >= 0 && SentenceEnds.IndexOf(text[j]) >= 0) found.Add(i);
            }
            return found;
        }
    }
}
