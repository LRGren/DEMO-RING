public class AIMaleniaCharacterManager : AIBossCharacterManager
{
    public AIMaleniaCharacterCombatManager maleniaCombatManager;

    protected override void Awake()
    {
        base.Awake();
        maleniaCombatManager = GetComponent<AIMaleniaCharacterCombatManager>();
    }
}
