using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ResetActionFlags : StateMachineBehaviour
{
    private CharacterManager character;
    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (character == null)
        {
            character = animator.GetComponent<CharacterManager>();
        }

        character.isPerformingAction = false;
        character.characterAnimatorManager.applyRootMotion = false;
        character.characterLocomotionManager.EnableRotate();
        character.characterLocomotionManager.canMove = true;
        character.characterLocomotionManager.canRun = true;
        character.characterLocomotionManager.canRoll = true;
        character.characterLocomotionManager.isRolling = false;
        character.characterCombatManager.DisableDoCombo();
        character.characterCombatManager.canPerformRollingAttack = false;
        character.characterCombatManager.canPerformBackstepAttack = false;
        character.characterCombatManager.canPerformJumpAttack = false;

        if (character is PlayerManager player)
        {
            if (layerIndex == animator.GetLayerIndex("Action Override"))
                player.playerNetworkManager.ClearAshOfWarWeaponHide();

            player.playerEquipmentManager.ClosePairedWeaponDamageColliders();
            player.playerEquipmentManager.UnhideWeaponModels();
            player.playerLocomotionManager.canRun = true;
            player.playerCombatManager.canPerformSquareOffTypeAshOfWar = false;
            if (player.playerCombatManager.isUsingItem)
            {
                player.playerCombatManager.isUsingItem = false;
                if (!player.isPerformingAction)
                {
                    player.playerLocomotionManager.canRoll = true;
                }
            }
        }

        if (character is AICharacterManager)
            character.characterCombatManager.CloseAllDamageColliders();

        if (character.characterEffectsManager.activeSpellWarmUpFX != null)
            Destroy(character.characterEffectsManager.activeSpellWarmUpFX.gameObject);

        if (character.characterEffectsManager.activeQuickSlotItemFX != null)
            Destroy(character.characterEffectsManager.activeQuickSlotItemFX.gameObject);

        if (character.IsOwner)
        {
            character.characterNetworkManager.isInvulnerable.Value = false;
            character.characterNetworkManager.isJumping.Value = false;

            if (character.characterNetworkManager.isAttacking.Value)
            {
                character.characterNetworkManager.isAttacking.Value = false;
                character.characterStatsManager.poiseResetTimer = 0;
                character.characterStatsManager.totalPoiseDamage = 0;
            }

            character.characterNetworkManager.isRipostable.Value = false;
            character.characterNetworkManager.isBeingRiposted.Value = false;

            character.characterNetworkManager.isParrying.Value = false;
            character.characterNetworkManager.isParryable.Value = false;
        }
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    //override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
