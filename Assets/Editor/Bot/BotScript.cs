// The play bot's script: the steps PlayBot plays through the real input path.
// Sources (copied as method, not code):
// - C:\Users\robor\Documents\GitHub\DJ\.wiki\engineering\wiki\references\플레이 상태 재현 방식.md:24-30 ('봇의 규약': input only, a goal is one piece of evidence such as a scene reached)
// - C:\Users\robor\Documents\GitHub\DJ\.wiki\engineering\wiki\references\Unity 확인 영상과 가상 입력.md:27 (a key is held for game time, not for frames)
// Kept in the editor assembly: nothing at run time reads it.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EditorBot
{
    /// <summary>What a step waits to see before the next step starts.</summary>
    public enum BotEvidence
    {
        /// <summary>Nothing: the step ends when its key is let go.</summary>
        None = 0,

        /// <summary>A scene of this name is loaded.</summary>
        Scene = 1,

        /// <summary>A field or property of a component in the scene reads as the expected text.</summary>
        Value = 2,
    }

    /// <summary>One step: press a key for a while, then wait for one piece of evidence.</summary>
    [Serializable]
    public sealed class BotStep
    {
        [Tooltip("What this step is for, written into the result.")]
        public string note = "";

        [Tooltip("The key the virtual keyboard presses when the step starts. None presses nothing.")]
        public Key key = Key.None;

        [Tooltip("How long the key is held, in game seconds (Time.time), not frames.")]
        [Min(0f)] public float holdSeconds = 0.2f;

        [Tooltip("What the step waits to see. When it is seen, every key is let go and the next step starts.")]
        public BotEvidence evidence = BotEvidence.None;

        [Tooltip("For Scene evidence: the scene name that must be loaded, such as Game.")]
        public string sceneName = "";

        [Tooltip("For Value evidence: the component's class name, short or with its namespace, such as KeyPressCounter.")]
        public string valueType = "";

        [Tooltip("For Value evidence: the field or property read on that component, such as Count.")]
        public string valueMember = "";

        [Tooltip("For Value evidence: the text the value must read as (invariant culture), such as 1.")]
        public string expected = "";

        [Tooltip("Seconds of real time the step may take from its start. Past it the run ends as a failure.")]
        [Min(0.1f)] public float timeoutSeconds = 10f;
    }

    /// <summary>A play bot script asset: the scene play starts in and the steps played in order.</summary>
    [CreateAssetMenu(fileName = "BotScript", menuName = "Play Bot/Bot Script")]
    public sealed class BotScript : ScriptableObject
    {
        [Tooltip("The scene asset path play starts in, such as Assets/Scenes/DoNotBuild/SampleScene.unity. Empty starts in the scene open now.")]
        public string startScene = "";

        [Tooltip("The steps, played in order. The run succeeds when the last step's evidence is seen.")]
        public List<BotStep> steps = new List<BotStep>();
    }
}
