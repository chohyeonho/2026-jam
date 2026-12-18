using System;
using UI.AimChoice;
using UnityEngine;
using Yarn.Unity;

namespace Bootstrap
{
    /// <summary>
    /// 앨리스 예시 씬의 시작 스크립트. Yarn 명령을 등록하고 과녁 모듈과 대화를 잇는다.
    /// - &lt;&lt;show_window 이름&gt;&gt;, &lt;&lt;hide_window 이름&gt;&gt; → WindowCommands (시계 창이 event로 받는다)
    /// - &lt;&lt;aim_shake 배율&gt;&gt; → AimChoicePresenter.SetSwayMultiplier (토끼가 재촉하면 흔들림이 커진다)
    /// - C에서 제한 시간이 끝나면 대화를 멈추고 Alice_001_A 처음으로 돌린다.
    /// </summary>
    public sealed class AliceSampleBootstrap : MonoBehaviour
    {
        [Tooltip("장면의 Dialogue Runner. Start Automatically는 끄고 이 스크립트가 시작한다.")]
        [SerializeField] DialogueRunner runner;

        [Tooltip("Options Presenter 대신 넣은 과녁식 선택 presenter.")]
        [SerializeField] AimChoicePresenter aim;

        [Tooltip("show_window, hide_window 명령의 처리기.")]
        [SerializeField] WindowCommands windows;

        [Tooltip("처음과 시간 초과 뒤에 시작할 노드.")]
        [SerializeField] string startNode = "Alice_001_A";

        [Tooltip("시간 초과로 처음으로 돌아갈 때 Yarn 변수와 한 번만 보이는 줄(once)을 지운다. 끄면 주운 것은 빠진 채 돌아간다.")]
        [SerializeField] bool clearStateOnTimeout = true;

        bool restarting;

        /// <summary>시간 초과로 처음으로 돌아간 수. 봇이 길 7에서 본다.</summary>
        public int TimeoutRestarts { get; private set; }
        /// <summary>대본이 D 끝까지 가 '다과회로 이어짐' 화면으로 갈 때.</summary>
        public event Action SceneEnded;
        /// <summary>시간 초과로 처음으로 돌아갔을 때.</summary>
        public event Action RestartedFromTimeout;
        public bool HasEnded { get; private set; }

        void Awake()
        {
            // 람다로 감싸 넘긴다. 메서드를 그대로 넘기면 Yarn 소스 생성기가 이 명령을 대상 GameObject 이름부터 받는
            // 인스턴스 명령으로 만들어 먼저 가로채고, <<show_window clock>>에서 인자 수가 맞지 않는다며 실패한다(PuzzleCommand와 같다).
            runner.AddCommandHandler("show_window", (Action<string>)(windowName => windows.Show(windowName)));
            // 람다로 감싼다(위와 같은 까닭).
            runner.AddCommandHandler("hide_window", (Action<string>)(windowName => windows.Hide(windowName)));
            // 람다로 감싼다(위와 같은 까닭).
            runner.AddCommandHandler("aim_shake", (Action<float>)(multiplier => aim.SetSwayMultiplier(multiplier)));
            aim.TimeLimitEnded += OnTimeLimitEnded;
        }

        void Start()
        {
            aim.ResetRun();
            RunFromStart();
        }

        int runs;

        // Yarn Spinner 3.3의 DialogueRunner는 C#에서 onDialogueComplete를 내놓지 않는다.
        // RunDialogue가 돌려주는 YarnTask는 대화가 끝날 때 끝나므로(DialogueRunner.cs RunDialogue 끝의 TrySetResult) 그것을 기다린다.
        // 시간 초과로 멈춘 옛 판의 끝은 판 번호로 거른다.
        async void RunFromStart()
        {
            int run = ++runs;
            await runner.RunDialogue(startNode);
            if (run == runs)
            {
                OnDialogueComplete();
            }
        }

        void OnDestroy()
        {
            if (aim != null)
            {
                aim.TimeLimitEnded -= OnTimeLimitEnded;
            }

            if (runner != null)
            {
                runner.RemoveCommandHandler("show_window");
                runner.RemoveCommandHandler("hide_window");
                runner.RemoveCommandHandler("aim_shake");
            }
        }

        async void OnTimeLimitEnded()
        {
            if (restarting)
            {
                return;
            }

            restarting = true;
            try
            {
                await runner.Stop();
                if (clearStateOnTimeout && runner.VariableStorage != null)
                {
                    runner.VariableStorage.Clear();
                }

                windows.Hide("clock");
                aim.SetSwayMultiplier(1f);
                aim.ResetRun();
                TimeoutRestarts++;
                RunFromStart();
                RestartedFromTimeout?.Invoke();
            }
            finally
            {
                restarting = false;
            }
        }

        void OnDialogueComplete()
        {
            if (restarting)
            {
                return;
            }

            HasEnded = true;
            SceneEnded?.Invoke();
        }
    }
}
