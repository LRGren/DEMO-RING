using UnityEngine;

[CreateAssetMenu(fileName = "SmithingStoneItem", menuName = "Items/QuickSlotItems/SmithingStoneItem")]
public class SmithingStoneItem : QuickSlotItem
{
    [Header("Smithing Stone Item")]
    public int smithingStoneLevel;

    public override int GetAmountOfItem(PlayerManager player)
    {
        return base.GetAmountOfItem(player);
    }

    public override void SetAmountOfItem(PlayerManager player, int amount)
    {
        base.SetAmountOfItem(player, amount);
    }
}
