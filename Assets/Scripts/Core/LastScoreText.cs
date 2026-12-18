using TMPro;
using UnityEngine;

/// <summary>
/// 결과 씬에서 LastScore에 담긴 마지막 점수를 TextMeshPro 글자로 보인다.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class LastScoreText : MonoBehaviour
{
    [SerializeField, Tooltip("{0} 자리에 점수가 들어간다.")]
    string format = "점수: {0}";

    void OnEnable() => GetComponent<TMP_Text>().text = string.Format(format, LastScore.Value);
}
