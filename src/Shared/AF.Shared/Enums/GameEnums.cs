namespace AF.Shared.Enums
{
    public enum ProfessionType
    {
        Farming,
        Fishing,
        Mining,
        Blacksmithing,
        CookingAlchemy,
        Warrior
    }

    public enum ItemCategory
    {
        Seed,
        Crop,
        Fish,
        Ore,
        Material,
        Consumable,
        Equipment,
        BossDrop
    }

    public enum EquipmentSlot
    {
        None,
        Weapon,
        Armor
    }

    public enum QualityTier
    {
        Common,
        Fine,
        Superior,
        Masterwork
    }

    public enum LobbyStatus
    {
        Waiting,
        InGame,
        Closed
    }

    public enum TradeStatus
    {
        Pending,
        Completed,
        Cancelled
    }

    public enum EscrowStatus
    {
        Open,
        InProgress,
        Completed,
        Cancelled
    }
}
