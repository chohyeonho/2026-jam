using Unity.Cinemachine;
using UnityEngine;

// 횡스크롤 샘플 씬의 시작: 플레이어를 만들고 카메라와 되살리기에 잇는다.
public class SideScrollBootstrap : MonoBehaviour
{
    [Tooltip("만들 플레이어 프리팹.")]
    [SerializeField] GameObject playerPrefab;
    [Tooltip("플레이어가 처음 서고 떨어지면 되살아나는 자리.")]
    [SerializeField] Transform spawnPoint;
    [Tooltip("플레이어를 따라갈 Cinemachine Camera.")]
    [SerializeField] CinemachineCamera followCamera;
    [Tooltip("떨어지면 되살리는 Stage 부품.")]
    [SerializeField] FallRespawn fallRespawn;

    public GameObject Player { get; private set; }

    void Awake()
    {
        Player = Instantiate(playerPrefab, spawnPoint.position, Quaternion.identity);
        Player.name = playerPrefab.name;
        followCamera.Target.TrackingTarget = Player.transform;
        fallRespawn.Watch(Player.transform, spawnPoint);
    }
}
