using System;
using System.Collections.Generic;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Math;
using UnityEngine;

namespace AF.Client.Core
{
    public class GameSessionState : MonoBehaviour
    {
        private static GameSessionState _instance;
        public static GameSessionState Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("GameSessionState");
                    _instance = go.AddComponent<GameSessionState>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public string BackendBaseUrl { get; set; } = ResolveDefaultBackendUrl();
        public string JwtToken { get; private set; } = string.Empty;
        public DateTime TokenExpiresAtUtc { get; private set; }
        public PlayerProfileDto Profile { get; private set; } = new PlayerProfileDto();
        public HomesteadDto MyHomestead { get; set; }
        public HomesteadDto VisitedHomestead { get; set; }
        public LobbyDto ActiveLobby { get; set; }
        public TradeSessionDto ActiveTrade { get; set; }
        public List<EscrowContractDto> EscrowContracts { get; } = new List<EscrowContractDto>();
        public List<InventoryStackDto> TripLoot { get; } = new List<InventoryStackDto>();

        public EquippedSlotKind ActiveWeaponSlot { get; private set; } = EquippedSlotKind.PrimaryWeapon;

        public string LastStatusMessage { get; private set; } = "Ready";

        public event Action ProfileUpdated;
        public event Action<string> StatusChanged;
        public event Action TripLootUpdated;
        public event Action HomesteadUpdated;
        public event Action<bool> BuildModeChanged;
        public event Action<string> ToastRequested;
        public event Action ActiveWeaponChanged;

        public bool IsAuthenticated => !string.IsNullOrEmpty(JwtToken) && Profile != null && Profile.Id != Guid.Empty;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            BackendBaseUrl = ResolveDefaultBackendUrl();
        }

        public static string ResolveDefaultBackendUrl()
        {
            var env = Environment.GetEnvironmentVariable("AF_LIVE_BACKEND_URL");
            if (!string.IsNullOrWhiteSpace(env))
            {
                return env.TrimEnd('/');
            }

            return "http://localhost:8080";
        }

        public void SetAuth(AuthResponseDto auth)
        {
            if (auth == null) return;
            JwtToken = auth.Token ?? string.Empty;
            TokenExpiresAtUtc = auth.ExpiresAtUtc;
            SetProfile(auth.Player);
            SetStatus($"Signed in as {Profile.DisplayName}");
        }

        public void ClearAuth()
        {
            JwtToken = string.Empty;
            TokenExpiresAtUtc = DateTime.MinValue;
            Profile = new PlayerProfileDto();
            MyHomestead = null;
            VisitedHomestead = null;
            ActiveLobby = null;
            ActiveTrade = null;
            EscrowContracts.Clear();
            TripLoot.Clear();
            ActiveWeaponSlot = EquippedSlotKind.PrimaryWeapon;
            ProfileUpdated?.Invoke();
            ActiveWeaponChanged?.Invoke();
            TripLootUpdated?.Invoke();
            HomesteadUpdated?.Invoke();
            SetStatus("Signed out");
        }

        public void SetProfile(PlayerProfileDto profile)
        {
            Profile = profile ?? new PlayerProfileDto();
            ProfileUpdated?.Invoke();
        }

        public void SetMyHomestead(HomesteadDto homestead)
        {
            MyHomestead = homestead;
            HomesteadUpdated?.Invoke();
        }

        public void SetVisitedHomestead(HomesteadDto homestead)
        {
            VisitedHomestead = homestead;
            HomesteadUpdated?.Invoke();
        }

        public void NotifyBuildModeChanged(bool active)
        {
            BuildModeChanged?.Invoke(active);
        }

        public void PushToast(string message)
        {
            ToastRequested?.Invoke(message ?? string.Empty);
        }

        public HomesteadDto EnsureOfflineStarterHomestead()
        {
            if (MyHomestead != null)
            {
                return MyHomestead;
            }

            DateTime now = DateTime.UtcNow;
            var ownerId = Profile != null ? Profile.Id : Guid.Empty;
            var ownerName = Profile != null && !string.IsNullOrWhiteSpace(Profile.DisplayName)
                ? Profile.DisplayName
                : "Player";

            var homestead = new HomesteadDto
            {
                OwnerPlayerId = ownerId,
                OwnerDisplayName = ownerName,
                AllowVisitorVisit = true,
                AllowVisitorSteal = false,
                StealQuotaPerVisitor = 2,
                StealCooldownSeconds = 300,
                GridWidth = HomesteadGridMath.GridWidth,
                GridHeight = HomesteadGridMath.GridHeight,
                UpdatedAtUtc = now
            };

            int plotIdx = 0;
            for (int y = 8; y <= 9; y++)
            {
                for (int x = 7; x <= 9; x++)
                {
                    homestead.Plots.Add(new HomesteadPlotDto { PlotIndex = plotIdx });
                    homestead.Structures.Add(new HomesteadStructureDto
                    {
                        Id = Guid.NewGuid(),
                        StructureType = HomesteadStructureType.FarmPlot,
                        GridX = x,
                        GridY = y,
                        RotationDegrees = 0,
                        LinkedPlotIndex = plotIdx,
                        PlacedAtUtc = now
                    });
                    plotIdx++;
                }
            }

            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.CookingStation,
                GridX = 12,
                GridY = 8,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Forge,
                GridX = 12,
                GridY = 10,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Chest,
                GridX = 11,
                GridY = 7,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });
            homestead.Structures.Add(new HomesteadStructureDto
            {
                Id = Guid.NewGuid(),
                StructureType = HomesteadStructureType.Lantern,
                GridX = 10,
                GridY = 7,
                RotationDegrees = 0,
                PlacedAtUtc = now
            });

            SetMyHomestead(homestead);
            return homestead;
        }

        public void UpdateBuffAndInventory(CookResponseDto cookResponse)
        {
            if (cookResponse == null) return;
            if (Profile == null) Profile = new PlayerProfileDto();
            Profile.ActiveBuff = cookResponse.ActiveBuff;
            Profile.Professions = cookResponse.Professions ?? Profile.Professions;
            Profile.Inventory = cookResponse.Inventory ?? Profile.Inventory;
            ProfileUpdated?.Invoke();
        }

        public void SetStatus(string message)
        {
            LastStatusMessage = message ?? string.Empty;
            StatusChanged?.Invoke(LastStatusMessage);
        }

        public void AddTripLoot(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return;

            for (int i = 0; i < TripLoot.Count; i++)
            {
                if (TripLoot[i].ItemId == itemId)
                {
                    TripLoot[i].Quantity += quantity;
                    TripLootUpdated?.Invoke();
                    return;
                }
            }

            TripLoot.Add(new InventoryStackDto { ItemId = itemId, Quantity = quantity });
            TripLootUpdated?.Invoke();
        }

        public void RestoreTripLoot(IEnumerable<InventoryStackDto> stacks)
        {
            if (stacks == null) return;
            foreach (var stack in stacks)
            {
                if (stack != null && stack.Quantity > 0)
                {
                    AddTripLoot(stack.ItemId, stack.Quantity);
                }
            }
        }

        public void ClearTripLoot()
        {
            TripLoot.Clear();
            TripLootUpdated?.Invoke();
        }

        public void AddLocalInventory(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId) || quantity == 0) return;
            if (Profile == null) Profile = new PlayerProfileDto();

            for (int i = 0; i < Profile.Inventory.Count; i++)
            {
                if (Profile.Inventory[i].ItemId == itemId)
                {
                    Profile.Inventory[i].Quantity = System.Math.Max(0, Profile.Inventory[i].Quantity + quantity);
                    if (Profile.Inventory[i].Quantity == 0)
                    {
                        Profile.Inventory.RemoveAt(i);
                    }
                    ProfileUpdated?.Invoke();
                    return;
                }
            }

            if (quantity > 0)
            {
                Profile.Inventory.Add(new InventoryStackDto { ItemId = itemId, Quantity = quantity });
                ProfileUpdated?.Invoke();
            }
        }

        public static EquippedSlotKind ResolveEffectiveSlot(EquipmentInstanceDto gear)
        {
            if (gear == null || !gear.IsEquipped)
            {
                return EquippedSlotKind.None;
            }

            if (gear.EquippedSlot != EquippedSlotKind.None)
            {
                return gear.EquippedSlot;
            }

            if (GameCatalog.Items.TryGetValue(gear.ItemId, out var def))
            {
                if (def.Slot == EquipmentSlot.Armor) return EquippedSlotKind.Armor;
                if (def.Slot == EquipmentSlot.Weapon) return EquippedSlotKind.PrimaryWeapon;
            }

            return EquippedSlotKind.None;
        }

        public EquipmentInstanceDto GetEquippedInSlot(EquippedSlotKind slot)
        {
            if (Profile == null || Profile.Equipment == null || slot == EquippedSlotKind.None)
            {
                return null;
            }

            for (int i = 0; i < Profile.Equipment.Count; i++)
            {
                var gear = Profile.Equipment[i];
                if (ResolveEffectiveSlot(gear) == slot)
                {
                    return gear;
                }
            }

            return null;
        }

        public EquipmentInstanceDto GetActiveWeapon()
        {
            var active = GetEquippedInSlot(ActiveWeaponSlot);
            if (active != null)
            {
                return active;
            }

            var otherSlot = ActiveWeaponSlot == EquippedSlotKind.PrimaryWeapon
                ? EquippedSlotKind.SecondaryWeapon
                : EquippedSlotKind.PrimaryWeapon;
            return GetEquippedInSlot(otherSlot);
        }

        public EquipmentInstanceDto GetOffhandWeapon()
        {
            var otherSlot = ActiveWeaponSlot == EquippedSlotKind.PrimaryWeapon
                ? EquippedSlotKind.SecondaryWeapon
                : EquippedSlotKind.PrimaryWeapon;
            return GetEquippedInSlot(otherSlot);
        }

        public WeaponArchetype GetActiveWeaponArchetype()
        {
            var active = GetActiveWeapon();
            if (active != null && GameCatalog.Items.TryGetValue(active.ItemId, out var def))
            {
                return def.WeaponArchetype;
            }

            return WeaponArchetype.LightSword;
        }

        public EquippedSlotKind SwapActiveWeaponSlot()
        {
            ActiveWeaponSlot = ActiveWeaponSlot == EquippedSlotKind.PrimaryWeapon
                ? EquippedSlotKind.SecondaryWeapon
                : EquippedSlotKind.PrimaryWeapon;
            ActiveWeaponChanged?.Invoke();
            ProfileUpdated?.Invoke();
            return ActiveWeaponSlot;
        }

        public (float MaxHp, float MaxStamina, int AttackBonus, int DefenseBonus, float AttackDamageMultiplier, float StaminaRegenMultiplier) GetEffectiveCombatStats()
        {
            float maxHp = CombatMath.MaxHp;
            float maxStamina = CombatMath.MaxStamina;
            int atk = 0;
            int def = 0;
            float atkMult = 1.0f;
            float stamRegenMult = 1.0f;

            if (Profile != null)
            {
                if (Profile.Equipment != null)
                {
                    var activeWeapon = GetEquippedInSlot(ActiveWeaponSlot);
                    if (activeWeapon == null)
                    {
                        var fallbackSlot = ActiveWeaponSlot == EquippedSlotKind.PrimaryWeapon
                            ? EquippedSlotKind.SecondaryWeapon
                            : EquippedSlotKind.PrimaryWeapon;
                        var otherWeapon = GetEquippedInSlot(fallbackSlot);
                        if (otherWeapon != null && GetEquippedInSlot(ActiveWeaponSlot) == null)
                        {
                            // Fallback only if primary/secondary isn't explicitly populated
                            activeWeapon = otherWeapon;
                        }
                    }

                    if (activeWeapon != null)
                    {
                        var effW = CombatMath.GetEffectiveEquipmentStats(activeWeapon);
                        atk += effW.AttackBonus;
                    }

                    var armor = GetEquippedInSlot(EquippedSlotKind.Armor);
                    if (armor != null)
                    {
                        var effA = CombatMath.GetEffectiveEquipmentStats(armor);
                        def += effA.DefenseBonus;
                    }
                }

                var buff = Profile.ActiveBuff;
                if (buff != null && !string.IsNullOrEmpty(buff.SourceItemId) && buff.ExpiresAtUtc > DateTime.UtcNow)
                {
                    maxHp += buff.MaxHpBonus;
                    maxStamina += buff.MaxStaminaBonus;
                    atkMult = buff.AttackDamageMultiplier > 0f ? buff.AttackDamageMultiplier : 1.0f;
                    stamRegenMult = buff.StaminaRegenMultiplier > 0f ? buff.StaminaRegenMultiplier : 1.0f;
                }
            }

            return (maxHp, maxStamina, atk, def, atkMult, stamRegenMult);
        }

        public static ProfessionType GetProfessionForItem(string itemId)
        {
            if (GameCatalog.Items.TryGetValue(itemId, out var def))
            {
                switch (def.Category)
                {
                    case ItemCategory.Fish:
                        return ProfessionType.Fishing;
                    case ItemCategory.Ore:
                        return ProfessionType.Mining;
                    case ItemCategory.Seed:
                    case ItemCategory.Crop:
                        return ProfessionType.Farming;
                    case ItemCategory.BossDrop:
                        return ProfessionType.Warrior;
                }
            }

            return ProfessionType.Warrior;
        }
    }
}
