using AF.Backend.Data;
using AF.Shared.Catalog;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AF.Backend.Tests
{
    public class PlaceholderTests
    {
        [Fact]
        public void GameCatalog_ShouldExposeExpectedSeedAndRecipes()
        {
            Assert.True(GameCatalog.Crops.ContainsKey("seed_wheat"));
            Assert.True(GameCatalog.Recipes.ContainsKey("recipe_hearty_stew"));
            Assert.True(GameCatalog.Recipes.ContainsKey("recipe_iron_blade"));
        }

        [Fact]
        public void DbContext_PlayersTable_UsesSystemXminConcurrencyTokenWithoutPhysicalColumn()
        {
            var opts = new DbContextOptionsBuilder<AFDbContext>()
                .UseNpgsql("Host=localhost;Database=dummy")
                .Options;
            using var db = new AFDbContext(opts);
            var sql = db.Database.GenerateCreateScript();
            Assert.Contains("CREATE TABLE \"Players\"", sql);
            Assert.DoesNotContain("\"xmin\"", sql);
        }
    }
}
