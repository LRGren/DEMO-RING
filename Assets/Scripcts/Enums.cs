using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enums : MonoBehaviour
{
}

public enum CharacterSlot
{
    CharacterSlot_01,
    CharacterSlot_02,
    CharacterSlot_03,
    CharacterSlot_04,
    CharacterSlot_05,
    CharacterSlot_06,
    CharacterSlot_07,
    CharacterSlot_08,
    CharacterSlot_09,
    CharacterSlot_10,
    NO_SLOT
}

public enum CharacterGroup
{
    Team_01,
    Team_02,
}

public enum WeaponModelSlot
{
    RightHandSlot,
    LeftHandWeaponSlot,
    LeftHandShieldSlot,
    BackSlot,
    LeftHandAsymmetricWeaponSlot,
}

public enum WeaponType
{
    Weapon,
    Shield,
}

public enum WeaponClass
{
    Fist,
    StraightSword,
    MediumShield,
    LightShield,
    Bow,
    Axe,
    GreatAxe,
    CurvedSword,
    Hammer,
    Rapier,
    Greatsword,
    ColossalSword,
}

public enum DualWieldGroup
{
    None,
    StraightSword,
    Axe,
    CurvedSword,
    GreatAxe,
    Hammer,
    Rapier,
    Greatsword,
    ColossalSword,
}

public enum SpellClass
{
    Incantation,
    Sorcery,
}

public enum ProjectileClass
{
    Arrow,
    Bolt,
}

public enum ProjectileSlot
{
    MainProjectileSlot,
    SecondaryProjectileSlot,
}

public enum EquipmentModelType
{
    FullHelmet,
    Hat,
    Hood,
    HelmetAcessorie,
    FaceCover,
    Torso,
    Back,
    RightShoulder,
    RightUpperArm,
    RightElbow,
    RightLowerArm,
    RightHand,
    LeftShoulder,
    LeftUpperArm,
    LeftElbow,
    LeftLowerArm,
    LeftHand,
    Hips,
    HipsAttachment,
    RightLeg,
    RightKnee,
    LeftLeg,
    LeftKnee
}

public enum EquipmentType
{
    RightWeapon01,
    RightWeapon02,
    RightWeapon03,
    LeftWeapon01,
    LeftWeapon02,
    LeftWeapon03,
    Head,
    Body,
    Legs,
    Hands,
    MainProjectile,
    SecondaryProjectile,
    QuickSlot01,
    QuickSlot02,
    QuickSlot03,
    QuickSlot04,
    QuickSlot05,
    QuickSlot06,
    QuickSlot07,
    QuickSlot08,
    QuickSlot09,
    QuickSlot10,
}

public enum HeadEquipmentType
{
    FullHelmet, //遮住全部
    Hat,        //不遮挡
    Hood,       //遮住头发
    FaceCover   //遮住脸
}

public enum AttackType
{
    LightAttack01,
    LightAttack02,
    LightAttack03,

    HeavyAttack01,
    HeavyAttack02,

    ChargedAttack01,
    ChargedAttack02,

    RunningAttack01,
    RollingAttack01,
    BackstepAttack01,

    JumpLightAttack01,
    JumpHeavyAttack01,

    HuntGiant01,

    SquareOffLightAttack01,
    SquareOffHeavyAttack01,

    LionsClaw01,

    StormBlade01,
    StormBlade02,
    StormBlade03,
}

public enum DamageIntensity
{
    Ping,
    Light,
    Medium,
    Heavy,
    Colossal,
}

public enum PickUpItemType
{
    WorldSpawn,
    CharacterDrop,
}

public enum StartingClass
{
    Knight,
    Archer,
    Berserker,
    Wretch,
    Caster,
}

public enum PlayerAtrribute
{
    None,
    Vigor,
    Mind,
    Endurance,
    Strength,
    Dexterity,
    Intelligence,
    Faith,
    Arcane
}

public enum DistanceType
{
    PointBlank,
    Near,
    Mid,
    Far,
}

public enum ImpactType : byte
{
    None = 0,               // 0级：无硬直 (No Stagger)
    ShortStagger = 1,       // 1级：短硬直 (Short Stagger)
    ModerateStagger = 2,    // 2级：中硬直 (Moderate Stagger)
    LongStagger = 3,        // 3级：长硬直 (Long Stagger)
    Knockdown = 4,
    LaunchUp = 5,
}

public enum NetWorkItemType
{
    CreateRoom,
    JoinRoom,
    LeaveRoom,
    CloseRoom,
}

public enum ScalingLevel
{
    None = -1,
    EScaling = 0,
    DScaling = 1,
    CScaling = 2,
    BScaling = 3,
    AScaling = 4,
    Scaling = 5,
}
