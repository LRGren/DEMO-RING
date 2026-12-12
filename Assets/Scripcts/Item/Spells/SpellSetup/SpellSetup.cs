using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SpellSetup", menuName = "SpellSetUp", order = 1)]
public class SpellSetup : ScriptableObject
{
    public string spellName;

    [Header("Spell Info")]
    public int physicalDamage;
    public int fireDamage;
    public int magicalDamage;
    public int lightningDamage;
    public int holyDamage;

    public int poiseDamage;

    public float fullChargeMultiplier = 1.5f;
    public bool useGravity = false;

    public float attackRadius = 0.3f;

    public (float physical, float magical, float fire, float holy, float lightning) CalculateDamage(
        PlayerManager caster, CasterWeaponItem castingTool, float chargeMultiplier = 1f)
    {
        bool hasCastingTool = caster != null && castingTool != null;
        float upgradeMultiplier = hasCastingTool ? 1f + castingTool.GetSpellDamageIncreaseAtLevel(castingTool.weaponLevel) : 1f;
        var bonus = hasCastingTool ? castingTool.GetSpellAttributeBonus(caster) : default;

        float ScaleDamage(int baseDamage, float attributeBonus)
        {
            return baseDamage == 0 ? 0f : (baseDamage * upgradeMultiplier + attributeBonus) * chargeMultiplier;
        }

        return (ScaleDamage(physicalDamage, bonus.physical), ScaleDamage(magicalDamage, bonus.magical),
            ScaleDamage(fireDamage, bonus.fire), ScaleDamage(holyDamage, bonus.holy),
            ScaleDamage(lightningDamage, bonus.lightning));
    }
}
