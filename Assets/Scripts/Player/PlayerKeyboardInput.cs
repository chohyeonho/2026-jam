// 원본: taha-heidaryfard/Game-Side-Mobile Assets/Scripts/Player/PlayerMovement.cs (MIT, Copyright (c) 2025 Taxtander)
// 원본 PlayerMovement.cs:94의 Input.GetAxisRaw("Horizontal")와 :96, :139의 Input.GetKeyDown(KeyCode.Space)를
// 우리 프로젝트가 쓰는 새 Input System(com.unity.inputsystem)으로 같은 값을 내게 옮겨 적었다.
// 옛 Input Manager의 Horizontal 축 기본값처럼 왼쪽 화살표나 A가 -1, 오른쪽 화살표나 D가 1, 둘 다 누르거나 안 누르면 0이다.
using UnityEngine.InputSystem;

public class PlayerKeyboardInput
{
    // 원본 Input.GetAxisRaw("Horizontal")
    public float ReadHorizontal()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return 0f;

        float x = 0f;
        if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed)
            x += 1f;
        if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed)
            x -= 1f;
        return x;
    }

    // 원본 Input.GetKeyDown(KeyCode.Space)
    public bool JumpPressedThisFrame()
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
    }
}
