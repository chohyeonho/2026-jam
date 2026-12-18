using System;
using UnityEngine;

// 지켜보는 대상이 Kill Y 아래로 떨어지면 되살릴 자리로 되돌린다. UI는 Respawned event로 알게 한다.
// 원본 Game-Side-Mobile의 구덩이(Assets/Game Objects/Abyss)를 대신하는 우리 것이며, 원본 값은 없다.
public class FallRespawn : MonoBehaviour
{
    [Tooltip("이 높이(월드 Y)보다 아래로 떨어지면 되살린다.")]
    [SerializeField] float killY = -10f;

    public event Action<Transform> Respawned;

    Transform target;
    Transform spawnPoint;
    PlayerMover mover;

    public void Watch(Transform watched, Transform spawn)
    {
        target = watched;
        spawnPoint = spawn;
        mover = watched != null ? watched.GetComponent<PlayerMover>() : null;
    }

    void Update()
    {
        if (target == null || spawnPoint == null || target.position.y >= killY) return;
        if (mover != null) mover.Teleport(spawnPoint.position);
        else target.position = spawnPoint.position;
        Respawned?.Invoke(target);
    }
}
