using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대사 줄이 뜰 때마다 그 줄의 화자 이름을 VisualNovelStage에 알린다(화면에는 그 화자의 초상만 서게).
    /// 또 선택지 화면이 마지막 줄을 다시 보여 줄 때 보통 대사 줄과 같게 보이게 한다:
    /// Yarn의 OptionsPresenter는 이름표 칸이 이어져 있지 않으면 화자 이름을 떼고 글만 띄우므로,
    /// 대사 창(LinePresenter)의 이름표를 베껴 선택지 화면에 같은 자리로 놓아 잇고, 마지막 줄 글씨의 꼴을 대사 창 글씨의 꼴로 맞춘다.
    /// VisualNovelStage가 Awake에서 붙인다. 셈은 줄이 올 때만 한다.
    /// </summary>
    public sealed class VnSpeakerWatch : DialoguePresenterBase
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        VisualNovelStage stage;
        bool lastLineWired;
        LinePresenter linePresenter;

        public void Init(VisualNovelStage owner, DialogueRunner runner)
        {
            stage = owner;
            if (runner == null) return;
            var presenters = new List<DialoguePresenterBase>(runner.DialoguePresenters) { this };
            runner.DialoguePresenters = presenters;
        }

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            // 첫 줄이 올 때 한 번. 이때는 캔버스의 칸이 다 잡혀 있어 이름표의 자리를 그대로 옮길 수 있다.
            if (!lastLineWired)
            {
                lastLineWired = true;
                WireLastLine();
            }
            // 대본의 화자가 '이정(독백)'처럼 괄호를 달고 있어도 이름표와 초상은 괄호 앞 이름('이정')으로 고른다.
            string speaker = VisualNovelStage.SpeakerBaseName(line.CharacterName);
            // 대사 창(LinePresenter)은 이 줄보다 먼저 불려 이름표에 대본의 화자 글자를 그대로 적어 두었다. 괄호가 있으면 앞 이름으로 고쳐 쓴다.
            if (speaker != line.CharacterName)
            {
                linePresenter ??= First<LinePresenter>();
                if (linePresenter != null && linePresenter.characterNameText != null)
                    linePresenter.characterNameText.text = speaker;
            }
            if (stage != null) stage.OnSpeaker(speaker);
            // 퍼즐이 끝나 어두운 채 둔 화면이면 이 줄의 배경과 초상이 다 놓인 지금 밝힌다(PuzzleCommand).
            BeforeJam.Core.ScreenFade.FadeInHeld();
            return YarnTask.CompletedTask;
        }

        void WireLastLine()
        {
            LinePresenter line = First<LinePresenter>();
            OptionsPresenter options = First<OptionsPresenter>();
            if (line == null || options == null) return;

            var lastText = Get<TextMeshProUGUI>(options, "lastLineText");
            if (lastText == null) return;
            // 마지막 줄 글씨를 대사 창 글씨와 같은 꼴(바로 선 글씨)로.
            if (line.lineText != null) lastText.fontStyle = line.lineText.fontStyle;

            if (Get<GameObject>(options, "lastLineCharacterNameContainer") != null) return;
            var nameBox = Get<GameObject>(line, "characterNameContainer");
            if (nameBox == null || line.characterNameText == null) return;
            if (!line.characterNameText.transform.IsChildOf(nameBox.transform)) return;
            // 이름표 칸이 대사 글까지 품은 칸이면 베끼지 않는다.
            if (line.lineText != null && line.lineText.transform.IsChildOf(nameBox.transform)) return;

            var lastBox = Get<GameObject>(options, "lastLineContainer");
            Transform home = lastBox != null ? lastBox.transform.parent : lastText.transform.parent;
            if (home == null) return;

            Canvas.ForceUpdateCanvases();
            // 같은 부모 밑에 베껴 칸을 똑같이 잡은 뒤, 화면에서의 자리를 지킨 채 선택지 화면 밑으로 옮긴다.
            GameObject copy = Instantiate(nameBox, nameBox.transform.parent);
            copy.name = "Last Line Name";
            var copyText = copy.GetComponentInChildren<TextMeshProUGUI>(true);
            if (copyText == null)
            {
                Destroy(copy);
                return;
            }
            copy.transform.SetParent(home, true);
            copy.transform.SetAsLastSibling();
            // 선택지 화면의 줄 세움에 끼지 않게 한다.
            var element = copy.GetComponent<LayoutElement>();
            if (element == null) element = copy.AddComponent<LayoutElement>();
            element.ignoreLayout = true;
            copy.SetActive(false);

            Set(options, "lastLineCharacterNameContainer", copy);
            Set(options, "lastLineCharacterNameText", copyText);
        }

        static T First<T>() where T : Object
        {
            T[] found = FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            return found.Length > 0 ? found[0] : null;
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
