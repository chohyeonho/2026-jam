using UnityEngine;

// 아이템 값을 담는 에셋이다. Project 창에서 Create > Game > Item Stats로 만든다.
// 값은 인스펙터에서 고친다. 컴포넌트는 이 에셋을 받아 읽기만 한다.
[CreateAssetMenu(menuName = "Game/Item Stats", fileName = "ItemStats")]
public class ItemStats : ScriptableObject
{
    // 출처: github.com/villesepp/UnityGameJamTemplate @16aa09c, Assets/_TopDownStarter/Prefabs/Gameplay/HealthPickup.prefab:144 (healAmount: 1), 코드 기본값 Scripts/Gameplay/HealthPickup.cs:7
    [Tooltip("주우면 채우는 체력(최대 체력을 넘지 않는다)")]
    [SerializeField, Min(0)] int healAmount = 1;

    public int HealAmount => healAmount;
}
