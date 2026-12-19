using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// 선택지 창(Yarn의 OptionsPresenter)의 모습. 창 맨 위에 앞 대사를 한 번 더 보이던 칸(lastLineContainer)을 빼고,
    /// 비운 한 줄의 높이 가운데 growth만큼을 선택지들에 나눠 선택지 글씨를 그만큼 키운다. 앞 대사는 선택지 전에 대사 창에 따로 보이고 넘어가므로 사라지지 않는다.
    /// 가장 긴 선택지가 한 줄에 들지 않으면 드는 데까지만 키우고, 원래 크기보다 작게 하지는 않는다.
    /// 선택지에는 화자가 없으므로, 선택 창이 떠 있는 동안 화자 이름표(창이 앞 대사의 이름표로 켜는 칸과 대사 창의 이름표 판)를 숨기고, 창이 닫히면 되돌린다.
    /// 선택지가 뜨는 모든 경로(처음부터, 이어하기)가 이 창 하나를 쓰므로 여기 한 곳에서만 고친다.
    /// VisualNovelStage가 Awake에서 붙이고, 크기 값은 그 칸의 optionFontSize와 optionFontGrowth다. 셈은 선택지 글이 바뀔 때만 한다.
    /// 선택지는 마우스 포인터를 받지 않고 키보드로만 고른다(현호님 12-19 09:38): 선택지 칸은 포인터 판정(raycast)을 받지 않아 호버도 클릭도 고른 표시를 바꾸지 않고,
    /// 위아래 화살표와 W, S로 옮기고 Space, Enter로 정한다. 창이 뜨면 첫 선택지가 골라져 있고, EventSystem 선택이 비거나 다른 곳으로 가면 고른 칸을 다시 잡는다.
    /// </summary>
    public sealed class VnOptionsLook : MonoBehaviour
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        // 한 줄 높이를 잴 때 쓰는 글자.
        const string Sample = "가";
        const float Wide = 100000f;

        OptionsPresenter options;
        CanvasGroup optionsGroup;
        float fixedSize;
        float growth = 1f;
        GameObject lastBox;
        TMP_Text lastText;
        float freed = -1f;
        string drawn;
        readonly Dictionary<TMP_Text, float> baseSize = new Dictionary<TMP_Text, float>();
        readonly List<TMP_Text> shown = new List<TMP_Text>();

        // 지금 떠 있는 선택지 칸들(화면 차례)과 키보드로 골라 둔 칸.
        readonly List<OptionItem> items = new List<OptionItem>();
        OptionItem picked;

        /// <summary>
        /// 선택지 창이 떠서 고를 수 있던 마지막 프레임. 그 프레임과 바로 다음 프레임에는 VisualNovelStage.AdvancePressed가 Space, Enter를 대사 넘김으로 받지 않는다.
        /// 선택을 정한 그 누름이 같은 프레임에 이어 오는 &lt;&lt;move&gt;&gt;, 차원문 전환, 엔딩 화면을 건너뛰지 않게 한다. Yarn 넘김 입력은 VnChoiceWatch가 따로 꺼 둔다.
        /// </summary>
        public static int LastOpenFrame { get; private set; } = -100;

        /// <summary>선택지를 정한 키가 아직 대사 넘김으로 새어 가면 안 되는 동안 참.</summary>
        public static bool PickKeyHeld => Time.frameCount <= LastOpenFrame + 1;

        /// <summary>키보드로 골라 둔 선택지 칸. 선택지가 없으면 null. 시험이 본다.</summary>
        public OptionItem Picked => picked;

        // 선택 창이 앞 대사의 화자 이름으로 켜는 칸(VnSpeakerWatch가 대사 창 이름표를 베껴 이은 것).
        GameObject lastNameBox;
        // 대사 창(LinePresenter)의 이름표 판(Name Tag).
        GameObject lineTag;
        CanvasGroup tagGroup;
        float tagAlpha = 1f;
        bool tagHidden;

        /// <summary>선택지 글씨의 원래 크기. 아직 선택지가 뜨지 않았으면 0.</summary>
        public float BaseSize { get; private set; }
        /// <summary>선택지 글씨에 지금 건 크기. 아직 선택지가 뜨지 않았으면 0.</summary>
        public float AppliedSize { get; private set; }
        /// <summary>뺀 앞 대사 칸의 높이(한 줄과 줄 사이 간격). 아직 재지 않았으면 -1.</summary>
        public float FreedHeight => freed;
        /// <summary>선택 창이 떠 있어 화자 이름표를 숨겨 둔 동안 참.</summary>
        public bool NameTagHidden => tagHidden;

        /// <summary>
        /// size가 0이면 비운 줄 높이의 grow만큼(0이면 키우지 않음, 1이면 한 줄 다) 저절로, 0보다 크면 그 크기로 키운다(어느 쪽이든 한 줄에 드는 데까지).
        /// </summary>
        public void Init(float size, float grow)
        {
            LastOpenFrame = -100;
            fixedSize = size;
            growth = Mathf.Clamp01(grow);
            options = FindAnyObjectByType<OptionsPresenter>(FindObjectsInactive.Include);
            if (options == null) return;
            optionsGroup = Get<CanvasGroup>(options, "canvasGroup");
            if (optionsGroup == null) optionsGroup = options.GetComponent<CanvasGroup>();

            LinePresenter line = FindAnyObjectByType<LinePresenter>(FindObjectsInactive.Include);
            if (line != null)
            {
                lineTag = Get<GameObject>(line, "characterNameContainer");
                if (lineTag == null && line.characterNameText != null) lineTag = line.characterNameText.gameObject;
            }

            lastText = Get<TMP_Text>(options, "lastLineText");
            lastBox = Get<GameObject>(options, "lastLineContainer");
            if (lastBox == null && lastText != null) lastBox = lastText.gameObject;
            if (lastBox == null) return;

            // 창은 선택지가 뜰 때마다 이 칸을 켠다. 그 자리에 빈 칸을 이어 주어 진짜 칸은 꺼진 채 남게 한다.
            // 빈 칸은 같은 부모 밑에 두어 VnSpeakerWatch가 이름표를 놓는 자리(부모)는 그대로다.
            var stub = new GameObject("Last Line (hidden)", typeof(RectTransform));
            stub.layer = lastBox.layer;
            stub.transform.SetParent(lastBox.transform.parent, false);
            stub.AddComponent<LayoutElement>().ignoreLayout = true;
            stub.SetActive(false);
            Set(options, "lastLineContainer", stub);
            lastBox.SetActive(false);
        }

        // 선택지 키: 위아래 화살표와 W, S로 옮기고 Space, Enter로 정한다. 일시정지 중에는 받지 않는다(일시정지 창 단추는 마우스 그대로).
        void Update()
        {
            if (options == null) return;
            Collect();
            if (!Open()) return;
            LastOpenFrame = Time.frameCount;
            if (BeforeJam.Core.PauseMenu.IsPaused) return;
            KeepPicked();
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || picked == null) return;
            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) Step(-1);
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) Step(1);
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                picked.InvokeOptionSelected();
        }

        void LateUpdate()
        {
            if (options == null) return;
            Collect();
            shown.Clear();
            var texts = new StringBuilder();
            foreach (OptionItem item in items)
            {
                BlockPointer(item);
                TMP_Text text = item.GetComponentInChildren<TMP_Text>(false);
                if (text == null) continue;
                shown.Add(text);
                texts.Append(text.text).Append('\n');
            }
            // 창이 사라지는 끝(투명도 0)은 닫힌 것으로 본다.
            bool visible = shown.Count > 0 && (optionsGroup == null || optionsGroup.alpha > 0f);
            HideNameTags(visible);
            if (shown.Count == 0)
            {
                drawn = null;
                picked = null;
                return;
            }
            if (Open()) LastOpenFrame = Time.frameCount;
            string now = texts.ToString();
            if (now != drawn)
            {
                drawn = now;
                Fit();
                // 새 선택지: 첫 선택지를 고른다.
                picked = null;
            }
            // EventSystem이 포인터 누름 따위로 선택을 비우거나 옮겼어도, 그림을 그리기 전에 고른 칸으로 되돌린다.
            if (visible && !BeforeJam.Core.PauseMenu.IsPaused) KeepPicked();
        }

        // 켜져 있고 Yarn이 선택지를 넣은 칸만 모은다. Yarn은 칸을 미리 만들어 두고 쓰지 않는 칸에는 선택지를 넣지 않는데,
        // 그런 빈 칸을 고르면 OptionItem의 OnSelect, OnDeselect가 Option을 읽어 'Option has not been set' 오류가 난다.
        void Collect()
        {
            items.Clear();
            foreach (OptionItem item in options.GetComponentsInChildren<OptionItem>(false))
            {
                if (Filled(item)) items.Add(item);
            }
        }

        static readonly FieldInfo OptionField = typeof(OptionItem).GetField("_option", Fields);

        /// <summary>
        /// 칸에 선택지가 들어가 있으면 그 선택지. 선택지가 들어가지 않은 빈 칸이면 null.
        /// OptionItem.Option은 빈 칸에서 예외를 던지므로 읽지 않고, Yarn이 Option을 넣을 때 채우는 칸(_option)을 본다.
        /// 꺼진 칸도 앞서 넣은 선택지를 그대로 들고 있어 그것을 돌려준다(VnChoiceWatch가 창이 닫힌 뒤 고른 칸을 읽는다).
        /// </summary>
        public static DialogueOption OptionOf(OptionItem item)
        {
            if (item == null || OptionField == null) return null;
            return OptionField.GetValue(item) as DialogueOption;
        }

        // Yarn이 _option 이름을 바꾸어 찾지 못하면 예전처럼 켜진 칸을 모두 쓴다.
        static bool Filled(OptionItem item) => item != null && item.gameObject.activeInHierarchy && (OptionField == null || OptionOf(item) != null);

        // 고를 수 있는 때: 선택지가 떠 있고 창이 보이며 입력을 받는다(고른 뒤 사라지는 동안은 아니다).
        bool Open()
        {
            return items.Count > 0 && (optionsGroup == null || (optionsGroup.alpha > 0f && optionsGroup.interactable));
        }

        // 선택지 칸이 포인터 판정을 받지 않게 한다: 호버(OptionItem.OnPointerEnter의 Select)도 클릭도 닿지 않는다.
        // 칸마다 CanvasGroup을 두어 blocksRaycasts를 끈다(창 자신의 CanvasGroup은 Yarn이 켜고 끄므로 건드리지 않는다).
        // EventSystem의 방향 이동이 키보드 고르기와 겹쳐 두 칸씩 옮기지 않게 칸의 Navigation도 끈다.
        static void BlockPointer(OptionItem item)
        {
            CanvasGroup group = item.GetComponent<CanvasGroup>();
            if (group == null) group = item.gameObject.AddComponent<CanvasGroup>();
            if (group.blocksRaycasts) group.blocksRaycasts = false;
            if (item.navigation.mode != Navigation.Mode.None) item.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        // 고른 칸이 없거나 지금 선택지에 없으면 고를 수 있는 첫 칸을 고르고, EventSystem 선택이 고른 칸이 아니면 다시 건다.
        void KeepPicked()
        {
            if (picked == null || !items.Contains(picked) || !picked.IsInteractable())
            {
                picked = null;
                foreach (OptionItem item in items)
                {
                    if (item.IsInteractable()) { picked = item; break; }
                }
                if (picked == null) return;
                Reselect(picked);
                return;
            }
            EventSystem events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != picked.gameObject) Reselect(picked);
        }

        // 고를 수 있는 칸 가운데 위(-1) 또는 아래(+1)로 하나 옮긴다. 끝에서는 그대로다.
        void Step(int direction)
        {
            int at = items.IndexOf(picked);
            for (int i = at + direction; i >= 0 && i < items.Count; i += direction)
            {
                if (!items[i].IsInteractable()) continue;
                picked = items[i];
                Reselect(picked);
                return;
            }
        }

        // 창은 선택지 칸을 다시 쓰고, 칸에 새 선택지를 넣을 때 보통 모습으로 되돌린다.
        // 앞 선택 때 고른 칸이 아직 선택된 채로 남아 있으면 그 칸을 다시 Select해도 OnSelect가 불리지 않아,
        // 두 번째 선택지부터는 고른 표시가 없다. 선택을 한 번 풀었다 다시 걸어 고른 모습을 입힌다.
        static void Reselect(OptionItem item)
        {
            EventSystem events = EventSystem.current;
            if (events == null || item == null) return;
            events.SetSelectedGameObject(null);
            events.SetSelectedGameObject(item.gameObject);
        }

        // 선택 창이 떠 있는 동안 화자 이름표를 숨긴다. 창이 앞 대사의 이름으로 켜는 칸은 끄고(창은 뜰 때만 켜므로 되돌릴 것이 없다),
        // 대사 창의 이름표 판은 투명하게 해 두었다가 창이 닫히면 원래 투명도로 되돌린다.
        // 대사 창은 줄마다 이름표 판을 켜고 끄므로, 그것과 다투지 않게 판은 끄지 않고 투명도만 바꾼다.
        void HideNameTags(bool open)
        {
            if (open)
            {
                if (lastNameBox == null) lastNameBox = Get<GameObject>(options, "lastLineCharacterNameContainer");
                if (lastNameBox != null && lastNameBox.activeSelf) lastNameBox.SetActive(false);
                if (!tagHidden && lineTag != null)
                {
                    if (tagGroup == null) tagGroup = lineTag.GetComponent<CanvasGroup>();
                    if (tagGroup == null) tagGroup = lineTag.AddComponent<CanvasGroup>();
                    tagAlpha = tagGroup.alpha;
                    tagGroup.alpha = 0f;
                    tagHidden = true;
                }
            }
            else if (tagHidden)
            {
                if (tagGroup != null) tagGroup.alpha = tagAlpha;
                tagHidden = false;
            }
        }

        void Fit()
        {
            foreach (TMP_Text text in shown)
            {
                if (!baseSize.TryGetValue(text, out float was))
                {
                    was = text.fontSize;
                    baseSize[text] = was;
                }
                text.fontSize = was;
            }
            var root = options.transform as RectTransform;
            if (root != null) LayoutRebuilder.ForceRebuildLayoutImmediate(root);

            float smallest = float.MaxValue;
            float size = float.MaxValue;
            float each = Freed() * growth / shown.Count;
            foreach (TMP_Text text in shown)
            {
                float was = baseSize[text];
                smallest = Mathf.Min(smallest, was);
                if (fixedSize > 0f)
                {
                    size = Mathf.Min(size, fixedSize);
                }
                else
                {
                    // 글씨 크기와 줄 높이는 비례하므로, 한 줄이 each만큼 높아지는 크기.
                    float line = text.GetPreferredValues(Sample, Wide, 0f).y;
                    if (line > 0f) size = Mathf.Min(size, was * (line + each) / line);
                }
                // 한 줄에 드는 데까지.
                float room = text.rectTransform.rect.width - text.margin.x - text.margin.z;
                float width = text.GetPreferredValues(text.text, Wide, 0f).x;
                if (room > 0f && width > 0f) size = Mathf.Min(size, was * room / width);
            }
            if (size == float.MaxValue) size = smallest;
            size = Mathf.Max(Mathf.Floor(size), smallest);

            foreach (TMP_Text text in shown) text.fontSize = size;
            BaseSize = smallest;
            AppliedSize = size;
            if (root != null) LayoutRebuilder.ForceRebuildLayoutImmediate(root);
        }

        // 뺀 칸이 차지하던 높이: 앞 대사 한 줄, 그 칸의 안쪽 여백, 창의 줄 사이 간격.
        float Freed()
        {
            if (freed >= 0f) return freed;
            freed = 0f;
            if (lastText == null || lastBox == null) return freed;
            bool was = lastBox.activeSelf;
            lastBox.SetActive(true);
            freed = lastText.GetPreferredValues(Sample, Wide, 0f).y + lastText.margin.y + lastText.margin.w;
            if (lastBox != lastText.gameObject)
            {
                LayoutGroup inner = lastBox.GetComponent<LayoutGroup>();
                if (inner != null) freed += inner.padding.vertical;
            }
            Transform parent = lastBox.transform.parent;
            var group = parent != null ? parent.GetComponent<HorizontalOrVerticalLayoutGroup>() : null;
            if (group is VerticalLayoutGroup) freed += group.spacing;
            lastBox.SetActive(was);
            return freed;
        }

        static T Get<T>(object target, string field) where T : Object
        {
            FieldInfo info = target.GetType().GetField(field, Fields);
            return info != null ? info.GetValue(target) as T : null;
        }

        static void Set(object target, string field, Object value)
        {
            FieldInfo info = target.GetType().GetField(field, Fields);
            if (info != null && info.FieldType.IsInstanceOfType(value)) info.SetValue(target, value);
        }
    }
}
