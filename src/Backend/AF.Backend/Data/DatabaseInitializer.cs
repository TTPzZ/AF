using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AF.Backend.Data
{
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AFDbContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");

            const int maxAttempts = 10;
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    await db.Database.EnsureCreatedAsync(cancellationToken);
                    await ApplyMilestone2SchemaAndBackfillAsync(db, cancellationToken);
                    await ApplyMilestone3SchemaAndBackfillAsync(db, cancellationToken);
                    await ApplyMilestone6SchemaAndBackfillAsync(db, cancellationToken);
                    await ApplyMilestone6V2SchemaAndBackfillAsync(db, cancellationToken);
                    await ApplyMilestone7SchemaAndBackfillAsync(db, cancellationToken);
                    await ApplyMilestone8SchemaAndBackfillAsync(db, cancellationToken);
                    await ApplyMilestone9SchemaAndBackfillAsync(db, cancellationToken);
                    logger.LogInformation("Database initialized cleanly via EnsureCreatedAsync + M2/M3/M6/M7/M8/M9 schema migrations.");
                    return;
                }
                catch (Exception ex) when (attempt < maxAttempts && !cancellationToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Database initialization attempt {Attempt}/{MaxAttempts} failed; retrying in 1s...", attempt, maxAttempts);
                    await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
                }
            }
        }

        private static async Task ApplyMilestone2SchemaAndBackfillAsync(AFDbContext db, CancellationToken cancellationToken)
        {
            const string ddl = @"
                ALTER TABLE ""Homesteads"" ADD COLUMN IF NOT EXISTS ""AllowVisitorVisit"" boolean NOT NULL DEFAULT TRUE;

                CREATE TABLE IF NOT EXISTS ""HomesteadStructures"" (
                    ""Id"" uuid NOT NULL,
                    ""OwnerPlayerId"" uuid NOT NULL,
                    ""StructureType"" text NOT NULL,
                    ""GridX"" integer NOT NULL,
                    ""GridY"" integer NOT NULL,
                    ""RotationDegrees"" integer NOT NULL,
                    ""LinkedPlotIndex"" integer NULL,
                    ""PlacedAtUtc"" timestamp with time zone NOT NULL,
                    CONSTRAINT ""PK_HomesteadStructures"" PRIMARY KEY (""Id""),
                    CONSTRAINT ""FK_HomesteadStructures_Homesteads_OwnerPlayerId""
                        FOREIGN KEY (""OwnerPlayerId"") REFERENCES ""Homesteads"" (""OwnerPlayerId"") ON DELETE CASCADE
                );

                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_HomesteadStructures_OwnerPlayerId_GridX_GridY""
                    ON ""HomesteadStructures"" (""OwnerPlayerId"", ""GridX"", ""GridY"");

                CREATE INDEX IF NOT EXISTS ""IX_HomesteadStructures_OwnerPlayerId_LinkedPlotIndex""
                    ON ""HomesteadStructures"" (""OwnerPlayerId"", ""LinkedPlotIndex"");";

            await db.Database.ExecuteSqlRawAsync(ddl, cancellationToken);

            var homesteadsWithoutStructures = await db.Homesteads
                .Where(h => !h.Structures.Any())
                .Select(h => h.OwnerPlayerId)
                .ToListAsync(cancellationToken);

            if (homesteadsWithoutStructures.Count > 0)
            {
                var now = DateTime.UtcNow;
                foreach (var ownerId in homesteadsWithoutStructures)
                {
                    var starter = StarterHomesteadLayout.CreateStarterStructures(ownerId, now);
                    db.HomesteadStructures.AddRange(starter);
                }

                await db.SaveChangesAsync(cancellationToken);
            }
        }

        private static async Task ApplyMilestone3SchemaAndBackfillAsync(AFDbContext db, CancellationToken cancellationToken)
        {
            const string ddl = @"
                ALTER TABLE ""EquipmentInstances"" ADD COLUMN IF NOT EXISTS ""EquippedSlot"" text NOT NULL DEFAULT 'None';

                UPDATE ""EquipmentInstances""
                SET ""EquippedSlot"" = CASE
                    WHEN ""ItemId"" IN ('equip_guardian_mail', 'equip_mythril_aegis') THEN 'Armor'
                    ELSE 'PrimaryWeapon'
                END
                WHERE ""IsEquipped"" = TRUE AND ""EquippedSlot"" = 'None';";

            await db.Database.ExecuteSqlRawAsync(ddl, cancellationToken);
        }

        private static async Task ApplyMilestone6SchemaAndBackfillAsync(AFDbContext db, CancellationToken cancellationToken)
        {
            const string ddl = @"
                ALTER TABLE ""Players"" ADD COLUMN IF NOT EXISTS ""EquippedSkinId"" varchar(64) NOT NULL DEFAULT 'skin_classic_farmer';
                ALTER TABLE ""Players"" ADD COLUMN IF NOT EXISTS ""UnlockedSkinsJson"" text NOT NULL DEFAULT '[""skin_classic_farmer""]';

                ALTER TABLE ""Homesteads"" ADD COLUMN IF NOT EXISTS ""FarmDay"" integer NOT NULL DEFAULT 1;
                ALTER TABLE ""Homesteads"" ADD COLUMN IF NOT EXISTS ""PendingShipmentJson"" text NOT NULL DEFAULT '[]';
                ALTER TABLE ""Homesteads"" ADD COLUMN IF NOT EXISTS ""FarmProgressJson"" text NOT NULL DEFAULT '{{}}';

                ALTER TABLE ""HomesteadPlots"" ADD COLUMN IF NOT EXISTS ""FertilizerId"" varchar(64) NULL;";

            await db.Database.ExecuteSqlRawAsync(ddl, cancellationToken);
        }

        private static async Task ApplyMilestone6V2SchemaAndBackfillAsync(AFDbContext db, CancellationToken cancellationToken)
        {
            const string ddl = @"
                ALTER TABLE ""Homesteads"" ADD COLUMN IF NOT EXISTS ""Weather"" text NOT NULL DEFAULT 'Sunny';
                ALTER TABLE ""Homesteads"" ADD COLUMN IF NOT EXISTS ""MutatedCropsJson"" text NOT NULL DEFAULT '[]';

                ALTER TABLE ""HomesteadPlots"" ADD COLUMN IF NOT EXISTS ""SoilTier"" text NOT NULL DEFAULT 'Normal';
                ALTER TABLE ""HomesteadPlots"" ADD COLUMN IF NOT EXISTS ""Mutations"" integer NOT NULL DEFAULT 0;";

            await db.Database.ExecuteSqlRawAsync(ddl, cancellationToken);
        }

        private static async Task ApplyMilestone7SchemaAndBackfillAsync(AFDbContext db, CancellationToken cancellationToken)
        {
            const string ddl = @"
                ALTER TABLE ""Players"" ADD COLUMN IF NOT EXISTS ""FishingProgressJson"" text NOT NULL DEFAULT '{{}}';
                ALTER TABLE ""Players"" ADD COLUMN IF NOT EXISTS ""ActiveBuffParryWindowBonusSeconds"" real NOT NULL DEFAULT 0;
                ALTER TABLE ""Players"" ADD COLUMN IF NOT EXISTS ""ActiveBuffChargedDamageMultiplier"" real NOT NULL DEFAULT 1;";

            await db.Database.ExecuteSqlRawAsync(ddl, cancellationToken);
        }

        private static async Task ApplyMilestone8SchemaAndBackfillAsync(AFDbContext db, CancellationToken cancellationToken)
        {
            const string ddl = @"
                ALTER TABLE ""Players"" ADD COLUMN IF NOT EXISTS ""MiningBlacksmithProgressJson"" text NOT NULL DEFAULT '{{}}';
                ALTER TABLE ""EquipmentInstances"" ADD COLUMN IF NOT EXISTS ""EnhancementLevel"" integer NOT NULL DEFAULT 0;
                ALTER TABLE ""EquipmentInstances"" ADD COLUMN IF NOT EXISTS ""FailCount"" integer NOT NULL DEFAULT 0;
                ALTER TABLE ""EquipmentInstances"" ADD COLUMN IF NOT EXISTS ""GreatSuccessBonusPercent"" integer NOT NULL DEFAULT 0;
                ALTER TABLE ""EquipmentInstances"" ADD COLUMN IF NOT EXISTS ""FailurePenaltyPercent"" integer NOT NULL DEFAULT 0;
                ALTER TABLE ""EquipmentInstances"" ADD COLUMN IF NOT EXISTS ""RuneId"" varchar(64) NOT NULL DEFAULT '';
                ALTER TABLE ""EquipmentInstances"" ADD COLUMN IF NOT EXISTS ""SocketedGemsJson"" text NOT NULL DEFAULT '[]';
                ALTER TABLE ""EquipmentInstances"" ADD COLUMN IF NOT EXISTS ""IsMonsterDrop"" boolean NOT NULL DEFAULT FALSE;";

            await db.Database.ExecuteSqlRawAsync(ddl, cancellationToken);
        }

        private static async Task ApplyMilestone9SchemaAndBackfillAsync(AFDbContext db, CancellationToken cancellationToken)
        {
            const string ddl = @"
                ALTER TABLE ""Players"" ADD COLUMN IF NOT EXISTS ""CookingAlchemyProgressJson"" text NOT NULL DEFAULT '{{}}';
                ALTER TABLE ""Players"" ADD COLUMN IF NOT EXISTS ""ActiveElixirJson"" text NULL;";

            await db.Database.ExecuteSqlRawAsync(ddl, cancellationToken);
        }
    }
}
