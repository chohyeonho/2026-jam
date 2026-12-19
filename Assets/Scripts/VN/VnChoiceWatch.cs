using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// 선택지 창이 뜨는 순간 그 자리를 이어하기 저장점(VnChoiceSave)으로 남기고, 이어하기 때는 그 자리까지 대본을 빨리 넘긴다.
    /// 대본의 어느 선택지에든 걸린다: 노드 이름을 박지 않고 Yarn이 선택지를 보낼 때 적는다.
    /// 빨리 넘기기: 저장된 노드를 그 노드가 시작할 때의 변수로 다시 돌리되, 다른 대사 표시기(대사 창, 선택지 창)를 꺼 두어
    /// 줄은 보이지 않고 바로 지나가며, 무대의 명령은 아무것도 하지 않는다(VnChoiceSave.Replaying).
    /// 노드 안의 앞선 선택지는 그때 고른 것을 다시 고른다. 저장된 선택지의 바로 앞 줄에서 선택지 창만 켜 그 줄을 받게 하고,
    /// 저장된 선택지가 오면 모두 켜고 배경, 초상, 배경음을 그때대로 놓는다. 그래서 그 줄과 선택지가 함께 보이는 화면이 뜬다.
    /// VisualNovelStage가 Awake에서 붙인다. 대사 표시기 목록의 맨 앞에 서야 다른 표시기보다 먼저 줄과 선택지를 받는다.
    /// </summary>
    public sealed class VnChoiceWatch : DialoguePresenterBase
    {
        VisualNovelStage stage;
        DialogueRunner runner;

        // 지금 노드와 그 노드가 시작할 때의 변수, 노드 안에서 지나온 줄 수와 마지막 줄, 앞선 선택지에서 고른 것.
        string node = "";
        int lineCount;
        string lastLineId = "";
        (Dictionary<string, float> floats, Dictionary<string, string> strings, Dictionary<string, bool> bools) nodeVariables;
        readonly List<string> picks = new List<string>();
        // 아직 고름이 정해지지 않은 선택지 창의 선택지 번호들과, 그 창에서 마지막으로 골라져 있던(마우스가 올라갔거나 키로 고른) 것.
        List<string> openOptionIds;
        string highlighted;

        // 이어하기의 과녁. 빨리 넘기는 동안만 있다.
        VnChoicePoint target;
        int replayOptionIndex;
        readonly List<Behaviour> muted = new List<Behaviour>();

        /// <summary>마지막으로 남긴 저장점. 시험이 본다.</summary>
        public VnChoicePoint LastSaved { get; private set; }

        public void Init(VisualNovelStage owner, DialogueRunner dialogueRunner)
        {
            stage = owner;
            runner = dialogueRunner;
            VnChoiceSave.Replaying = false;
            if (runner == null) return;
            var presenters = new List<DialoguePresenterBase> { this };
            foreach (DialoguePresenterBase p in runner.DialoguePresenters)
            {
                if (p != null && p != this) presenters.Add(p);
            }
            runner.DialoguePresenters = presenters;
        }

        // 노드에 들어갈 때(그 노드의 어떤 내용보다 먼저) DialogueRunner가 부른다.
        public override YarnTask OnNodeEnter(string nodeName, System.Threading.CancellationToken token = default)
        {
            OnNodeStart(nodeName);
            if (stage != null) stage.OnNodeStart(nodeName);
            return YarnTask.CompletedTask;
        }

        void OnDestroy()
        {
            if (target != null) VnChoiceSave.Replaying = false;
        }

        /// <summary>
        /// 이어하기: 저장점의 변수를 놓고 빨리 넘기기를 켠다. 그 뒤 부른 쪽이 point.node로 대화를 시작한다.
        /// </summary>
        public bool BeginReplay(VnChoicePoint point)
        {
            if (point == null || runner == null || runner.VariableStorage == null) return false;
            var floats = new Dictionary<string, float>();
            var strings = new Dictionary<string, string>();
            var bools = new Dictionary<string, bool>();
            for (int i = 0; i < point.floatNames.Count && i < point.floatValues.Count; i++) floats[point.floatNames[i]] = point.floatValues[i];
            for (int i = 0; i < point.stringNames.Count && i < point.stringValues.Count; i++) strings[point.stringNames[i]] = point.stringValues[i];
            for (int i = 0; i < point.boolNames.Count && i < point.boolValues.Count; i++) bools[point.boolNames[i]] = point.boolValues[i];
            runner.VariableStorage.SetAllVariables(floats, strings, bools, true);

            target = point;
            replayOptionIndex = 0;
            VnChoiceSave.Replaying = true;
            MuteOthers();
            return true;
        }

        void OnNodeStart(string name)
        {
            node = name ?? "";
            lineCount = 0;
            lastLineId = "";
            picks.Clear();
            openOptionIds = null;
            if (target != null) replayOptionIndex = 0;
            if (runner != null && runner.VariableStorage != null) nodeVariables = runner.VariableStorage.GetAllVariables();
            // 빨리 넘기는 중에 다른 노드로 넘어가면 길이 갈린 것이다. 거기서 멈추고 보이게 한다.
            if (target != null && node != target.node) EndReplay();
            // 메인화면으로 나간 자리가 노드의 첫 줄 앞(줄 없이 명령만 지난 곳)이면 노드 처음에서 멈춘다.
            else if (target != null && target.atLine && target.optionIndex == 0 && target.lineCount <= 0) EndReplay();
        }

        /// <summary>
        /// 일시정지의 '메인화면'으로 나가는 순간 지금 보이는 대사 줄을 이어하기 저장점으로 남긴다(VisualNovelStage.SaveSpot이 부른다).
        /// 선택지 창이 떠 있으면 그 선택지 저장점이 이미 이어하기 자리라 새로 적지 않는다. 이어하기가 빨리 넘기는 중이면 앞의 저장점이 그대로 자리다.
        /// 털 빗기 도중이면 줄 수는 미니게임을 여는 명령 앞까지라, 이어하기가 그 앞 줄에서 멈추고 넘기면 미니게임이 다시 열린다.
        /// </summary>
        public bool SaveLine()
        {
            if (target != null) return false;
            if (openOptionIds != null) return true;
            if (string.IsNullOrEmpty(node)) return false;
            VnChoicePoint point = Build();
            point.atLine = true;
            VnChoiceSave.Save(point);
            LastSaved = point;
            return true;
        }

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            ClosePick();
            lineCount++;
            lastLineId = line != null ? line.TextID : "";
            if (target != null && replayOptionIndex == target.optionIndex)
            {
                // 메인화면으로 나간 그 줄: 모두 켜 이 줄이 보이게 하고 거기서 멈춘다.
                if (target.atLine) { if (lineCount >= target.lineCount) EndReplay(); }
                // 저장된 선택지 바로 앞 줄: 선택지 창만 켜 이 줄을 받게 한다(선택지 화면에 함께 보일 줄).
                else if (lineCount == target.lineCount) UnmuteOptions();
                else if (lineCount > target.lineCount) EndReplay();
            }
            return YarnTask.CompletedTask;
        }

        public override YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken cancellationToken)
        {
            ClosePick();
            if (target != null)
            {
                if (replayOptionIndex < target.optionIndex)
                {
                    // 노드 안의 앞선 선택지: 그때 고른 것을 다시 고른다. 모르면 거기서 멈추고 보이게 한다.
                    string id = replayOptionIndex < target.picks.Count ? target.picks[replayOptionIndex] : "";
                    replayOptionIndex++;
                    picks.Add(id);
                    foreach (DialogueOption option in dialogueOptions)
                    {
                        if (option != null && option.DialogueOptionID.ToString() == id && option.IsAvailable)
                            return YarnTask<DialogueOption?>.FromResult(option);
                    }
                    EndReplay();
                }
                else
                {
                    // 저장된 선택지: 모두 켜고 그때의 배경, 초상, 배경음을 놓는다. 아래에서 이 창을 저장점으로 다시 남긴다.
                    EndReplay();
                }
            }

            Save(dialogueOptions);
            return YarnTask<DialogueOption?>.FromResult(null);
        }

        void Save(DialogueOption[] dialogueOptions)
        {
            VnChoicePoint point = Build();
            VnChoiceSave.Save(point);
            LastSaved = point;

            openOptionIds = new List<string>();
            foreach (DialogueOption option in dialogueOptions)
            {
                if (option != null) openOptionIds.Add(option.DialogueOptionID.ToString());
            }
            highlighted = null;
        }

        // 지금 자리: 노드, 노드 안의 앞선 고름, 지나온 줄, 노드가 시작할 때의 변수, 배경과 초상과 배경음.
        VnChoicePoint Build()
        {
            var point = new VnChoicePoint
            {
                node = node,
                optionIndex = picks.Count,
                picks = new List<string>(picks),
                lineCount = lineCount,
                lineId = lastLineId,
            };
            if (nodeVariables.floats != null) foreach (var pair in nodeVariables.floats) { point.floatNames.Add(pair.Key); point.floatValues.Add(pair.Value); }
            if (nodeVariables.strings != null) foreach (var pair in nodeVariables.strings) { point.stringNames.Add(pair.Key); point.stringValues.Add(pair.Value); }
            if (nodeVariables.bools != null) foreach (var pair in nodeVariables.bools) { point.boolNames.Add(pair.Key); point.boolValues.Add(pair.Value); }
            if (stage != null) stage.CaptureChoiceState(point);
            return point;
        }

        // 선택지 창이 떠 있는 동안 골라져 있는 선택지를 본다. 누르기 전에 마우스가 올라가거나 키로 골라지므로, 창이 닫힌 뒤 마지막 것이 고른 것이다.
        void Update()
        {
            if (openOptionIds == null) return;
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            if (selected == null) return;
            foreach (MonoBehaviour m in selected.GetComponents<MonoBehaviour>())
            {
                if (m == null || m.GetType().Name != "OptionItem") continue;
                PropertyInfo info = m.GetType().GetProperty("Option", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (info != null && info.GetValue(m) is DialogueOption option && option != null)
                    highlighted = option.DialogueOptionID.ToString();
            }
        }

        // 선택지 창 뒤에 무엇이 오면 그 창의 고름을 적는다.
        void ClosePick()
        {
            if (openOptionIds == null) return;
            picks.Add(highlighted != null && openOptionIds.Contains(highlighted) ? highlighted : "");
            openOptionIds = null;
            highlighted = null;
        }

        void MuteOthers()
        {
            UnmuteAll();
            if (runner == null) return;
            foreach (DialoguePresenterBase p in runner.DialoguePresenters)
            {
                // 독백 괄호(VnMonologueParens)는 줄의 글만 바꾸므로 켜 둔다. 저장된 선택지와 함께 보일 앞 줄도 괄호가 붙어 보인다.
                if (p == null || p == this || p is VnSpeakerWatch || p is VnMonologueParens || !p.enabled) continue;
                p.enabled = false;
                muted.Add(p);
            }
        }

        void UnmuteOptions()
        {
            for (int i = muted.Count - 1; i >= 0; i--)
            {
                if (muted[i] is OptionsPresenter)
                {
                    muted[i].enabled = true;
                    muted.RemoveAt(i);
                }
            }
        }

        void UnmuteAll()
        {
            foreach (Behaviour b in muted)
            {
                if (b != null) b.enabled = true;
            }
            muted.Clear();
        }

        void EndReplay()
        {
            if (target == null) return;
            VnChoicePoint point = target;
            target = null;
            VnChoiceSave.Replaying = false;
            UnmuteAll();
            if (stage != null) stage.ApplyChoiceState(point);
        }
    }
}
