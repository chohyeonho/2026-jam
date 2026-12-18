using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 다른 씬으로 넘어간다. 버튼의 OnClick에 이 컴포넌트의 Load를 걸고,
/// 넘어갈 씬 이름은 인스펙터의 Next Scene 칸에 쓴다. 그 씬은 빌드 목록에 있어야 한다.
/// </summary>
public sealed class SceneLoader : MonoBehaviour
{
    [SerializeField, Tooltip("넘어갈 씬 이름. File > Build Profiles의 씬 목록에 있어야 한다.")]
    string nextScene;

    public string NextScene
    {
        get => nextScene;
        set => nextScene = value;
    }

    public void Load() => SceneManager.LoadScene(nextScene);
}
