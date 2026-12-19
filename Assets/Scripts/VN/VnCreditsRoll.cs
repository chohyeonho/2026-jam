using TMPro;
using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 엔딩 화면의 끝 자막. THE END(메인화면 제목과 같은 글꼴, 크게)와 그 아래 크레딧 이름(줄마다 하나씩, 왼쪽 정렬)을
    /// 화면 아래 밖에서 저절로 올려(실제 시간, Time.unscaledTime) 정한 자리에서 멈추고, 그 자리에 그대로 둔다.
    /// THE END 가 먼저 올라와 위 여백(화면 높이의 몫) 자리에 멈추고, 이름 묶음은 시간차를 두고 따로 올라와 THE END 바로 아래에 멈춘다.
    /// 둘 다 같은 시간 동안 올라오며, 멈출 때는 점점 느려져 선다. 마지막 이름이 멈추는 때가 전체 시간이다.
    /// 글, 이름, 시간, 시간차, 자리는 VnEndingSettings 한 곳에서 정한다. VisualNovelStage.ShowEndScreen이 엔딩 화면에 붙이고,
    /// 다 멈출 때까지(Done) 엔딩 화면을 닫는 입력을 받지 않는다.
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
        RectTransform title;
        RectTransform names;
        float startedAt;
        float duration;
        float namesDelay;
        float topShare;
        float leftShare;
        float gap;
        float titleHeight;
        float namesHeight;

        /// <summary>THE END 와 이름이 다 제자리에 멈췄으면 참.</summary>
        public bool Done => Time.unscaledTime >= startedAt + duration;

        /// <summary>올라오기 시작한 뒤 elapsed초에 글 묶음의 위 끝이 화면 아래 끝에서 올라와 있는 높이.
        /// 0초에는 0(묶음이 다 화면 아래 밖), moveTime초부터는 stopHeight(멈출 자리)에 머문다. 그 사이는 처음에 빠르고 멈출 때 0이 되게 느려진다.</summary>
        public static float Rise(float elapsed, float moveTime, float stopHeight)
        {
            float t = moveTime > 0f ? Mathf.Clamp01(elapsed / moveTime) : (elapsed >= 0f ? 1f : 0f);
            float left = 1f - t;
            return stopHeight * (1f - left * left);
        }

        /// <summary>parent(엔딩 화면 캔버스) 위에 끝 자막을 만들고 곧바로 올리기 시작한다.
        /// font는 메인화면 제목 글꼴. settings가 없으면 VnEndingSettings의 기본값을 쓴다.</summary>
        public static VnCreditsRoll Add(Transform parent, VnEndingSettings settings, TMP_FontAsset font)
        {
            string titleText = settings != null ? settings.CreditsTitle : VnEndingSettings.DefaultCreditsTitle;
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
            roll.namesDelay = Mathf.Clamp(settings != null ? settings.CreditsNamesDelay : VnEndingSettings.DefaultCreditsNamesDelay,
                0f, roll.duration);
            roll.topShare = settings != null ? settings.CreditsTop : VnEndingSettings.DefaultCreditsTop;
            roll.leftShare = settings != null ? settings.CreditsLeft : VnEndingSettings.DefaultCreditsLeft;
            float lineHeight = nameSize * nameLine;
            roll.gap = Mathf.Max(0f, settings != null ? settings.CreditsGap : VnEndingSettings.DefaultCreditsGap) * lineHeight;

            // THE END 와 이름 묶음은 따로 올라오므로 각각 왼쪽 위 끝을 화면 왼쪽 아래에 두고 올린다.
            roll.titleHeight = string.IsNullOrEmpty(titleText) ? 0f : titleSize * TitleLine;
            roll.title = MakeBox(areaRect, "Title", new Vector2(0f, 0f));
            roll.title.sizeDelta = new Vector2(LineWidth, roll.titleHeight);
            if (roll.titleHeight > 0f)
                AddLine(roll.title, "The End", titleText, font, titleSize, 0f, roll.titleHeight, TitleSpacing);

            roll.names = MakeBox(areaRect, "Names", new Vector2(0f, 0f));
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

        // 화면 크기는 캔버스가 정하므로 매 프레임 지금 크기로 멈출 자리와 왼쪽 여백을 센다.
        // THE END 는 0초부터, 이름은 namesDelay초부터 올라오고, 둘 다 (duration - namesDelay)초 동안 올라와 멈춘다.
        void Place()
        {
            if (area == null || title == null || names == null) return;
            Rect screen = area.rect;
            float elapsed = Time.unscaledTime - startedAt;
            float moveTime = duration - namesDelay;
            float left = leftShare * screen.width;

            // THE END 의 위 끝이 화면 맨 위에서 topShare 만큼 내려온 자리.
            float titleStop = (1f - topShare) * screen.height;
            title.anchoredPosition = new Vector2(left, Rise(elapsed, moveTime, titleStop));

            // 이름 묶음의 위 끝은 THE END 아래 끝에서 gap 만큼 더 내려온 자리. 올라오기 전에는 화면 아래 밖에 있다.
            float namesStop = Mathf.Max(0f, titleStop - titleHeight - gap);
            names.anchoredPosition = new Vector2(left, Rise(elapsed - namesDelay, moveTime, namesStop));
        }

        // 왼쪽 위 끝이 기준인 칸. anchor는 부모에서 붙는 점(여기서는 화면의 왼쪽 아래).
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
