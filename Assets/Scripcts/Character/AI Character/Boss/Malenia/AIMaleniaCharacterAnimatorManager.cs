using UnityEngine;

public class AIMaleniaCharacterAnimatorManager : CharacterAnimatorManager
{
    public override string ResolveStaggerAnimation(
        string directionalState, int hitWeaponClass, int impactType)
    {
        if (string.IsNullOrEmpty(directionalState))
            return directionalState;

        string weight = (WeaponClass)hitWeaponClass switch
        {
            WeaponClass.Fist
                or WeaponClass.Rapier
                or WeaponClass.CurvedSword
                or WeaponClass.LightShield
                or WeaponClass.Bow => "Light",

            WeaponClass.StraightSword
                or WeaponClass.MediumShield
                or WeaponClass.Axe => "Medium",

            WeaponClass.Hammer
                or WeaponClass.GreatAxe
                or WeaponClass.ColossalSword => "Heavy",

            _ => "Medium"
        };

        string candidate = directionalState.Replace("_Medium_", $"_{weight}_");
        Animator animator = GetComponent<Animator>();
        int layer = animator.GetLayerIndex("Action Override");
        int stateHash = Animator.StringToHash($"Action Override.{candidate}");

        return layer >= 0 && animator.HasState(layer, stateHash)
            ? candidate
            : directionalState;
    }
}
