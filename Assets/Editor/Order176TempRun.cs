// Temporary (order 176): runs the sample bot script once after a compile, then is moved out to DJ/tmp/order176_temp.
using UnityEditor;

internal static class Order176TempRun
{
    [InitializeOnLoadMethod]
    private static void Go()
    {
        if (SessionState.GetBool("Order176.Ran.8854ef4.b", false) || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        SessionState.SetBool("Order176.Ran.8854ef4.b", true);
        EditorApplication.delayCall += () => EditorBot.PlayBot.Run("Assets/ScriptableObjects/Bot/SampleKeyPress.asset", "C:/Users/robor/Documents/GitHub/DJ/tmp/order176_temp/order176.txt", true);
    }
}
