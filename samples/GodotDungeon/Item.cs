namespace GodotDungeon;

public enum Item
{
    HealingPotion,
    HastePotion,
    Sword,
    Armor,
}

public static class ItemExtensions
{
    public static string Name(this Item item) => item switch
    {
        Item.HealingPotion => "healing potion",
        Item.HastePotion => "haste potion",
        Item.Sword => "sword",
        _ => "armor",
    };
}
