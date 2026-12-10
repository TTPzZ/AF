using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using AF.Backend.Tests.Infrastructure;
using AF.Shared.Catalog;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Localization;
using AF.Shared.Math;
using Xunit;

namespace AF.Backend.Tests
{
    [Collection("BackendIntegration")]
    public class Milestone3CombatAndLoadoutTests : IAsyncLifetime
    {
        private readonly BackendTestFixture _fixture;

        public Milestone3CombatAndLoadoutTests(BackendTestFixture fixture)
        {
            _fixture = fixture;
        }

        public Task InitializeAsync() => _fixture.ResetStateAsync();
        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public void CatalogAndCombatMath_IncludeAllThreeWeaponArchetypesAndRangedRecipes()
        {
            Assert.True(GameCatalog.Items.TryGetValue("equip_iron_blade", out var ironBlade));
            Assert.Equal(WeaponArchetype.LightSword, ironBlade.WeaponArchetype);

            Assert.True(GameCatalog.Items.TryGetValue("equip_sentinel_greatsword", out var greatsword));
            Assert.Equal(WeaponArchetype.HeavyGreatsword, greatsword.WeaponArchetype);

            Assert.True(GameCatalog.Items.TryGetValue("equip_hunter_bow", out var bow));
            Assert.Equal(EquipmentSlot.Weapon, bow.Slot);
            Assert.Equal(WeaponArchetype.RangedBowStaff, bow.WeaponArchetype);

            Assert.True(GameCatalog.Items.TryGetValue("equip_arcane_staff", out var staff));
            Assert.Equal(EquipmentSlot.Weapon, staff.Slot);
            Assert.Equal(WeaponArchetype.RangedBowStaff, staff.WeaponArchetype);

            Assert.True(GameCatalog.Recipes.ContainsKey("recipe_hunter_bow"));
            Assert.True(GameCatalog.Recipes.ContainsKey("recipe_arcane_staff"));

            var light = CombatMath.GetWeaponProfile(WeaponArchetype.LightSword);
            var heavy = CombatMath.GetWeaponProfile(WeaponArchetype.HeavyGreatsword);
            var ranged = CombatMath.GetWeaponProfile(WeaponArchetype.RangedBowStaff);

            Assert.Equal(1.0f, light.ComboMultipliers[0]);
            Assert.Equal(CombatMath.AttackStaminaCost, light.ComboStaminaCosts[0]);
            Assert.True(heavy.SupportsCharge);
            Assert.True(heavy.Range > light.Range);
            Assert.True(ranged.ProjectileSpeed > 0f);
        }

        [Fact]
        public async Task DualWeaponSlots_EquipPrimaryAndSecondarySimultaneously_AndRejectInvalidSlots()
        {
            using var client = _fixture.CreateClient();
            var reg = await client.PostAsJsonAsync("/api/auth/register", new AuthRegisterRequest
            {
                Username = "dualslot_hero",
                Password = "Password123!",
                DisplayName = "DualHero"
            }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.Created, reg.StatusCode);

            var auth = await reg.Content.ReadFromJsonAsync<AuthResponseDto>(BackendTestFixture.SystemTextJsonOptions);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

            // Gather materials to forge Light Sword, Hunter Bow, and Guardian Mail
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "ore_iron", Quantity = 10, Profession = ProfessionType.Mining }, BackendTestFixture.SystemTextJsonOptions);
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "ore_coal", Quantity = 5, Profession = ProfessionType.Mining }, BackendTestFixture.SystemTextJsonOptions);
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "crop_fiber", Quantity = 8, Profession = ProfessionType.Farming }, BackendTestFixture.SystemTextJsonOptions);
            await client.PostAsJsonAsync("/api/players/me/gather", new GatherRequest { ItemId = "drop_beast_fang", Quantity = 2, Profession = ProfessionType.Warrior }, BackendTestFixture.SystemTextJsonOptions);

            var forgeBladeResp = await client.PostAsJsonAsync("/api/players/me/forge", new ForgeRequest { RecipeId = "recipe_iron_blade" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, forgeBladeResp.StatusCode);
            var bladeEq = (await forgeBladeResp.Content.ReadFromJsonAsync<ForgeResponseDto>(BackendTestFixture.SystemTextJsonOptions)).CraftedEquipment;

            var forgeBowResp = await client.PostAsJsonAsync("/api/players/me/forge", new ForgeRequest { RecipeId = "recipe_hunter_bow" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, forgeBowResp.StatusCode);
            var bowEq = (await forgeBowResp.Content.ReadFromJsonAsync<ForgeResponseDto>(BackendTestFixture.SystemTextJsonOptions)).CraftedEquipment;

            var forgeArmorResp = await client.PostAsJsonAsync("/api/players/me/forge", new ForgeRequest { RecipeId = "recipe_guardian_mail" }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, forgeArmorResp.StatusCode);
            var armorEq = (await forgeArmorResp.Content.ReadFromJsonAsync<ForgeResponseDto>(BackendTestFixture.SystemTextJsonOptions)).CraftedEquipment;

            // 1. Equip blade with empty body (legacy compatibility -> defaults to PrimaryWeapon)
            var eqPrimaryResp = await client.PostAsync($"/api/players/me/equipment/{bladeEq.Id}/equip", null);
            Assert.Equal(HttpStatusCode.OK, eqPrimaryResp.StatusCode);

            // 2. Equip bow explicitly to SecondaryWeapon
            var eqSecondaryResp = await client.PostAsJsonAsync($"/api/players/me/equipment/{bowEq.Id}/equip", new EquipRequest { TargetSlot = EquippedSlotKind.SecondaryWeapon }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, eqSecondaryResp.StatusCode);

            // 3. Equip armor to Armor slot
            var eqArmorResp = await client.PostAsJsonAsync($"/api/players/me/equipment/{armorEq.Id}/equip", new EquipRequest { TargetSlot = EquippedSlotKind.Armor }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.OK, eqArmorResp.StatusCode);

            // Reload full profile from PostgreSQL and confirm all 3 slots stay equipped simultaneously
            var profile = await client.GetFromJsonAsync<PlayerProfileDto>("/api/players/me", BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(3, profile.Equipment.Count(e => e.IsEquipped));
            Assert.Equal(EquippedSlotKind.PrimaryWeapon, profile.Equipment.Single(e => e.Id == bladeEq.Id).EquippedSlot);
            Assert.Equal(EquippedSlotKind.SecondaryWeapon, profile.Equipment.Single(e => e.Id == bowEq.Id).EquippedSlot);
            Assert.Equal(EquippedSlotKind.Armor, profile.Equipment.Single(e => e.Id == armorEq.Id).EquippedSlot);

            // 4. Attempting to equip Armor into SecondaryWeapon fails with 400 INVALID_EQUIP_SLOT in VI
            var badArmorSlot = await client.PostAsJsonAsync($"/api/players/me/equipment/{armorEq.Id}/equip", new EquipRequest { TargetSlot = EquippedSlotKind.SecondaryWeapon }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, badArmorSlot.StatusCode);
            var badArmorErr = await badArmorSlot.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("INVALID_EQUIP_SLOT", badArmorErr.Code);
            Assert.Equal(LocalizationTable.GetErrorMessage("INVALID_EQUIP_SLOT", GameLanguage.Vietnamese), badArmorErr.Message);

            // 5. Attempting to equip Weapon into Armor fails with 400 INVALID_EQUIP_SLOT in EN
            var badWeaponSlot = await client.PostAsJsonAsync($"/api/players/me/equipment/{bladeEq.Id}/equip?lang=en", new EquipRequest { TargetSlot = EquippedSlotKind.Armor }, BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal(HttpStatusCode.BadRequest, badWeaponSlot.StatusCode);
            var badWeaponErr = await badWeaponSlot.Content.ReadFromJsonAsync<ApiErrorDto>(BackendTestFixture.SystemTextJsonOptions);
            Assert.Equal("INVALID_EQUIP_SLOT", badWeaponErr.Code);
            Assert.Equal(LocalizationTable.GetErrorMessage("INVALID_EQUIP_SLOT", GameLanguage.English), badWeaponErr.Message);
        }
    }
}
