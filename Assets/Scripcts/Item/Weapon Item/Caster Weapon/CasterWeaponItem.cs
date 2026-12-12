using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Items/Weapons/Caster Weapon")]
public class CasterWeaponItem : WeaponItem
{
    public float GetSpellDamageIncreaseAtLevel(int level)
    {
        return level > 0 ? GetUpgradeSettings(level)?.spellDamageIncrease ?? 0f : 0f;
    }

    public (float physical, float magical, float fire, float holy, float lightning) GetSpellAttributeBonus(PlayerManager player)
    {
        var scaling = GetScalingAtLevel(weaponLevel);
        var stats = player.playerNetworkManager;
        var utility = WorldUtilityManager.instance;

        float physical = stats.strength.Value * utility.GetWeaponScalingMultiplier(scaling.STH);
        float magical = stats.intelligence.Value * utility.GetWeaponScalingMultiplier(scaling.INT);
        float faith = stats.faith.Value * utility.GetWeaponScalingMultiplier(scaling.FTH);
        float lightning = stats.dexterity.Value * utility.GetWeaponScalingMultiplier(scaling.DEX);

        return (physical, magical, faith, faith, lightning);
    }
}
