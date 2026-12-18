// 원본: taha-heidaryfard/Game-Side-Mobile Assets/Scripts/Player/PlayerHealthManager.cs (MIT, Copyright (c) 2025 Taxtander)
// 원본 PlayerHealthManager 안의 숫자를 칸으로 뺀 값 에셋이다. 기본값은 원본 Player.prefab에 직렬화된 값, 없으면 코드 안의 값이다.
// 원본 커밋 5ae801ef7176cc48e72f9df7b8d648fe05afdca4.
// Project 창에서 Create > Game > Player > Health Settings로 만든다.
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerHealthSettings", menuName = "Game/Player/Health Settings")]
public class PlayerHealthSettings : ScriptableObject
{
    // 원본 PlayerHealthManager.cs:23, Player.prefab:162
    [Tooltip("처음 체력. 맞을 때마다 1씩 준다.")]
    public int health = 3;

    // 원본 PlayerHealthManager.cs:85 (faceRight ? -4 : 4)
    [Tooltip("맞았을 때 바라보는 쪽 반대로 밀려나는 옆 속도.")]
    public float hitKnockbackSpeed = 4f;

    // 원본 PlayerHealthManager.cs:94 (WaitForSeconds(0.3f))
    [Tooltip("맞은 뒤 조작이 멈추는 시간(초).")]
    public float hitStunTime = 0.3f;

    // 원본 PlayerHealthManager.cs:105-122 (WaitForSeconds(0.1f))
    [Tooltip("맞은 뒤 깜빡일 때 꺼지고 켜지는 한 번의 시간(초).")]
    public float blinkInterval = 0.1f;

    // 원본 PlayerHealthManager.cs:104-122 (끄고 켜기를 다섯 번 적음)
    [Tooltip("맞은 뒤 깜빡이는 횟수. 깜빡이는 동안은 다시 맞지 않는다.")]
    public int blinkCount = 5;
}
