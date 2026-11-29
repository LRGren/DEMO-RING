using UnityEngine;

public class AIMaleniaCharacterCombatManager : AICharacterCombatManager
{
    AIMaleniaCharacterManager malenia;

    [Header("Distance Band")]
    public DistanceType currentDistanceBand = DistanceType.Far;
    float lastDistance = Mathf.Infinity;
    [SerializeField] private float range = .3f;
    [SerializeField] private float pointBlankDistance = 1.5f;
    [SerializeField] private float nearDistance = 3f;
    [SerializeField] private float midDistance = 6f;

    [Header("BOSS03 Damage Colliders")]
    [SerializeField] private BOSS03DamageCollider swordDamageCollider;

    [Header("BOSS03 Attack Damage")]
    public bool canCombo = false;
    public bool attackInterrupted = false;
    public bool canInterruptAttack = false;
    [SerializeField] private int baseDamage = 50;
    [SerializeField] private float basePoiseDamage = 25;
    [SerializeField] private float attack01Modifier = 1f;

    public override bool CanBeBackstabbed => !characterManager.isDead.Value
        && (base.CanBeBackstabbed || characterManager.characterNetworkManager.isRipostable.Value);

    override protected void Awake()
    {
        base.Awake();

        malenia = GetComponent<AIMaleniaCharacterManager>();
    }

    protected override void Update()
    {
        base.Update();

        ChangeDistanceBand();
    }

    public override void DestoryAllAttemptedActions()
    {
        base.DestoryAllAttemptedActions();

        if (malenia.currentState == malenia.attack)
        {
            CloseInterruptWindow();
            canCombo = false;
            DisableDamageCollider();
            attackInterrupted = true;
        }
    }

    public DistanceType GetDistanceBand(float distance)
    {
        if (currentDistanceBand == DistanceType.Far)
        {
            if (distance <= midDistance - range)
            {
                return DistanceType.Mid;
            }
        }
        else if (currentDistanceBand == DistanceType.Mid)
        {
            if (distance >= midDistance + range)
            {
                return DistanceType.Far;
            }
            else if (distance <= nearDistance - range)
            {
                return DistanceType.Near;
            }
        }
        else if (currentDistanceBand == DistanceType.Near)
        {
            if (distance >= nearDistance + range)
            {
                return DistanceType.Mid;
            }
            else if (distance <= pointBlankDistance - range)
            {
                return DistanceType.PointBlank;
            }
        }
        else if (currentDistanceBand == DistanceType.PointBlank)
        {
            if (distance >= pointBlankDistance + range)
            {
                return DistanceType.Near;
            }
        }
        return currentDistanceBand;
    }

    public void ChangeDistanceBand()
    {
        if (currentTarget != null)
        {
            var type = GetDistanceBand(distanceFromTarget);
            if (type != currentDistanceBand)
            {
                currentDistanceBand = type;
                lastDistance = distanceFromTarget;

                Debug.Log($"Distance Band changed to: {type}");
            }
        }
    }

    public void SetAttack01Damage()
    {
        swordDamageCollider.physicalDamage = baseDamage * attack01Modifier;
        swordDamageCollider.poiseDamage = basePoiseDamage * attack01Modifier;
    }

    public void EnableDamageCollider()
    {
        if (attackInterrupted)
            return;

        swordDamageCollider.EnableDamageCollider();
    }

    public void DisableDamageCollider()
    {
        swordDamageCollider.DisableDamageCollider();
    }

    public override void PivotTowardsTarget(AICharacterManager aiCharacter)
    {
        if (aiCharacter.isPerformingAction)
            return;

        // --- 右转逻辑 (正数) ---
        if (viewableAngle > 60f && viewableAngle <= 110f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Right_90", true);
        }
        else if (viewableAngle > 150f && viewableAngle <= 180f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Right_180", true);
        }

        // --- 左转逻辑 (负数) ---
        else if (viewableAngle < -60f && viewableAngle >= -110f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Left_90", true);
        }
        else if (viewableAngle < -150f && viewableAngle >= -180f)
        {
            aiCharacter.characterAnimatorManager.PlayerTargetActionAnimation("Turn_Left_180", true);
        }
    }

    public void OpenComboWindow()
    {
        if (attackInterrupted || malenia.currentState != malenia.attack)
            return;
        canCombo = true;
    }

    public override bool CanPlayInterruptAnimation()
    {
        return malenia.currentState != malenia.attack || canInterruptAttack;
    }

    public void OpenInterruptWindow()
    {
        if (!attackInterrupted && malenia.currentState == malenia.attack)
            canInterruptAttack = true;
    }

    public void CloseInterruptWindow()
    {
        canInterruptAttack = false;
    }

}
