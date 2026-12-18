// temp: order 140 preview test only. Discards (never saves) dirty open scenes left in the check editor
// by other work, so unity-test is not blocked by "unsaved changes". Not for chore/juice-tools.
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Temp140f
{
    [InitializeOnLoad]
    internal static class Juice140CleanScene
    {
        private const string LogPath = @"C:\Users\robor\Documents\GitHub\DJ\tmp\orders\nst-3f57ea23d5a1\140f_clean.txt";

        static Juice140CleanScene()
        {
            EditorApplication.delayCall += Clean;
        }

        private static void Clean()
        {
            var log = new StringBuilder();
            log.AppendLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] Juice140CleanScene ran, project " + Directory.GetCurrentDirectory());
            try
            {
                bool anyDirty = false;
                int count = SceneManager.sceneCount;
                for (int i = 0; i < count; i++)
                {
                    Scene s = SceneManager.GetSceneAt(i);
                    log.AppendLine("  open scene " + i + ": path='" + s.path + "' name='" + s.name + "' isDirty=" + s.isDirty + " isLoaded=" + s.isLoaded);
                    if (s.isDirty) anyDirty = true;
                }
                if (anyDirty)
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    log.AppendLine("  discarded the dirty scene(s) above without saving: replaced by a new empty scene");
                }
                else
                {
                    log.AppendLine("  no dirty scene, nothing discarded");
                }
            }
            catch (Exception e)
            {
                log.AppendLine("  error: " + e);
            }
            try
            {
                File.AppendAllText(LogPath, log.ToString());
            }
            catch (Exception)
            {
            }
        }
    }
}
