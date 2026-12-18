// order 289 temp check, branch tportal only, never merged.
// call: unity-test <worktree> EditMode PortalSuckFxShots TestName
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PortalSuckFxShots
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\";
    const string Attachment = @"C:\Users\robor\Documents\GitHub\DJ\tmp\attachments\031839_orca-paste-1797617914351-9aeb3581-679c-4dd6-b21a-597338f6e927.png";
    const string PortalPng = "Assets/Art/Stage/VN/Bg_CatPortalEnterSketch.png";
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    static string Report => Folder + "차원문효과_look.txt";

    static void Append(string line)
    {
        try { File.AppendAllText(Report, line + "\n"); } catch (Exception) { }
    }

    static void Shoot(Camera cam, Image background, string name, float time)
    {
        Canvas.ForceUpdateCanvases();
        Transform t = background.transform.Find(PortalSuckFx.ObjectName);
        PortalSuckFx fx = t != null ? t.GetComponent<PortalSuckFx>() : null;
        if (fx != null) fx.SetTime(time);
        Canvas.ForceUpdateCanvases();
        RenderTexture rt = cam.targetTexture;
        cam.Render();
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = before;
        string path = Folder + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        var fxRect = t as RectTransform;
        var bgRect = background.rectTransform;
        Append("shot " + name + ": time " + time + " fx " + (fx != null) + " motes " + (fx != null ? fx.MoteCount : 0)
            + " background rect " + bgRect.rect.size.ToString("0") + " fx rect " + (fxRect != null ? fxRect.rect.size.ToString("0") : "none")
            + " exists " + File.Exists(path));
        if (fx != null)
        {
            int shown = 0;
            foreach (Image image in t.GetComponentsInChildren<Image>())
                if (image.enabled) shown++;
            Append("  motes shown " + shown);
        }
    }

    [UnityTest]
    public IEnumerator Shots()
    {
        LogAssert.ignoreFailingMessages = true;
        Append("begin " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        string guid = AssetDatabase.AssetPathToGUID(PortalPng);
        string scenePath = null;
        foreach (string g in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            try
            {
                if (File.ReadAllText(path).Contains(guid)) { scenePath = path; break; }
            }
            catch (Exception) { }
        }
        Append("portal guid " + guid + " first scene naming it " + scenePath);
        string stageGuid = AssetDatabase.AssetPathToGUID("Assets/Scripts/VN/VisualNovelStage.cs");
        var candidates = new List<string>();
        foreach (string g in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            try
            {
                string text = File.ReadAllText(path);
                if (text.Contains(guid)) candidates.Insert(0, path);
                else if (text.Contains(stageGuid)) candidates.Add(path);
            }
            catch (Exception) { }
        }
        VisualNovelStage stage = null;
        foreach (string path in candidates)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            yield return null;
            VisualNovelStage found = UnityEngine.Object.FindFirstObjectByType<VisualNovelStage>(FindObjectsInactive.Include);
            Append("scene " + path + " stage " + (found != null));
            if (found != null && typeof(VisualNovelStage).GetField("background", Any).GetValue(found) as Image != null)
            {
                stage = found;
                break;
            }
        }
        Assert.IsNotNull(stage, "no VisualNovelStage");
        var background = (Image)typeof(VisualNovelStage).GetField("background", Any).GetValue(stage);
        var list = (List<VisualNovelStage.NamedSprite>)typeof(VisualNovelStage).GetField("backgrounds", Any).GetValue(stage);
        string portalName = null, otherName = null;
        foreach (VisualNovelStage.NamedSprite entry in list)
        {
            if (entry.sprite == null) continue;
            if (AssetDatabase.GetAssetPath(entry.sprite) == PortalPng) portalName = entry.name;
            else if (otherName == null) otherName = entry.name;
        }
        Append("portal background name " + portalName + " other " + otherName + " settings "
            + (Resources.Load<PortalSuckFxSettings>(PortalSuckFxSettings.ResourcePath) != null));

        var camGo = new GameObject("tportal cam");
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        cam.targetTexture = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas) continue;
            Append("canvas " + c.name + " mode " + c.renderMode + " order " + c.sortingOrder);
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 5f;
        }
        yield return null;
        yield return null;

        if (portalName != null)
        {
            stage.ShowBackground(portalName);
            yield return null;
            Shoot(cam, background, "차원문효과_스케치", 0.5f);
        }

        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(Attachment));
        int x0 = Mathf.RoundToInt(tex.width * 706f / 2421f), x1 = Mathf.RoundToInt(tex.width * 1714f / 2421f);
        Sprite real = Sprite.Create(tex, new Rect(x0, 0, x1 - x0, tex.height), new Vector2(0.5f, 0.5f), 100f);
        real.name = "Bg_CatPortalEnter_real";
        list.Add(new VisualNovelStage.NamedSprite { name = "tportal_real", sprite = real });
        stage.ShowBackground("tportal_real");
        yield return null;
        Append("real art " + tex.width + "x" + tex.height + " crop " + x0 + ".." + x1 + " current " + stage.CurrentBackground);
        // 게임이 지금 띄우는 방식(화면을 꽉 채우고 넘치는 쪽을 자른다)
        Shoot(cam, background, "차원문효과_채움_1", 0.5f);
        Shoot(cam, background, "차원문효과_채움_2", 1.0f);
        // 그림 전체가 보이게(화면 높이에 맞춤): 타원 밖으로 새는지 보는 그림
        var fitter = background.GetComponent<AspectRatioFitter>();
        if (fitter != null) fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        yield return null;
        Shoot(cam, background, "차원문효과_1", 0.5f);
        Shoot(cam, background, "차원문효과_2", 1.0f);

        if (otherName != null)
        {
            stage.ShowBackground(otherName);
            yield return null;
            Append("after other background '" + otherName + "': fx child " + (background.transform.Find(PortalSuckFx.ObjectName) != null));
        }
        Append("end");
    }
}
