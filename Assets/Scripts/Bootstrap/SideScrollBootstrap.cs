using Unity.Cinemachine;
using UnityEngine;

// 횡스크롤 샘플 씬(Assets/Scenes/Samples/SideScroll.unity)에 하나 둔다. origin/feature/scene-bootstrap의 SceneBootstrap과 같은 꼴이다.
// 게임이 시작될 때 씬의 플레이어에 값 에셋을 넘기고, 카메라가 플레이어를 따라가게 잇는다.
// 부품끼리는 FindObjectOfType이나 싱글턴으로 서로를 찾지 않는다.
// 다른 스크립트의 Awake와 Start보다 먼저 돌도록 실행 순서를 앞당겨 둔다.
[DefaultExecutionOrder(-100)]
public class SideScrollBootstrap : MonoBehaviour
{
    // 씬에 놓인 부품은 여기에 칸을 한 줄 더하고, 인스펙터에서 끌어다 넣는다.
    [SerializeField] PlayerMovement player;
    [SerializeField] PlayerHealthManager playerHealth;
    [SerializeField] CinemachineCamera followCamera;

    // 값 에셋은 Assets/ScriptableObjects/Player에 둔다.
    [SerializeField] PlayerMoveSettings moveSettings;
    [SerializeField] PlayerHealthSettings healthSettings;

    void Awake()
    {
        // 부품마다 쓸 것을 넘겨 준다. 새 부품을 이을 때는 이 아래에 Init 한 줄을 더한다.
        player.Init(moveSettings);
        playerHealth.Init(healthSettings);

        // 원본 SmoothCameraFollow의 target 대신 CinemachineCamera의 Follow에 플레이어를 잇는다.
        // 따라가는 감쇠와 오프셋은 같은 카메라의 CinemachinePositionComposer 칸에서 고친다(docs/samples.md).
        followCamera.Follow = player.transform;
    }
}
