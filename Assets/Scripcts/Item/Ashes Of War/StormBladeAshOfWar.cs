using UnityEngine;

[CreateAssetMenu(menuName = "Items/Ash Of War/Storm Blade")]
public class StormBladeAshOfWar : AshOfWar
{
    [Header("Storm Blade Bullet")]
    public GameObject stormBladeBulletPrefab;
    public float stormBladeBulletSpeed = 10f;

    [Header("Animation Settings")]
    public string storm_Blade_Attack_01 = "Storm_Blade_01";
    public string storm_Blade_Attack_02 = "Storm_Blade_02";
    public string storm_Blade_Attack_03 = "Storm_Blade_03";

    public override void AttemptToPerformAction(PlayerManager playerPerformingAction)
    {
        if (!CanIUseThisAbility(playerPerformingAction))
            return;

        var combat = playerPerformingAction.playerCombatManager;
        var weapon = combat.ReadOnly_SelectWeaponToPerformAshOfWar();
        if (weapon == null)
            return;

        AttackType attackType = !playerPerformingAction.isPerformingAction
            ? AttackType.StormBlade01
            : combat.currentAttackType == AttackType.StormBlade02
                ? AttackType.StormBlade03
                : AttackType.StormBlade02;

        combat.DisableDoCombo();
        DeductStamina(playerPerformingAction);
        playerPerformingAction.playerAnimatorManager.PlayerTargetAttackActionAnimation(
            weapon,
            attackType,
            GetAttackAnimation(attackType),
            true);
    }

    public override void AnimationStartEvent(PlayerManager playerPerformingAction)
    {
        if (playerPerformingAction.playerNetworkManager.currentFocusPoints.Value <= 0)
            return;

        DeductFocusPoints(playerPerformingAction);

        var combat = playerPerformingAction.playerCombatManager;
        var weapon = combat.ReadOnly_SelectWeaponToPerformAshOfWar();
        if (weapon == null)
            return;

        Vector3 spawnPosition = playerPerformingAction.transform.position + playerPerformingAction.transform.forward * 1.5f + Vector3.up * 1.2f;
        GameObject stormBladeBulletInstance = Instantiate(stormBladeBulletPrefab, spawnPosition, Quaternion.identity);
        StormBladeBullet stormBladeBullet = stormBladeBulletInstance.GetComponent<StormBladeBullet>();
        stormBladeBullet.InitializeStormBladeBullet(playerPerformingAction, weapon.GetDamageAtLevel(weapon.weaponLevel).physical);
        Rigidbody bulletRigidbody = stormBladeBulletInstance.GetComponent<Rigidbody>();
        bulletRigidbody.linearVelocity = playerPerformingAction.transform.forward * stormBladeBulletSpeed;
    }

    public override bool CanIUseThisAbility(PlayerManager playerPerformingAction)
    {
        if (playerPerformingAction.isPerformingAction && !CanContinueCombo(playerPerformingAction))
            return false;

        if (!playerPerformingAction.playerLocomotionManager.isGrounded)
            return false;

        if (playerPerformingAction.playerNetworkManager.isJumping.Value)
            return false;

        if (playerPerformingAction.playerNetworkManager.currentStamina.Value <= 0)
            return false;

        return true;
    }

    private bool CanContinueCombo(PlayerManager player)
    {
        var combat = player.playerCombatManager;
        if (!combat.canComboInPerformingAshOfWar)
            return false;

        string expectedState = GetAttackAnimation(combat.currentAttackType);
        if (string.IsNullOrEmpty(expectedState))
            return false;

        var animator = player.animator;
        int layer = animator.GetLayerIndex("Action Override");
        if (layer < 0)
            return false;

        var state = animator.IsInTransition(layer)
            ? animator.GetNextAnimatorStateInfo(layer)
            : animator.GetCurrentAnimatorStateInfo(layer);
        return state.shortNameHash == Animator.StringToHash(expectedState);
    }

    private string GetAttackAnimation(AttackType attackType)
    {
        return attackType switch
        {
            AttackType.StormBlade01 => storm_Blade_Attack_01,
            AttackType.StormBlade02 => storm_Blade_Attack_02,
            AttackType.StormBlade03 => storm_Blade_Attack_03,
            _ => null
        };
    }
}
