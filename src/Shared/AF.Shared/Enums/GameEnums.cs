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
        BossDrop,
        Fertilizer,
        Bait,
        Gem,
        Rune,
        Geode,
        ProtectionCharm,
        Elixir
    }

    public enum CookingQuality
    {
        Normal = 0,
        Delicious = 1,
        Masterpiece = 2
    }

    public enum ElixirEffectKind
    {
        None = 0,
        CritFury = 1,
        ParryFocus = 2,
        Vampiric = 3,
        IronSkin = 4,
        FarmMutation = 5,
        FishingLuck = 6,
        MiningFortune = 7,
        ForgeBlessing = 8
    }

    public enum CropQuality
    {
        Normal = 0,
        Silver = 1,
        Gold = 2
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
        ResetLevelOne = 2,
        FarmStarterRich = 3,
        FarmRipenAllCrops = 4,
        FarmUnlockMilestones = 5,
        FarmForceMutations = 6,
        FarmGrantMysteryPouch = 7,
        FishingStarterKit = 8,
        FishingUnlockAllMax = 9,
        MiningBlacksmithStarterKit = 10,
        MiningBlacksmithUnlockAllMax = 11,
        CookingAlchemyStarterKit = 12,
        CookingAlchemyUnlockAllMax = 13
    }

    public enum PickaxeTier
    {
        Wood = 1,
        Iron = 2,
        Gold = 3,
        Mythril = 4,
        Void = 5
    }

    public enum GemStatKind
    {
        AttackBonus = 0,
        StaminaAndCharged = 1,
        HpAndDefense = 2,
        ParryWindow = 3,
        CritChance = 4,
        FishingLuck = 5,
        FarmMutationAndYield = 6,
        MiningDropRate = 7
    }

    public enum RuneEffectKind
    {
        None = 0,
        Lifesteal = 1,
        CritSurge = 2,
        StaminaSiphon = 3,
        ChargedMastery = 4,
        ParryExecution = 5,
        IronBulwark = 6
    }

    public enum FishRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3
    }

    [System.Flags]
    public enum FishMutationFlags
    {
        None = 0,
        Giant = 1,
        Crystal = 2,
        Moonlit = 4,
        Golden = 8
    }

    public enum FishingRodTier
    {
        Bamboo = 1,
        IronRiver = 2,
        MoonCrystal = 3,
        EpicCoral = 4,
        SeaGodLegendary = 5
    }

    public enum FishingCastZone
    {
        Shallow = 0,
        Deep = 1,
        Whirlpool = 2
    }

    public enum FishTimeWindow
    {
        Any = 0,
        DayOnly = 1,
        NightOnly = 2
    }

    public enum FishWeatherWindow
    {
        Any = 0,
        SunnyOnly = 1,
        RainyOnly = 2
    }

    [System.Flags]
    public enum CropMutationFlags
    {
        None = 0,
        Giant = 1,
        Crystal = 2,
        Golden = 4,
        Moonlit = 8
    }

    public enum SoilTier
    {
        Normal = 0,
        Fertile = 1,
        CrystalGold = 2
    }

    public enum FarmToolTier
    {
        BasicSingle = 1,
        WideRow3 = 2,
        MasterArea3x3 = 3
    }

    public enum HomesteadWeather
    {
        Sunny = 0,
        Rainy = 1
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
        Fence = 5,
        Sprinkler = 6,
        StonePath = 7,
        FlowerBed = 8,
        GardenArch = 9,
        Fountain = 10,
        BedCottage = 11,
        GloryMonument = 12,
        AlchemyCauldron = 13
    }
}
