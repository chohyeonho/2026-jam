using System;
using System.Collections.Generic;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대사 한 줄이 대사 창 너비를 넘칠 때 문장 끝에서 줄을 바꾼다. 셈만 한다(그리는 것은 DialogueSentenceWrap).
    /// 문장 끝은 . ! ? … 와 그 뒤의 닫는 따옴표나 괄호이고, 그 뒤 띄어쓰기 한 칸을 줄바꿈으로 바꾼다.
    /// 그래도 한 줄에 들지 않는 줄(문장 하나가 두 줄로 넘치는 줄)은 그 안의 쉼표 뒤에서 바꾼다:
    /// 쉼표 뒤 띄어쓰기 한 칸을 줄바꿈으로 바꾸어 두 줄이 다 한 줄씩에 드는 쉼표 가운데, 두 줄 길이가 가장 비슷한 것을 고른다.
    /// 그런 쉼표가 없으면(쉼표가 없거나, 어디서 나눠도 한쪽이 넘치면) 그 줄은 그대로 두어 그리는 쪽(TMP)이 끊는다.
    /// 어느 쪽이든 띄어쓰기 한 칸을 줄바꿈 한 자로 바꾸므로 글자 수가 바뀌지 않아, 한 자씩 보이는 연출의 보이는 글자 수가 그대로 맞는다.
    /// </summary>
    public static class DialogueWrap
    {
        const string SentenceEnds = ".!?…。！？";
        const string Closers = "\"'”’」』)）]";
        const string Commas = ",，、";

        /// <param name="text">대사 글.</param>
        /// <param name="fits">글이 대사 창 한 줄에 다 들어가는지 재는 함수.</param>
        /// <returns>
        /// 한 줄에 들어가거나, 이미 줄바꿈이 든 글은 그대로.
        /// 아니면 한 줄에 들어가는 만큼의 문장을 한 줄에 두고, 넘치는 문장 앞에서 줄을 바꾼 글.
        /// 그래도 넘치는 줄은 쉼표에서 두 줄로 나눈다(두 줄 길이는 글자 수로 견준다).
        /// </returns>
        public static string Wrap(string text, Func<string, bool> fits)
        {
            return Wrap(text, fits, null);
        }

        /// <param name="text">대사 글.</param>
        /// <param name="fits">글이 대사 창 한 줄에 다 들어가는지 재는 함수.</param>
        /// <param name="measure">글 한 줄의 그려지는 너비를 재는 함수. 쉼표에서 나눈 두 줄의 길이를 견줄 때 쓴다. null이면 글자 수로 견준다.</param>
        public static string Wrap(string text, Func<string, bool> fits, Func<string, float> measure)
        {
            if (string.IsNullOrEmpty(text) || fits == null) return text;
            if (text.IndexOf('\n') >= 0) return text;
            if (fits(text)) return text;

            char[] chars = text.ToCharArray();
            List<int> breaks = BreakPoints(text);
            if (breaks.Count > 0)
            {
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
            }

            // 문장 단위로 나눈 뒤에도 한 줄에 들지 않는 줄은 쉼표에서 나눈다.
            int start = 0;
            for (int i = 0; i <= chars.Length; i++)
            {
                if (i < chars.Length && chars[i] != '\n') continue;
                int comma = CommaBreak(text, start, i, fits, measure);
                if (comma >= 0) chars[comma] = '\n';
                start = i + 1;
            }
            return new string(chars);
        }

        /// <summary>
        /// text의 [start, end) 한 줄이 넘칠 때, 줄바꿈으로 바꿀 쉼표 뒤 띄어쓰기 칸의 자리. 바꿀 것이 없으면 -1.
        /// 두 줄이 다 한 줄씩에 드는 쉼표 가운데 두 줄 길이의 차가 가장 작은 것(같으면 앞의 것).
        /// </summary>
        public static int CommaBreak(string text, int start, int end, Func<string, bool> fits, Func<string, float> measure)
        {
            if (string.IsNullOrEmpty(text) || fits == null || end - start < 3) return -1;
            string whole = text.Substring(start, end - start);
            if (fits(whole.TrimEnd())) return -1;
            int best = -1;
            float bestGap = float.MaxValue;
            for (int i = start + 1; i < end - 1; i++)
            {
                if (text[i] != ' ' || text[i + 1] == ' ') continue;
                int j = i - 1;
                while (j >= start && Closers.IndexOf(text[j]) >= 0) j--;
                if (j < start || Commas.IndexOf(text[j]) < 0) continue;
                string first = text.Substring(start, i - start).TrimEnd();
                string second = text.Substring(i + 1, end - i - 1).TrimEnd();
                if (first.Length == 0 || second.Length == 0) continue;
                if (!fits(first) || !fits(second)) continue;
                float gap = measure != null ? Math.Abs(measure(first) - measure(second)) : Math.Abs(first.Length - second.Length);
                if (gap < bestGap) { bestGap = gap; best = i; }
            }
            return best;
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
