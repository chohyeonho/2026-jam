using UnityEngine;

// 아이템 갈래의 값(HealthPickup이 읽는다). 숫자는 원본 villesepp/UnityGameJamTemplate @16aa09c에 직렬화된 값 그대로다.
[CreateAssetMenu(menuName = "Settings/Pickup Settings", fileName = "PickupSettings")]
public class PickupSettings : ScriptableObject
{
    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/HealthPickup.prefab:144 (코드 기본값 Scripts/Gameplay/HealthPickup.cs:7도 1)
    [Tooltip("회복 아이템이 채우는 체력. 원본 1.")]
    [SerializeField] private int healAmount = 1;

    // 원본 Assets/_TopDownStarter/Scripts/Gameplay/HealthPickup.cs:8 코드 기본값(프리팹 값은 아직 대조하지 않았다)
    [Tooltip("주우면 없앨지(켬), 끄기만 할지(끔). 원본 켬.")]
    [SerializeField] private bool destroyOnPickup = true;

    public int HealAmount => healAmount;
    public bool DestroyOnPickup => destroyOnPickup;
}
