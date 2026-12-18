using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using BrunoMikoski.AnimationSequencer;
using DG.DOTweenEditor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Temporary check, only on the work branch: builds an Animation Sequencer with a move step and a scale step
// in a new temp scene and plays it the way its inspector's preview bar does, through DOTweenEditorPreview,
// without play mode.
public class JuicePreviewTmpTests
{
    const string Folder = "Assets/JuicePreviewTmp";
    const string ScenePath = Folder + "/JuicePreviewTmp.unity";
    const string ValuesFile = "C:/Users/robor/Documents/GitHub/DJ/tmp/juice_preview_values_140.txt";

    static string V(Vector3 v) => $"({v.x:0.000}, {v.y:0.000}, {v.z:0.000})";

    [UnityTest]
    public IEnumerator PreviewMovesThenScales()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("Juice");
        go.transform.position = Vector3.zero;
        go.transform.localScale = Vector3.one;
        var controller = go.AddComponent<AnimationSequencerController>();

        var move = new MoveToPositionDOTweenActionBase { Position = new Vector3(3f, 0f, 0f) };
        var scale = new ScaleDOTweenAction { Scale = new Vector3(2f, 2f, 2f) };
        var moveStep = new DOTweenAnimationStep { Duration = 0.5f, Actions = new DOTweenActionBase[] { move } };
        moveStep.SetTarget(go);
        var scaleStep = new DOTweenAnimationStep { Duration = 0.5f, Actions = new DOTweenActionBase[] { scale } };
        scaleStep.SetTarget(go);
        typeof(AnimationSequencerController)
            .GetField("animationSteps", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(controller, new AnimationStepBase[] { moveStep, scaleStep });
        EditorSceneManager.SaveScene(scene, ScenePath);

        Vector3 startPos = go.transform.position, startScale = go.transform.localScale;
        bool playMode = Application.isPlaying;
        DOTweenEditorPreview.Start();
        controller.Play();
        DOTweenEditorPreview.PrepareTweenForPreview(controller.PlayingSequence);

        var clock = Stopwatch.StartNew();
        Vector3 pos1 = default, scale1 = default, pos2 = default, scale2 = default;
        bool got1 = false, got2 = false;
        while (clock.Elapsed.TotalSeconds < 2.0)
        {
            double t = clock.Elapsed.TotalSeconds;
            if (!got1 && t >= 0.25) { pos1 = go.transform.position; scale1 = go.transform.localScale; got1 = true; }
            if (!got2 && t >= 0.75) { pos2 = go.transform.position; scale2 = go.transform.localScale; got2 = true; }
            yield return null;
        }
        Vector3 endPos = go.transform.position, endScale = go.transform.localScale;
        bool previewing = DOTweenEditorPreview.isPreviewing;

        DOTweenEditorPreview.Stop(true);
        controller.ResetToInitialState();
        Vector3 resetPos = go.transform.position, resetScale = go.transform.localScale;

        string values =
            $"play mode {playMode}\n" +
            $"start pos {V(startPos)} scale {V(startScale)}\n" +
            $"t~0.25s pos {V(pos1)} scale {V(scale1)}\n" +
            $"t~0.75s pos {V(pos2)} scale {V(scale2)}\n" +
            $"t~2.0s pos {V(endPos)} scale {V(endScale)} previewing {previewing}\n" +
            $"after stop and reset pos {V(resetPos)} scale {V(resetScale)}\n";
        File.WriteAllText(ValuesFile, values);
        UnityEngine.Debug.Log(values);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Assert.Greater(pos1.x, 0.01f, values);
        Assert.AreEqual(3f, endPos.x, 0.01f, values);
        Assert.AreEqual(2f, endScale.x, 0.01f, values);
    }
}
