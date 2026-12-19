using TMPro;
using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 엔딩 화면의 끝 자막. 맨 위에 THE END(메인화면 제목과 같은 글꼴, 크게), 그 아래에 크레딧 이름을 줄마다 하나씩 왼쪽 정렬로 두고,
    /// 화면 아래 밖에서 나와 화면 위 밖으로 사라질 때까지 일정한 빠르기로 저절로 올린다(실제 시간, Time.unscaledTime).
    /// THE END 와 첫 이름 줄 사이는 화면 높이의 몫만큼 비워, THE END 가 먼저 혼자 올라오고 이름들이 뒤에 따로 올라오게 한다.
    /// 글, 이름, 시간, 간격, 자리는 VnEndingSettings 한 곳에서 정한다. VisualNovelStage.ShowEndScreen이 엔딩 화면에 붙이고,
    /// 다 지나갈 때까지(Done) 엔딩 화면을 닫는 입력을 받지 않는다.
    /// </summary>
    public sealed class VnCreditsRoll : MonoBehaviour
    {
        // 글 줄의 가로 칸(캔버스 단위). 줄바꿈 없이 한 줄에 다 들어가게 넉넉히 둔다.
        const float LineWidth = 1600f;
        // THE END 칸의 높이는 글자 크기의 이 배수.
        const float TitleLine = 1.2f;
        // 그림 위에서 읽히게 까는 어두운 테두리의 두께와 오른쪽 아래로 떨어진 그림자의 거리. 글자 크기에 대한 몫.
        // 그림자 몫은 메인화면 제목(크기 150에 14)과 같다.
        const float EdgeShare = 0.04f;
        const float ShadowShare = 0.09f;
        // 제목의 자간(메인화면 제목과 같다).
        const float TitleSpacing = 3f;

        static readonly Vector2[] EdgeDirections =
        {
            new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f),
            new Vector2(-0.7f, -0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, 0.7f),
        };

        RectTransform area;
        RectTransform content;
        RectTransform names;
        float startedAt;
        float duration;
        float gapShare;
        float leftShare;
        float titleHeight;
        float namesHeight;

        /// <summary>THE END 부터 마지막 이름까지 다 화면 위로 지나갔으면 참.</summary>
        public bool Done => Time.unscaledTime >= startedAt + duration;

        /// <summary>올라가기 시작한 뒤 elapsed초에 자막 맨 위가 화면 아래 끝에서 올라와 있는 높이.
        /// 0초에는 0(자막이 다 화면 아래 밖), duration초에는 화면 높이와 자막 높이의 합(자막이 다 화면 위 밖). 그 사이는 일정한 빠르기.</summary>
        public static float Rise(float elapsed, float duration, float screenHeight, float contentHeight)
        {
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            return t * (screenHeight + contentHeight);
        }

        /// <summary>parent(엔딩 화면 캔버스) 위에 끝 자막을 만들고 곧바로 올리기 시작한다.
        /// font는 메인화면 제목 글꼴. settings가 없으면 VnEndingSettings의 기본값을 쓴다.</summary>
        public static VnCreditsRoll Add(Transform parent, VnEndingSettings settings, TMP_FontAsset font)
        {
            string title = settings != null ? settings.CreditsTitle : VnEndingSettings.DefaultCreditsTitle;
            string[] lines = settings != null ? settings.CreditNames : VnEndingSettings.DefaultCreditNames;
            float titleSize = settings != null ? settings.CreditsTitleSize : VnEndingSettings.DefaultCreditsTitleSize;
            float nameSize = settings != null ? settings.CreditsNameSize : VnEndingSettings.DefaultCreditsNameSize;
            float nameLine = settings != null ? settings.CreditsNameLine : VnEndingSettings.DefaultCreditsNameLine;
            if (lines == null) lines = new string[0];

            var go = new GameObject("Credits", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var areaRect = (RectTransform)go.transform;
            Stretch(areaRect, Vector2.zero);
            var roll = go.AddComponent<VnCreditsRoll>();
            roll.area = areaRect;
            roll.startedAt = Time.unscaledTime;
            roll.duration = Mathf.Max(0.1f, settings != null ? settings.CreditsDuration : VnEndingSettings.DefaultCreditsDuration);
            roll.gapShare = Mathf.Max(0f, settings != null ? settings.CreditsGap : VnEndingSettings.DefaultCreditsGap);
            roll.leftShare = settings != null ? settings.CreditsLeft : VnEndingSettings.DefaultCreditsLeft;

            // 자막 전체. 왼쪽 위 끝을 화면 왼쪽 아래에 두고 위로 올린다.
            roll.content = MakeBox(areaRect, "Roll", new Vector2(0f, 0f));
            roll.titleHeight = string.IsNullOrEmpty(title) ? 0f : titleSize * TitleLine;
            if (roll.titleHeight > 0f)
                AddLine(roll.content, "The End", title, font, titleSize, 0f, roll.titleHeight, TitleSpacing);

            roll.names = MakeBox(roll.content, "Names", new Vector2(0f, 1f));
            float lineHeight = nameSize * nameLine;
            int count = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrEmpty(lines[i])) continue;
                AddLine(roll.names, "Name " + (i + 1), lines[i], font, nameSize, count * lineHeight, lineHeight, 0f);
                count++;
            }
            roll.namesHeight = count * lineHeight;
            roll.names.sizeDelta = new Vector2(LineWidth, roll.namesHeight);

            roll.Place();
            return roll;
        }

        void Update()
        {
            Place();
        }

        // 화면 크기는 캔버스가 정하므로 매 프레임 지금 크기로 간격, 왼쪽 여백, 높이를 센다.
        void Place()
        {
            if (area == null || content == null) return;
            Rect screen = area.rect;
            float gap = gapShare * screen.height;
            if (names != null) names.anchoredPosition = new Vector2(0f, -(titleHeight + gap));
            float contentHeight = titleHeight + (namesHeight > 0f ? gap + namesHeight : 0f);
            content.sizeDelta = new Vector2(LineWidth, contentHeight);
            float rise = Rise(Time.unscaledTime - startedAt, duration, screen.height, contentHeight);
            content.anchoredPosition = new Vector2(leftShare * screen.width, rise);
        }

        // 왼쪽 위 끝이 기준인 칸. anchor는 부모에서 붙는 점(자막 전체는 부모의 왼쪽 아래, 이름 묶음은 자막의 왼쪽 위).
        static RectTransform MakeBox(Transform parent, string name, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(LineWidth, 0f);
            return rect;
        }

        // 글 한 줄. 부모의 위 끝에서 top만큼 내려 두고, 뒤에 어두운 테두리와 그림자를 같은 글로 깐다.
        static void AddLine(RectTransform parent, string name, string text, TMP_FontAsset font, float size, float top, float height,
            float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(LineWidth, height);

            float drop = size * ShadowShare;
            float edge = Mathf.Max(2f, size * EdgeShare);
            AddText(rect, "Shadow", text, font, size, VnMainMenu.ShadowColor, new Vector2(drop, -drop), spacing);
            for (int i = 0; i < EdgeDirections.Length; i++)
                AddText(rect, "Edge", text, font, size, VnMainMenu.ShadowColor, EdgeDirections[i] * edge, spacing);
            AddText(rect, "Text", text, font, size, VnMainMenu.TitleColor, Vector2.zero, spacing);
        }

        static void AddText(RectTransform parent, string name, string content, TMP_FontAsset font, float size, Color color,
            Vector2 offset, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform, offset);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = content;
            text.fontSize = size;
            text.characterSpacing = spacing;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.overflowMode = TextOverflowModes.Overflow;
            text.color = color;
            text.raycastTarget = false;
        }

        static void Stretch(RectTransform rect, Vector2 offset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offset;
            rect.offsetMax = offset;
        }
    }
}
