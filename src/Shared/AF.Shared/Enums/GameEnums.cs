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

    public enum WeaponArchetype
    {
        LightSword = 0,
        HeavyGreatsword = 1,
        RangedBowStaff = 2
    }

    public enum EquippedSlotKind
    {
        None = 0,
        PrimaryWeapon = 1,
        SecondaryWeapon = 2,
        Armor = 3
    }

    public enum DevTestKitType
    {
        AllWeapons = 0,
        EndgameMasterwork = 1,
        ResetLevelOne = 2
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

    public enum GameLanguage
    {
        Vietnamese = 0,
        English = 1
    }

    public enum HomesteadStructureType
    {
        FarmPlot = 0,
        CookingStation = 1,
        Forge = 2,
        Chest = 3,
        Lantern = 4,
        Fence = 5
    }
}
