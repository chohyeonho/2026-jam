using System;
using System.Collections.Generic;
using BeforeJam.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace BeforeJam.Flow
{
    /// <summary>
    /// Yarn 명령 &lt;&lt;puzzle 번호&gt;&gt;. 퍼즐 씬을 VN 씬 위에 더해 열고(Additive),
    /// PuzzleFlow.Finish가 올 때까지 대화를 세운 뒤, 결과를 $puzzle_cleared에 넣고 그 씬만 닫는다.
    /// 대화는 명령 다음 줄에서 잇는다. 퍼즐 중에는 VN의 캔버스와 카메라를 끈다.
    /// </summary>
    public sealed class PuzzleCommand : MonoBehaviour
    {
        const string CommandName = "puzzle";
        const string ClearedVariable = "$puzzle_cleared";

        [SerializeField] DialogueRunner runner;
        [SerializeField] PuzzleFlowSettings settings;
        [Tooltip("퍼즐 중에 끌 VN 캔버스")]
        [SerializeField] Canvas[] vnCanvases = new Canvas[0];
        [Tooltip("퍼즐 중에 끌 VN 카메라")]
        [SerializeField] Camera[] vnCameras = new Camera[0];

        // 퍼즐 씬이 덧붙어 열리는 동안 끈 AudioListener들. 퍼즐이 끝나면 이것만 다시 켠다(원래 꺼져 있던 것은 켜지 않는다).
        readonly List<AudioListener> mutedListeners = new List<AudioListener>();
        string loadingScene;

        void Awake()
        {
            // 람다로 감싸 넘긴다. 메서드를 그대로 넘기면 Yarn 소스 생성기가 이 명령을 대상 GameObject 이름부터 받는
            // 인스턴스 명령으로 만들어 먼저 가로채고, <<puzzle 1>>에서 인자 수가 맞지 않는다며 실패한다(VisualNovelStage와 같다).
            // Yarn의 명령 표는 전역 하나라서 YarnCommands로 걸어, 앞 판이나 앞 씬의 것이 남아 있으면 바꿔 건다.
            YarnCommands.Bind(this, CommandName, (Func<int, YarnTask>)(number => RunPuzzle(number)));
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnPuzzleSceneLoaded;
            RestoreListeners();
            // DialogueRunner가 먼저 파괴됐어도 푼다.
            YarnCommands.Unbind(this, CommandName);
        }

        /// <summary>
        /// 결과를 $puzzle_cleared에 넣는다. 쥐고 있던 DialogueRunner가 파괴됐으면(퍼즐 중에 VN 씬이 다시 열린 때 등)
        /// 살아 있는 것을 다시 찾고, 그것도 없으면 넣지 않는다.
        /// </summary>
        void SetCleared(bool cleared)
        {
            if (runner == null) runner = FindAnyObjectByType<DialogueRunner>();
            if (runner == null)
            {
                Debug.LogWarning($"PuzzleCommand: 살아 있는 DialogueRunner가 없어 {ClearedVariable}에 {cleared}를 넣지 못했다.");
                return;
            }
            runner.VariableStorage.SetValue(ClearedVariable, cleared);
        }

        /// <summary>Yarn은 돌려준 YarnTask가 끝날 때까지 다음 줄로 가지 않는다.</summary>
        public async YarnTask RunPuzzle(int number)
        {
            string scene = settings != null ? settings.SceneFor(number) : null;
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogError($"PuzzleCommand: {number}번 퍼즐 씬 이름이 없다(PuzzleFlowSettings).", this);
                SetCleared(false);
                return;
            }

            if (PuzzleFlow.IsRunning)
            {
                Debug.LogWarning($"PuzzleCommand: 이미 {PuzzleFlow.Number}번 퍼즐이 열려 있다. {number}번 퍼즐은 열지 않는다.", this);
                return;
            }

            // 미니게임으로 들어가는 이 명령 바로 앞에 지나온 대사 줄의 자리. 화면을 어둡게 하고 퍼즐 곡을 틀기 전에 그때의 배경, 초상, 배경음과 함께 잡는다.
            // 진행값을 '미니게임에 닿음'으로 적을 때 함께 적어, 게임 오버 뒤 이어하기가 그 줄에서 다시 시작하고 넘기면 미니게임이 다시 열린다.
            BeforeJam.VN.VnChoiceWatch watch = FindAnyObjectByType<BeforeJam.VN.VnChoiceWatch>();
            BeforeJam.VN.VnChoicePoint lineBefore = watch != null ? watch.LastLinePoint() : null;

            bool finished = false;
            Action<bool> onFinished = _ => finished = true;
            PuzzleFlow.Finished += onFinished;
            try
            {
                await ScreenFade.Instance.FadeOut();
                SetVnShown(false);
                PuzzleFlow.Begin(number);
                // 화면이 어두운 동안 이번 도전 횟수의 퍼즐 곡으로 넘긴다. 비었으면 VN 배경음이 이어진다.
                AudioClip puzzleBgm = settings.BgmForAttempt(PuzzleFlow.Attempts);
                if (puzzleBgm != null) SoundManager.PlayBgm(puzzleBgm);
                // 미니게임에 닿았다. 못 깬 채 나가면 메인화면의 이어하기가 미니게임 진입 직전에서 불러온다.
                BeforeJam.VN.VnContinue.Save(BeforeJam.VN.VnContinue.MinigameReached);
                // 이어하기가 다시 시작할 줄: 이 명령 바로 앞 대사 줄. 지면 게임 오버(VisualNovelStage.GameOver)가 진행값을 다시 적어도 이 자리는 남는다.
                if (lineBefore != null) BeforeJam.VN.VnContinue.SaveBeforeMinigameLine(lineBefore);

                // 씬이 붙는 그 프레임(sceneLoaded, 그 씬의 Awake와 OnEnable 뒤, 첫 프레임 전)에 리스너를 하나로 줄인다.
                loadingScene = scene;
                SceneManager.sceneLoaded += OnPuzzleSceneLoaded;
                AsyncOperation load = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
                if (load == null)
                {
                    // 씬이 EditorBuildSettings에 없으면 null이 온다. 실패한 것으로 보고 대화를 잇는다.
                    Debug.LogError($"PuzzleCommand: 씬 '{scene}'을 열지 못했다. EditorBuildSettings에 넣었는지 본다.", this);
                    PuzzleFlow.Finish(false);
                    SetCleared(false);
                    return;
                }

                await YarnTask.WaitUntil(() => load.isDone);
                await ScreenFade.Instance.FadeIn();
                // 퍼즐 도중에 일시정지의 '메인화면'으로 나가면 PuzzleFlow.Abandon 이 Finished 를 부르지 않아 finished 가 서지 않는다.
                // 그때 이 VN 씬(과 이 오브젝트)은 사라지니 여기서 그만둔다. 남아 기다리면 이어하기로 다시 연 퍼즐의 Finish 에
                // 이 옛 판도 깨어나 같은 퍼즐 씬을 한 번 더 내리려 한다('Scene to unload is invalid').
                await YarnTask.WaitUntil(() => finished || this == null);
                if (this == null) return;

                SetCleared(PuzzleFlow.LastCleared);
                // 미니게임을 깼다. 이제 이어하기는 갈래 직전에서 불러온다.
                if (PuzzleFlow.LastCleared) BeforeJam.VN.VnContinue.Save(BeforeJam.VN.VnContinue.MinigameCleared);
                // 못 깼다. 이 판의 이어하기 자리는 다시 미니게임 진입 직전이다. 게임 오버 뒤 메인화면의 이어하기가 그리로 간다.
                // 그 사이에 남은 이어하기 저장점(퍼즐 도중 메인화면으로 나간 줄 등)은 Save 가 지운다. 완화 횟수(MeteorEasing)는 건드리지 않는다.
                else BeforeJam.VN.VnContinue.Save(BeforeJam.VN.VnContinue.MinigameReached);
                await ScreenFade.Instance.FadeOut();

                // 어두워지는 동안 VN 씬이 Single 로 다시 열렸으면 퍼즐 씬은 이미 함께 내려갔다. 로드돼 있을 때만 내린다.
                Scene opened = SceneManager.GetSceneByName(scene);
                if (opened.IsValid() && opened.isLoaded)
                {
                    AsyncOperation unload = SceneManager.UnloadSceneAsync(opened);
                    if (unload != null)
                    {
                        await YarnTask.WaitUntil(() => unload.isDone);
                    }
                }

            }
            finally
            {
                PuzzleFlow.Finished -= onFinished;
                SceneManager.sceneLoaded -= OnPuzzleSceneLoaded;
                loadingScene = null;
                RestoreListeners();
                // 이 VN 씬이 사라졌으면(메인화면으로 나감) 새 씬의 소리와 화면을 건드리지 않는다.
                if (this != null)
                {
                    // 퍼즐 곡이 돌든, 퍼즐이 배경음을 멈췄든(정리 끝, TailSoundSettings) VN의 기본 배경음으로 돌아간다. 같은 곡이면 잇는다.
                    SoundManager.PlayVnDefaultBgm();
                    SetVnShown(true);
                    // 여기서 밝히지 않는다. 밝히면 퍼즐 앞의 VN 화면(1층 배경과 이정)이 보인 뒤에야 대본의 다음 명령
                    // (Floor1_After의 이정 내리기와 차원문 배경)이 돈다. 어두운 채 두고 다음 대사 줄이 뜰 때 밝힌다(VnSpeakerWatch).
                    ScreenFade.Instance.HoldDark();
                }
            }
        }

        void OnPuzzleSceneLoaded(Scene loaded, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Additive || loaded.name != loadingScene) return;
            SceneManager.sceneLoaded -= OnPuzzleSceneLoaded;
            KeepOnlyListenerOf(loaded);
        }

        /// <summary>
        /// 퍼즐 씬에 켜진 AudioListener가 있으면 그것 하나만 남기고, VN 카메라 쪽과 DontDestroyOnLoad 쪽(SoundManager 등)의
        /// 켜진 리스너를 끈다. 퍼즐 씬에 없으면 아무것도 끄지 않아 VN 쪽 리스너로 계속 들린다.
        /// Camera.enabled를 꺼도 같은 오브젝트의 AudioListener는 켜진 채라서 따로 끈다.
        /// </summary>
        void KeepOnlyListenerOf(Scene puzzleScene)
        {
            AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            bool puzzleHasListener = false;
            foreach (AudioListener listener in listeners)
            {
                if (listener != null && listener.isActiveAndEnabled && listener.gameObject.scene == puzzleScene)
                {
                    puzzleHasListener = true;
                    break;
                }
            }

            if (!puzzleHasListener) return;

            foreach (AudioListener listener in listeners)
            {
                if (listener == null || listener.gameObject.scene == puzzleScene || !listener.isActiveAndEnabled) continue;
                listener.enabled = false;
                mutedListeners.Add(listener);
            }
        }

        void RestoreListeners()
        {
            foreach (AudioListener listener in mutedListeners)
            {
                if (listener != null) listener.enabled = true;
            }

            mutedListeners.Clear();
        }

        void SetVnShown(bool shown)
        {
            foreach (Canvas canvas in vnCanvases)
            {
                if (canvas != null) canvas.enabled = shown;
            }

            foreach (Camera cam in vnCameras)
            {
                if (cam != null) cam.enabled = shown;
            }
        }
    }
}
