using UnityEngine;

// 아이템 갈래의 값(HealthPickup과 CoinPickup이 읽는다). 숫자는 원본 villesepp/UnityGameJamTemplate @16aa09c에 직렬화된 값 그대로다.
[CreateAssetMenu(menuName = "Settings/Pickup Settings", fileName = "PickupSettings")]
public class PickupSettings : ScriptableObject
{
    [Header("Health Pickup")]
    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/HealthPickup.prefab:144 (코드 기본값 Scripts/Gameplay/HealthPickup.cs:7도 1)
    [Tooltip("회복 아이템이 채우는 체력. 원본 1.")]
    [SerializeField] private int healAmount = 1;

    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/HealthPickup.prefab:145 (코드 기본값 Scripts/Gameplay/HealthPickup.cs:8도 켬)
    [Tooltip("주우면 없앨지(켬), 끄기만 할지(끔). 원본 켬.")]
    [SerializeField] private bool destroyOnPickup = true;

    [Header("Coin Pickup")]
    // 원본 Assets/_TopDownStarter/Scenes/02_Game.unity:496 (씬이 프리팹 값을 덮는다. 프리팹 Prefabs/Gameplay/CoinPickup.prefab:144와 코드 기본값 Scripts/Gameplay/Pickup.cs:7은 1)
    [Tooltip("동전 하나가 더하는 점수. 원본 씬 02_Game의 100.")]
    [SerializeField] private int coinScoreValue = 100;

    // 원본 Assets/_TopDownStarter/Prefabs/Gameplay/CoinPickup.prefab:145 (02_Game.unity의 동전은 덮지 않는다. 코드 기본값 Scripts/Gameplay/Pickup.cs:8도 켬)
    [Tooltip("동전을 주우면 없앨지(켬), 끄기만 할지(끔). 원본 켬.")]
    [SerializeField] private bool coinDestroyOnPickup = true;

    public int HealAmount => healAmount;
    public bool DestroyOnPickup => destroyOnPickup;
    public int CoinScoreValue => coinScoreValue;
    public bool CoinDestroyOnPickup => coinDestroyOnPickup;
}
