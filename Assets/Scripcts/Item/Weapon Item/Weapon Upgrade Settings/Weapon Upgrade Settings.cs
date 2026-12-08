using UnityEngine;

[CreateAssetMenu(fileName = "WeaponUpgradeSettings", menuName = "Items/WeaponUpgradeSettings")]
public class WeaponUpgradeSettings : ScriptableObject
{
    [Header("Upgrade Settings")]
    public int maxUpgradeLevel = 10;
    public int targetWeaponLevel = 0;
    public SmithingStoneItem requiredSmithingStone;
    public int smithingStoneAmountRequirement = 1;

    [Header("Damage Increase Relative to Base Damage")]
    public float physicalDamageIncrease = 0.1f;
    public float magicalDamageIncrease = 0.1f;
    public float fireDamageIncrease = 0.1f;
    public float holyDamageIncrease = 0.1f;
    public float lightningDamageIncrease = 0.1f;
}
