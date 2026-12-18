// Temporary (order 176): runs the sample bot script once after a compile, then is moved out to DJ/tmp/order176_temp.
using UnityEditor;

internal static class Order176TempRun
{
    [InitializeOnLoadMethod]
    private static void Go()
    {
        if (SessionState.GetBool("Order176.Ran.8854ef4", false) || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        SessionState.SetBool("Order176.Ran.8854ef4", true);
        EditorApplication.delayCall += () => EditorBot.PlayBot.Run("Assets/ScriptableObjects/Bot/SampleKeyPress.asset", "Logs/PlayBot/order176.txt", true);
    }
}
