using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 플레이어 입력. 원본 Game-Side-Mobile Assets/Scripts/Player/PlayerMovement.cs:94, 96처럼 좌우(A/D, 화살표)와 Space 점프를 읽는다.
// 시험이나 다른 코드는 HorizontalOverride와 PressJump로 입력을 넣는다.
[DefaultExecutionOrder(-10)]
public class PlayerInputReader : MonoBehaviour
{
    public float Horizontal { get; private set; }
    public bool JumpPressed { get; private set; }

    // 값이 있으면 키보드 대신 이 좌우 입력을 쓴다.
    public float? HorizontalOverride { get; set; }

    bool queuedJump;

    // 다음 Update 한 번에 점프를 누른 것으로 친다.
    public void PressJump() => queuedJump = true;

    void Update()
    {
        float h = 0f;
        bool jump = false;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            jump = kb.spaceKey.wasPressedThisFrame;
        }
#else
        h = Input.GetAxisRaw("Horizontal");
        jump = Input.GetKeyDown(KeyCode.Space);
#endif
        Horizontal = HorizontalOverride ?? h;
        JumpPressed = jump || queuedJump;
        queuedJump = false;
    }
}
