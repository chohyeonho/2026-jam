// order 290 temp check, branch tsettings only, never merged.
// Follows Assets/Editor/Tests/MenuShots.cs of origin/tmenu2 (8206ab6) of this repository.
// call: unity-test <worktree> EditMode SettingsShots TestName
using System;
using System.Collections;
using System.IO;
using BeforeJam.Core;
using BeforeJam.VN;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SettingsShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string ScenePath = "Assets/Scenes/VN/VNMain.unity";
    static string Report => Folder + "설정_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static string Head()
    {
        try
        {
            string git = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".git");
            string dir = git;
            if (File.Exists(git))
            {
                string t = File.ReadAllText(git).Trim();
                if (t.StartsWith("gitdir:")) dir = t.Substring(7).Trim();
            }
            string head = File.ReadAllText(Path.Combine(dir, "HEAD")).Trim();
            return head.Length >= 40 && !head.StartsWith("ref:") ? head.Substring(0, 7) : head;
        }
        catch (Exception e) { return "HEAD unread: " + e.Message; }
    }

    static void ClearKeys()
    {
        PlayerPrefs.DeleteKey(GameSettings.MasterKey);
        PlayerPrefs.DeleteKey(GameSettings.BgmKey);
        PlayerPrefs.DeleteKey(GameSettings.SfxKey);
        PlayerPrefs.DeleteKey("vn.progress");
        PlayerPrefs.Save();
    }

    static IEnumerator Wait(double seconds)
    {
        double t = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t < seconds) yield return null;
    }

    static VnMainMenu ShownMenu()
    {
        foreach (VnMainMenu m in UnityEngine.Object.FindObjectsByType<VnMainMenu>(FindObjectsSortMode.None))
        {
            if (m != null && m.IsShown) return m;
        }
        return null;
    }

    static string ScreenRect(RectTransform rect)
    {
        var c = new Vector3[4];
        rect.GetWorldCorners(c);
        return "x " + c[0].x.ToString("0") + ".." + c[2].x.ToString("0") + " y " + c[0].y.ToString("0") + ".." + c[2].y.ToString("0")
            + " (from bottom left)";
    }

    static void LookTexts(string when, Component rootOf)
    {
        foreach (TMP_Text t in rootOf.GetComponentsInChildren<TMP_Text>(true))
        {
            t.ForceMeshUpdate();
            string missing = "";
            if (t.font != null)
            {
                foreach (char ch in t.text)
                {
                    if (ch == ' ') continue;
                    if (!t.font.HasCharacter(ch, true)) missing += ch;
                }
            }
            Append(when + " text '" + t.text + "' on " + t.transform.parent.name + "/" + t.name + " font=" + (t.font != null ? t.font.name : "none")
                + " size=" + t.fontSize + " missing='" + missing + "'");
        }
    }

    static void LookPanel(string when)
    {
        SettingsPanel panel = SettingsPanel.Current;
        Append(when + " SettingsPanel.IsOpen=" + SettingsPanel.IsOpen);
        if (panel == null) return;
        foreach (SoundChannel ch in new[] { SoundChannel.Master, SoundChannel.Bgm, SoundChannel.Sfx })
        {
            Slider s = panel.SliderFor(ch);
            var handle = s.handleRect;
            var c = new Vector3[4];
            handle.GetWorldCorners(c);
            float handleMid = (c[0].x + c[2].x) * 0.5f;
            ((RectTransform)s.transform).GetWorldCorners(c);
            Append(when + " slider " + ch + ": value " + s.value + " min " + s.minValue + " max " + s.maxValue + " whole " + s.wholeNumbers
                + " text '" + panel.ValueLabelFor(ch).text + "' GameSettings " + GameSettings.GetPercent(ch) + "% handle mid x " + handleMid.ToString("0")
                + " bar x " + c[0].x.ToString("0") + ".." + c[2].x.ToString("0") + " (bar middle " + ((c[0].x + c[2].x) * 0.5f).ToString("0") + ")");
        }
        Append(when + " gains: Master " + GameSettings.GainFor(SoundChannel.Master).ToString("0.####") + " Bgm " + GameSettings.GainFor(SoundChannel.Bgm).ToString("0.####")
            + " Sfx " + GameSettings.GainFor(SoundChannel.Sfx).ToString("0.####")
            + " CombinedGain(master, bgm) " + GameSettings.CombinedGain(GameSettings.MasterPercent, GameSettings.BgmPercent).ToString("0.####")
            + " PercentToDb(master) " + GameSettings.PercentToDb(GameSettings.MasterPercent).ToString("0.####"));
        Append(when + " fullscreen toggle isOn=" + panel.FullscreenToggle.isOn + " GameSettings.IsFullscreen=" + GameSettings.IsFullscreen);
    }

    static IEnumerator Snap(string file)
    {
        string path = Folder + file;
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int w = 0; w < 300 && !File.Exists(path); w++) yield return null;
        Append(file + " exists " + File.Exists(path));
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            try { File.WriteAllText(Report, Head() + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n"); } catch (Exception) { }
            ClearKeys();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        yield return new EnterPlayMode();
        LogAssert.ignoreFailingMessages = true;

        VnMainMenu menu = null;
        double start = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - start < 15)
        {
            menu = ShownMenu();
            if (menu != null) break;
            yield return null;
        }
        Append("menu shown=" + (menu != null) + " after " + (EditorApplication.timeSinceStartup - start).ToString("0.0") + "s Screen " + Screen.width + "x" + Screen.height);
        yield return Wait(1.5);

        if (menu != null)
        {
            foreach (Button b in menu.GetComponentsInChildren<Button>(true))
            {
                Append("menu button " + b.gameObject.name + ": " + ScreenRect((RectTransform)b.transform) + " interactable=" + b.interactable);
            }
            menu.Select(2);
            Append("menu Select(2) -> Selected=" + menu.Selected + " IsSettingsShown=" + menu.IsSettingsShown);
            LookTexts("menu", menu);
            yield return Wait(0.3);
            yield return Snap("설정_메인화면.png");
            for (int w = 0; w < 4; w++) yield return null;

            menu.OpenSettings();
            yield return Wait(0.5);
            Append("OpenSettings -> IsSettingsShown=" + menu.IsSettingsShown);
            LookPanel("open");
            if (SettingsPanel.Current != null) LookTexts("panel", SettingsPanel.Current);
            yield return Snap("설정_창.png");
            for (int w = 0; w < 4; w++) yield return null;

            if (SettingsPanel.Current != null)
            {
                SettingsPanel.Current.SliderFor(SoundChannel.Master).value = 200f;
                yield return Wait(0.3);
                LookPanel("master 200");
                yield return Snap("설정_창_200.png");
                for (int w = 0; w < 4; w++) yield return null;

                SettingsPanel.Current.SliderFor(SoundChannel.Master).value = 0f;
                yield return Wait(0.3);
                LookPanel("master 0");

                SettingsPanel.Current.SliderFor(SoundChannel.Master).value = 100f;
                yield return Wait(0.2);
                LookPanel("master 100 again");

                SettingsPanel.Close();
                yield return Wait(0.3);
                Append("Close -> IsOpen=" + SettingsPanel.IsOpen + " menu.IsSettingsShown=" + menu.IsSettingsShown + " menu.IsShown=" + menu.IsShown);
            }
        }

        ClearKeys();
        yield return new ExitPlayMode();
        ClearKeys();
        Append("end");
    }
}
