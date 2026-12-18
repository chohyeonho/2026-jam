// 임시 검사(order 213a, 213b에서 다시): ZeroFinder.WindingIndex 셈과 처음 장의 영점 찾기를 편집기에서 한 번 돌려 결과를 파일로 쓴다.
// t213b 가지에만 있고 기능 가지에는 넣지 않는다. 결과 파일이 있으면 다시 돌지 않는다.
// 213a에서 결과 파일이 안 나온 것을 막으려고: Run 전체를 try로 감싸 무슨 예외든 파일에 쓰고,
// delayCall이 오지 않을 때를 대비해 EditorApplication.update 첫 틱에서도 한 번 부른다(ran으로 한 번만).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BeforeJam.HairyBall;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
static class WindingCheck213a
{
    const string ResultPath = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\213a_winding.txt";
    static bool ran;

    static WindingCheck213a()
    {
        EditorApplication.delayCall += Run;
        EditorApplication.update += OnUpdate;
        EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Run;
        };
    }

    static void OnUpdate()
    {
        EditorApplication.update -= OnUpdate;
        Run();
    }

    static void Run()
    {
        if (ran || File.Exists(ResultPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return; // 편집 모드로 돌아오면 playModeStateChanged가 다시 부른다
        if (EditorApplication.isCompiling)
        {
            EditorApplication.delayCall += Run;
            return;
        }
        ran = true;
        var sb = new StringBuilder();
        bool allOk = true;
        try
        {
            sb.AppendLine("213a WindingIndex check (rerun in 213b), unit circle 8 samples, normal (0,0,1), counterclockwise");
            sb.AppendLine("project " + Path.GetDirectoryName(Application.dataPath) + ", unity " + Application.unityVersion);
            allOk &= Check(sb, "v=(x,y)", 1, p => new Vector3(p.x, p.y, 0f));
            allOk &= Check(sb, "v=(x,-y)", -1, p => new Vector3(p.x, -p.y, 0f));
            allOk &= Check(sb, "v=(x^2-y^2,2xy)", 2, p => new Vector3(p.x * p.x - p.y * p.y, 2f * p.x * p.y, 0f));
            allOk &= CheckField(sb);
        }
        catch (Exception e)
        {
            allOk = false;
            sb.AppendLine("exception: " + e);
        }
        string verdict = allOk ? "PASS" : "FAIL";
        sb.AppendLine("result " + verdict);
        try
        {
            File.WriteAllText(ResultPath, sb.ToString());
        }
        catch (Exception e)
        {
            Debug.LogError("[213a] could not write " + ResultPath + ": " + e);
        }
        Debug.Log("[213a] winding check " + verdict + "\n" + sb);
    }

    static bool Check(StringBuilder sb, string name, int expected, Func<Vector2, Vector3> f)
    {
        var samples = new List<Vector3>();
        for (int k = 0; k < 8; k++)
        {
            float a = 2f * Mathf.PI * k / 8f;
            samples.Add(f(new Vector2(Mathf.Cos(a), Mathf.Sin(a))));
        }
        int got = ZeroFinder.WindingIndex(samples, Vector3.forward, out bool tiny);
        bool ok = got == expected && !tiny;
        string mark = ok ? "ok" : "MISMATCH";
        sb.AppendLine(name + ": expected " + expected + ", got " + got + ", tiny " + tiny + ", " + mark);
        return ok;
    }

    // 덤: 기본 값으로 처음 장 Cross(축, 법선)을 만들고 영점을 찾는다. 축의 두 끝에 +1 둘, 합 +2가 나와야 한다.
    static bool CheckField(StringBuilder sb)
    {
        var settings = ScriptableObject.CreateInstance<HairyBallSettings>();
        var go = new GameObject("WindingCheck213a");
        go.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            var field = go.AddComponent<SphereField>();
            var finder = go.AddComponent<ZeroFinder>();
            field.Init(settings);
            finder.Init(field, settings);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            finder.FindZeros();
            watch.Stop();
            Vector3 axis = settings.fieldAxis.normalized;
            sb.AppendLine("field: vertices " + field.Vertices.Count + ", triangles " + (field.Triangles.Count / 3) + ", FindZeros " + watch.ElapsedMilliseconds + " ms");
            bool ok = finder.ZeroCount == 2 && finder.IndexSum == 2;
            foreach (var zero in finder.Zeros)
            {
                float offAxis = Mathf.Min(Vector3.Angle(zero.position, axis), Vector3.Angle(zero.position, -axis));
                if (zero.index != 1 || offAxis > 3f) ok = false;
                sb.AppendLine("  zero index " + zero.index + " at " + zero.position.ToString("F3") + " off axis " + offAxis.ToString("F2") + " deg");
            }
            string mark = ok ? "ok" : "MISMATCH";
            sb.AppendLine("field zeros: expected 2 of +1 at the axis ends, sum +2; got " + finder.ZeroCount + ", sum " + finder.IndexSum + ", " + mark);
            return ok;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
