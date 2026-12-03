using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(menuName = "A.I/Actions/Attack")]
public class AICharacterAttackAction : ScriptableObject
{
    [Header("Attack Action")]
    [SerializeField] private string actionAnimation;

    [Header("Combo Attack Action")]
    public List<AICharacterAttackAction> comboAction;
    public bool isParryableAttack = false;

    [Header("Attack Values")]
    [SerializeField] private AttackType attackType;
    public int attackWeight = 50;
    public float attackRecoveryTime = 1.5f;
    [Min(0f), Tooltip("Attack turn speed in degrees per second. Zero uses the character default.")]
    public float attackRotationSpeedOverride;
    public float maximumAttackAngle = 35f;
    public float minimumAttackAngle = -35f;
    public float maximumAttackDistance = 3f;
    public float minimumAttackDistance = 0f;


    public void AttemptToPerformAction(AICharacterManager aiCharacter)
    {

        aiCharacter.characterNetworkManager.isParryable.Value = isParryableAttack;
        aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation(actionAnimation, true);

    }

}
