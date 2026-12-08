using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    public MeleeWeaponDamageCollider meleeWeaponDamageCollider;

    private void Awake()
    {
        meleeWeaponDamageCollider = GetComponentInChildren<MeleeWeaponDamageCollider>();
    }

    public void SetWeaponDamage(CharacterManager characterWeildingDamage, WeaponItem weaponItem)
    {
        if (meleeWeaponDamageCollider == null)
            return;

        meleeWeaponDamageCollider.weaponClass = (int)weaponItem.weaponClass;

        meleeWeaponDamageCollider.characterCasuingDamage = characterWeildingDamage;
        var damage = weaponItem.GetDamageAtLevel(weaponItem.weaponLevel);
        meleeWeaponDamageCollider.physicalDamage = damage.physical;
        meleeWeaponDamageCollider.magicalDamage = damage.magical;
        meleeWeaponDamageCollider.fireDamage = damage.fire;
        meleeWeaponDamageCollider.holyDamage = damage.holy;
        meleeWeaponDamageCollider.lightningDamage = damage.lightning;

        meleeWeaponDamageCollider.poiseDamage = weaponItem.poiseDamage;

        meleeWeaponDamageCollider.light_Attack_01_Modifier = weaponItem.light_Attack_01_Modifier;
        meleeWeaponDamageCollider.light_Attack_02_Modifier = weaponItem.light_Attack_02_Modifier;

        meleeWeaponDamageCollider.heavy_Attack_01_Modifier = weaponItem.heavy_Attack_01_Modifier;
        meleeWeaponDamageCollider.heavy_Attack_02_Modifier = weaponItem.heavy_Attack_02_Modifier;

        meleeWeaponDamageCollider.charged_Attack_01_Modifier = weaponItem.charged_Attack_01_Modifier;
        meleeWeaponDamageCollider.charged_Attack_02_Modifier = weaponItem.charged_Attack_02_Modifier;

        meleeWeaponDamageCollider.run_Attack_01_Modifier = weaponItem.run_Attack_01_Modifier;
        meleeWeaponDamageCollider.roll_Attack_01_Modifier = weaponItem.roll_Attack_01_Modifier;
        meleeWeaponDamageCollider.backstep_Attack_01_Modifier = weaponItem.backstep_Attack_01_Modifier;

        meleeWeaponDamageCollider.jump_Light_Attack_01_Modifier = weaponItem.jump_Light_Attack_01_Modifier;
        meleeWeaponDamageCollider.jump_Heavy_Attack_01_Modifier = weaponItem.jump_Heavy_Attack_01_Modifier;

        meleeWeaponDamageCollider.hunt_giant_01_Modifier = weaponItem.hunt_Giant_01_Modifier;

        meleeWeaponDamageCollider.square_Light_Attack_01_Modifier = weaponItem.square_Light_Attack_01_Modifier;
        meleeWeaponDamageCollider.square_Heavy_Attack_01_Modifier = weaponItem.square_Heavy_Attack_01_Modifier;
    }
}
