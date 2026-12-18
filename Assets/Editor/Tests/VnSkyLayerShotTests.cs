// 시험 가지 tsky 만: 하늘 겹 두 겹이 도는지 2초 사이를 두고 두 장 찍는다.
using System.Collections;
using System.IO;
using System.Reflection;
using BeforeJam.VN;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class VnSkyLayerShotTests
{
    const string Folder = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1";

    [UnityTest]
    public IEnumerator SkyLayerRipplesBehindCutout()
    {
        Sprite skySprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Stage/VN/Bg_Storefront.png");
        Assert.IsNotNull(skySprite, "sky stand-in missing");

        // 앞 겹: 위 45%가 투명한 임시 누끼.
        var tex = new Texture2D(320, 180, TextureFormat.RGBA32, false);
        for (int y = 0; y < 180; y++)
            for (int x = 0; x < 320; x++)
            {
                bool hole = y > 99;
                bool stripe = ((x / 20) + (y / 20)) % 2 == 0;
                tex.SetPixel(x, y, hole ? new Color(0, 0, 0, 0) : (stripe ? new Color(0.25f, 0.2f, 0.35f, 1) : new Color(0.4f, 0.3f, 0.2f, 1)));
            }
        tex.Apply();
        Sprite cut = Sprite.Create(tex, new Rect(0, 0, 320, 180), new Vector2(0.5f, 0.5f), 100f);

        var rt = new RenderTexture(960, 540, 24);
        var camGo = new GameObject("ShotCam");
        var cam = camGo.AddComponent<Camera>();
        cam.targetTexture = rt;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.magenta; // 빈틈이 보이면 분홍이다

        var canvasGo = new GameObject("ShotCanvas", typeof(RectTransform), typeof(Canvas));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;

        var bgGo = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bg = bgGo.GetComponent<Image>();
        var br = bg.rectTransform;
        br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
        bg.sprite = cut;

        var layer = canvasGo.AddComponent<VnSkyLayer>();
        layer.Show(bg, skySprite);
        // 대사 중 배경 낮추기 막처럼 배경 그림의 자식으로 검은 막을 왼쪽 절반에 덮어, 두 겹 위에 함께 덮이는지 본다.
        var dimGo = new GameObject("Background Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dimGo.transform.SetParent(bgGo.transform, false);
        var dr = (RectTransform)dimGo.transform;
        dr.anchorMin = Vector2.zero; dr.anchorMax = new Vector2(0.5f, 1f); dr.offsetMin = Vector2.zero; dr.offsetMax = Vector2.zero;
        dimGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.15f);

        MethodInfo late = typeof(VnSkyLayer).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
        Color32[] first = null;
        for (int shot = 1; shot <= 2; shot++)
        {
            for (int i = 0; i < 3; i++) { Canvas.ForceUpdateCanvases(); late.Invoke(layer, null); yield return null; }
            float phase = (float)EditorApplication.timeSinceStartup * VnSkyLayerSettings.Speed;
            layer.Sky.material.SetFloat("_Phase", phase);
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var read = new Texture2D(960, 540, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            read.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Folder, "하늘겹_" + shot + ".png"), read.EncodeToPNG());
            Color32[] px = read.GetPixels32();
            if (shot == 1)
            {
                first = px;
                double until = EditorApplication.timeSinceStartup + 2.0;
                while (EditorApplication.timeSinceStartup < until) yield return null;
            }
            else
            {
                int changedSky = 0, changedFront = 0, magenta = 0;
                for (int y = 0; y < 540; y++)
                    for (int x = 0; x < 960; x++)
                    {
                        int k = y * 960 + x;
                        bool differs = Mathf.Abs(px[k].r - first[k].r) + Mathf.Abs(px[k].g - first[k].g) + Mathf.Abs(px[k].b - first[k].b) > 6;
                        if (y > 310) { if (differs) changedSky++; } else if (y < 290 && differs) changedFront++;
                        if (px[k].r > 240 && px[k].g < 20 && px[k].b > 240) magenta++;
                    }
                Debug.Log($"VnSkyLayerShot: sky={layer.Shown} skyRect={layer.Sky.rectTransform.rect.size} bgRect={br.rect.size} changedSky={changedSky} changedFront={changedFront} magenta={magenta} phaseNow={phase}");
                Assert.Greater(changedSky, 0, "sky did not move");
                Assert.AreEqual(0, changedFront, "front layer moved");
                Assert.AreEqual(0, magenta, "gap behind front layer");
            }
        }
        Object.DestroyImmediate(canvasGo);
        Object.DestroyImmediate(camGo);
        rt.Release();
    }
}
