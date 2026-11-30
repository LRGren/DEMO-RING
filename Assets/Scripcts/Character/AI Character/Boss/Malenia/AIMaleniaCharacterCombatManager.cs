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
    [SerializeField] private BOSS03DamageCollider kick01DamageCollider;
    [SerializeField] private BOSS03DamageCollider kick02DamageCollider;
    [SerializeField] private BOSS03DamageCollider bodyDamageCollider;
    [SerializeField] private BOSS03DamageCollider aerialFlurry_01_DamageCollider;
    [SerializeField] private BOSS03DamageCollider aerialFlurry_02_DamageCollider;
    [SerializeField] private BOSS03DamageCollider aerialFlurry_03_DamageCollider;

    [Header("BOSS03 Attack Damage")]
    public bool canCombo = false;
    public bool attackInterrupted = false;
    public bool canInterruptAttack = false;
    [SerializeField] private int baseDamage = 50;
    [SerializeField] private float basePoiseDamage = 25;
    [SerializeField] private float katanaAttackModifier = 1f;
    [SerializeField] private float bodyAttackModifier = 1f;
    [SerializeField] private float kickAttackModifier = 1f;
    [SerializeField] private float aerialFlurry_01_Modifier = 1f;
    [SerializeField] private float aerialFlurry_02_Modifier = 1f;
    [SerializeField] private float aerialFlurry_03_Modifier = 1f;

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

    public void SetKatanaDamage()
    {
        swordDamageCollider.physicalDamage = baseDamage * katanaAttackModifier;
        swordDamageCollider.poiseDamage = basePoiseDamage * katanaAttackModifier;
    }

    public void SetKick01Damage()
    {
        kick01DamageCollider.physicalDamage = baseDamage * kickAttackModifier;
        kick01DamageCollider.poiseDamage = basePoiseDamage * kickAttackModifier;
    }

    public void SetKick02Damage()
    {
        kick02DamageCollider.physicalDamage = baseDamage * kickAttackModifier;
        kick02DamageCollider.poiseDamage = basePoiseDamage * kickAttackModifier;
    }

    public void SetBodyDamage()
    {
        bodyDamageCollider.physicalDamage = baseDamage * bodyAttackModifier;
        bodyDamageCollider.poiseDamage = basePoiseDamage * bodyAttackModifier;
    }

    public void SetAerialFlurry_01_Damage()
    {
        aerialFlurry_01_DamageCollider.physicalDamage = baseDamage * aerialFlurry_01_Modifier;
        aerialFlurry_01_DamageCollider.poiseDamage = basePoiseDamage * aerialFlurry_01_Modifier;
    }

    public void SetAerialFlurry_02_Damage()
    {
        aerialFlurry_02_DamageCollider.physicalDamage = baseDamage * aerialFlurry_02_Modifier;
        aerialFlurry_02_DamageCollider.poiseDamage = basePoiseDamage * aerialFlurry_02_Modifier;
    }

    public void SetAerialFlurry_03_Damage()
    {
        aerialFlurry_03_DamageCollider.physicalDamage = baseDamage * aerialFlurry_03_Modifier;
        aerialFlurry_03_DamageCollider.poiseDamage = basePoiseDamage * aerialFlurry_03_Modifier;
    }

    public void EnableSwordDamageCollider()
    {
        if (attackInterrupted)
            return;

        swordDamageCollider.EnableDamageCollider();
    }

    public void EnableKick01DamageCollider()
    {
        if (attackInterrupted)
            return;

        kick01DamageCollider.EnableDamageCollider();
    }

    public void EnableKick02DamageCollider()
    {
        if (attackInterrupted)
            return;

        kick02DamageCollider.EnableDamageCollider();
    }

    public void EnableBodyDamageCollider()
    {
        if (attackInterrupted)
            return;

        bodyDamageCollider.EnableDamageCollider();
    }

    public void EnableAerialFlurry_01_DamageCollider()
    {
        if (attackInterrupted)
            return;

        aerialFlurry_01_DamageCollider.EnableDamageCollider();
    }

    public void EnableAerialFlurry_02_DamageCollider()
    {
        if (attackInterrupted)
            return;

        aerialFlurry_02_DamageCollider.EnableDamageCollider();
    }

    public void EnableAerialFlurry_03_DamageCollider()
    {
        if (attackInterrupted)
            return;

        aerialFlurry_03_DamageCollider.EnableDamageCollider();
    }

    public void DisableDamageCollider()
    {
        if (swordDamageCollider)
            swordDamageCollider.DisableDamageCollider();
        if (kick01DamageCollider)
            kick01DamageCollider.DisableDamageCollider();
        if (kick02DamageCollider)
            kick02DamageCollider.DisableDamageCollider();
        if (bodyDamageCollider)
            bodyDamageCollider.DisableDamageCollider();
        if (aerialFlurry_01_DamageCollider)
            aerialFlurry_01_DamageCollider.DisableDamageCollider();
        if (aerialFlurry_02_DamageCollider)
            aerialFlurry_02_DamageCollider.DisableDamageCollider();
        if (aerialFlurry_03_DamageCollider)
            aerialFlurry_03_DamageCollider.DisableDamageCollider();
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
