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
        // 마지막으로 지나온 대사 줄의 자리: 그 줄의 노드, 노드 안의 줄 수와 줄 번호, 그 줄 앞의 고름, 그 노드가 시작할 때의 변수.
        // 미니게임 명령(<<puzzle>>)은 줄 없는 노드(Floor1_Battle)의 맨 앞에 있어, 지금 노드가 아니라 이 줄이 그 명령 바로 앞 대사 줄이다.
        string lineNode = "";
        int lineNodeCount;
        string lineNodeId = "";
        readonly List<string> linePicks = new List<string>();
        (Dictionary<string, float> floats, Dictionary<string, string> strings, Dictionary<string, bool> bools) lineVariables;
        // 아직 고름이 정해지지 않은 선택지 창의 선택지 번호들과, 그 창에서 마지막으로 골라져 있던(마우스가 올라갔거나 키로 고른) 것.
        List<string> openOptionIds;
        string highlighted;

        // 이어하기의 과녁. 빨리 넘기는 동안만 있다.
        VnChoicePoint target;
        int replayOptionIndex;
        readonly List<Behaviour> muted = new List<Behaviour>();

        // 선택지 창이 떠 있는 동안과 고른 직후 잠깐 꺼 두는 Yarn 대사 넘김 입력(LineAdvancer의 입력 컴포넌트와 액션).
        // 선택지 단추를 누른 그 누름이 대사 넘김으로도 들어가, 고른 갈래의 첫 줄을 보이기도 전에 넘기지 않게 한다.
        // 선택지는 키보드로만 고른다(VnOptionsLook: 화살표와 W, S로 옮기고 Space, Enter로 정한다. 포인터는 받지 않는다).
        // 정한 그 키는 이미 눌린 키라, 다시 켠 넘김 입력에는 새 누름으로 들어가지 않는다.
        // 고른 뒤 다음 내용이 오고 나서 AdvanceQuietFrames 프레임과 AdvanceQuietSeconds 초가 다 지나면 꺼 둔 것만 다시 켠다.
        // 일시정지(PauseMenu)는 켜져 있는 것만 끄고 되돌리므로, 여기서 꺼 둔 것은 멈춘 동안 켜지 않고 풀린 뒤에 켠다.
        const int AdvanceQuietFrames = 6;
        const float AdvanceQuietSeconds = 0.2f;
        readonly List<Behaviour> quietBehaviours = new List<Behaviour>();
        readonly List<UnityEngine.InputSystem.InputAction> quietActions = new List<UnityEngine.InputSystem.InputAction>();
        bool advanceQuiet;
        bool quietEnding;
        int quietUntilFrame;
        float quietUntilTime;

        /// <summary>선택지 때문에 대사 넘김 입력을 꺼 두고 있으면 참. 시험이 본다.</summary>
        public bool AdvanceQuiet => advanceQuiet;

        /// <summary>마지막으로 남긴 저장점. 시험이 본다.</summary>
        public VnChoicePoint LastSaved { get; private set; }

        // 차원문 앞 갈림(리본 선택지, VnContinue.PortalChoiceNode의 첫 선택지)을 저장점으로 적었으면 참.
        // 그 뒤(고른 갈래, 커진 고양이로 가는 길, 두 엔딩)의 줄과 선택지는 저장점을 덮어쓰지 않는다. 엔딩을 본 뒤의 이어하기가 차원문 앞에서 시작한다(현호님 12-19 10:45).
        bool pastPortal;

        /// <summary>차원문 앞 갈림을 지났으면 참. 시험이 본다.</summary>
        public bool PastPortal => pastPortal;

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
            RestoreQuiet();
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
            // 고른 갈래가 줄 없이 바로 다른 노드로 가도 꺼 둔 넘김 입력을 풀 차례를 잡는다.
            if (openOptionIds != null) ReleaseQuietSoon();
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
            // 미니게임에 져서 들른 게임 오버 대목이면 그 줄을 적지 않는다. 적으면 이어하기가 다시 게임 오버로 간다.
            // 이어하기 자리는 진행값(미니게임 진입 직전)이 맡는다. 적힌 자리가 이미 있는 것으로 친다.
            if (node == VnContinue.GameOverNode) return true;
            // 차원문 앞 갈림을 지난 뒤나 엔딩 안의 줄이면 적지 않는다. 적힌 차원문 앞 저장점이 그대로 이어하기 자리다.
            if (pastPortal || VnContinue.IsEndingNode(node)) return true;
            // 이 판에서 이미 지나간 선택지의 저장점이 있으면 그것이 이어하기 자리다. 나간 줄로 덮어쓰지 않는다(현호님 12-19 11:24, 11:50).
            // 선택지 저장점은 '처음부터'와 진행 저장이 지우므로, 남아 있는 것은 이 판의 마지막으로 지나간 선택지다.
            VnChoicePoint stored = VnChoiceSave.Load();
            if (stored != null && !stored.atLine) return true;
            VnChoicePoint point = Build();
            point.atLine = true;
            VnChoiceSave.Save(point);
            LastSaved = point;
            return true;
        }

        /// <summary>
        /// 미니게임으로 들어가는 명령(&lt;&lt;puzzle&gt;&gt;)이 막 돌 때 PuzzleCommand가 부른다. 그 명령 바로 앞에 지나온 대사 줄을 줄 단위 자리(atLine)로 만들어 돌려준다.
        /// 게임 오버 뒤 이어하기가 이 자리로 가(VnContinue.BeforeMinigameLine) 그 노드를 빨리 넘겨 그 줄에서 멈추고, 넘기면 미니게임이 다시 열린다.
        /// 배경, 초상, 배경음은 지금 것을 담는다. 이어하기가 빨리 넘기는 중이거나 지나온 줄이 없으면 null.
        /// </summary>
        public VnChoicePoint LastLinePoint()
        {
            if (target != null || string.IsNullOrEmpty(lineNode) || lineNode == VnContinue.GameOverNode) return null;
            var point = new VnChoicePoint
            {
                node = lineNode,
                atLine = true,
                optionIndex = linePicks.Count,
                picks = new List<string>(linePicks),
                lineCount = lineNodeCount,
                lineId = lineNodeId,
            };
            if (lineVariables.floats != null) foreach (var pair in lineVariables.floats) { point.floatNames.Add(pair.Key); point.floatValues.Add(pair.Value); }
            if (lineVariables.strings != null) foreach (var pair in lineVariables.strings) { point.stringNames.Add(pair.Key); point.stringValues.Add(pair.Value); }
            if (lineVariables.bools != null) foreach (var pair in lineVariables.bools) { point.boolNames.Add(pair.Key); point.boolValues.Add(pair.Value); }
            if (stage != null) stage.CaptureChoiceState(point);
            return point;
        }

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            ClosePick();
            lineCount++;
            lastLineId = line != null ? line.TextID : "";
            lineNode = node;
            lineNodeCount = lineCount;
            lineNodeId = lastLineId;
            linePicks.Clear();
            linePicks.AddRange(picks);
            lineVariables = nodeVariables;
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
            // 차원문 앞 갈림을 지난 뒤나 엔딩 안의 선택지는 저장점으로 적지 않는다(차원문 앞 저장점을 지킨다).
            if (!pastPortal && !VnContinue.IsEndingNode(node))
            {
                VnChoiceSave.Save(point);
                LastSaved = point;
            }
            if (node == VnContinue.PortalChoiceNode && point.optionIndex == 0) pastPortal = true;

            openOptionIds = new List<string>();
            foreach (DialogueOption option in dialogueOptions)
            {
                if (option != null) openOptionIds.Add(option.DialogueOptionID.ToString());
            }
            highlighted = null;
            QuietAdvance();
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
            if (advanceQuiet && quietEnding && Time.frameCount >= quietUntilFrame && Time.unscaledTime >= quietUntilTime
                && !BeforeJam.Core.PauseMenu.IsPaused)
                RestoreQuiet();
            if (openOptionIds == null) return;
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            if (selected == null) return;
            // 선택지가 들어간 칸만 본다. 빈 칸의 OptionItem.Option은 예외를 던지므로 읽지 않는다(VnOptionsLook.OptionOf).
            DialogueOption option = VnOptionsLook.OptionOf(selected.GetComponent<OptionItem>());
            if (option != null) highlighted = option.DialogueOptionID.ToString();
        }

        // 선택지 창 뒤에 무엇이 오면 그 창의 고름을 적는다.
        void ClosePick()
        {
            if (openOptionIds == null) return;
            ReleaseQuietSoon();
            picks.Add(highlighted != null && openOptionIds.Contains(highlighted) ? highlighted : "");
            openOptionIds = null;
            highlighted = null;
        }

        // 선택지 창이 뜰 때: LineAdvancer의 입력 컴포넌트와 넘김 액션 가운데 지금 켜져 있는 것만 끄고 기억한다(LineAdvancer 자신은 켜 둔다).
        void QuietAdvance()
        {
            quietEnding = false;
            if (advanceQuiet) return;
            advanceQuiet = true;
            foreach (Yarn.Unity.LineAdvancerInput.KeyCodes keys in FindObjectsByType<Yarn.Unity.LineAdvancerInput.KeyCodes>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                QuietBehaviour(keys);
            foreach (Yarn.Unity.LineAdvancerInput.LegacyInputAxes axes in FindObjectsByType<Yarn.Unity.LineAdvancerInput.LegacyInputAxes>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                QuietBehaviour(axes);
            foreach (Yarn.Unity.LineAdvancerInput.InputActions actions in FindObjectsByType<Yarn.Unity.LineAdvancerInput.InputActions>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                QuietBehaviour(actions);
                QuietAction(actions.hurryUpLineAction);
                QuietAction(actions.nextLineAction);
                QuietAction(actions.hurryUpOptionsAction);
                QuietAction(actions.cancelDialogueAction);
            }
        }

        void QuietBehaviour(Behaviour behaviour)
        {
            if (behaviour == null || !behaviour.enabled) return;
            behaviour.enabled = false;
            quietBehaviours.Add(behaviour);
        }

        void QuietAction(UnityEngine.InputSystem.InputActionReference reference)
        {
            UnityEngine.InputSystem.InputAction action = reference != null ? reference.action : null;
            if (action == null || !action.enabled || quietActions.Contains(action)) return;
            action.Disable();
            quietActions.Add(action);
        }

        // 선택지 뒤에 무엇이 왔다: 지금부터 AdvanceQuietFrames 프레임과 AdvanceQuietSeconds 초 뒤에 꺼 둔 넘김 입력을 켠다(Update).
        void ReleaseQuietSoon()
        {
            if (!advanceQuiet) return;
            quietEnding = true;
            quietUntilFrame = Time.frameCount + AdvanceQuietFrames;
            quietUntilTime = Time.unscaledTime + AdvanceQuietSeconds;
        }

        // QuietAdvance가 끈 것만 다시 켠다. 그 사이 사라진 것은 건너뛴다.
        void RestoreQuiet()
        {
            if (!advanceQuiet) return;
            advanceQuiet = false;
            quietEnding = false;
            foreach (Behaviour b in quietBehaviours)
            {
                if (b != null) b.enabled = true;
            }
            quietBehaviours.Clear();
            foreach (UnityEngine.InputSystem.InputAction action in quietActions)
            {
                action?.Enable();
            }
            quietActions.Clear();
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
