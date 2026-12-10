using Microsoft.EntityFrameworkCore;

namespace AF.Backend.Data
{
    public class AFDbContext : DbContext
    {
        public AFDbContext(DbContextOptions<AFDbContext> options) : base(options)
        {
        }

        public DbSet<PlayerEntity> Players => Set<PlayerEntity>();
        public DbSet<PlayerProfessionEntity> PlayerProfessions => Set<PlayerProfessionEntity>();
        public DbSet<InventoryStackEntity> InventoryStacks => Set<InventoryStackEntity>();
        public DbSet<EquipmentInstanceEntity> EquipmentInstances => Set<EquipmentInstanceEntity>();
        public DbSet<LobbyEntity> Lobbies => Set<LobbyEntity>();
        public DbSet<LobbyMemberEntity> LobbyMembers => Set<LobbyMemberEntity>();
        public DbSet<HomesteadEntity> Homesteads => Set<HomesteadEntity>();
        public DbSet<HomesteadPlotEntity> HomesteadPlots => Set<HomesteadPlotEntity>();
        public DbSet<HomesteadStructureEntity> HomesteadStructures => Set<HomesteadStructureEntity>();
        public DbSet<HomesteadStealLogEntity> HomesteadStealLogs => Set<HomesteadStealLogEntity>();
        public DbSet<TradeSessionEntity> TradeSessions => Set<TradeSessionEntity>();
        public DbSet<EscrowContractEntity> EscrowContracts => Set<EscrowContractEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PlayerEntity>(b =>
            {
                b.ToTable("Players");
                b.HasKey(e => e.Id);
                b.HasIndex(e => e.Username).IsUnique();
                b.Property(e => e.Username).IsRequired().HasMaxLength(64);
                b.Property(e => e.PasswordHash).IsRequired();
                b.Property(e => e.DisplayName).IsRequired().HasMaxLength(64);
                b.Property(e => e.EquippedSkinId).HasMaxLength(64).HasDefaultValue("skin_classic_farmer");
                b.Property(e => e.UnlockedSkinsJson).HasDefaultValue("[\"skin_classic_farmer\"]");
                b.Property<uint>("xmin").IsRowVersion();
            });

            modelBuilder.Entity<PlayerProfessionEntity>(b =>
            {
                b.ToTable("PlayerProfessions");
                b.HasKey(e => new { e.PlayerId, e.ProfessionType });
                b.Property(e => e.ProfessionType).HasConversion<string>();
                b.HasOne(e => e.Player)
                    .WithMany(p => p.Professions)
                    .HasForeignKey(e => e.PlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<InventoryStackEntity>(b =>
            {
                b.ToTable("InventoryStacks");
                b.HasKey(e => new { e.PlayerId, e.ItemId });
                b.Property(e => e.ItemId).IsRequired().HasMaxLength(64);
                b.HasOne(e => e.Player)
                    .WithMany(p => p.InventoryStacks)
                    .HasForeignKey(e => e.PlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<EquipmentInstanceEntity>(b =>
            {
                b.ToTable("EquipmentInstances");
                b.HasKey(e => e.Id);
                b.Property(e => e.ItemId).IsRequired().HasMaxLength(64);
                b.Property(e => e.QualityTier).HasConversion<string>();
                b.Property(e => e.EquippedSlot).HasConversion<string>().HasDefaultValue(AF.Shared.Enums.EquippedSlotKind.None);
                b.Property(e => e.CrafterName).IsRequired().HasMaxLength(64);
                b.HasOne(e => e.OwnerPlayer)
                    .WithMany(p => p.EquipmentInstances)
                    .HasForeignKey(e => e.OwnerPlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LobbyEntity>(b =>
            {
                b.ToTable("Lobbies");
                b.HasKey(e => e.Id);
                b.Property(e => e.Name).IsRequired().HasMaxLength(100);
                b.Property(e => e.Status).HasConversion<string>();
            });

            modelBuilder.Entity<LobbyMemberEntity>(b =>
            {
                b.ToTable("LobbyMembers");
                b.HasKey(e => new { e.LobbyId, e.PlayerId });
                b.Property(e => e.DisplayName).IsRequired().HasMaxLength(64);
                b.HasOne(e => e.Lobby)
                    .WithMany(l => l.Members)
                    .HasForeignKey(e => e.LobbyId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<HomesteadEntity>(b =>
            {
                b.ToTable("Homesteads");
                b.HasKey(e => e.OwnerPlayerId);
                b.Property(e => e.AllowVisitorVisit).HasDefaultValue(true);
                b.Property(e => e.FarmDay).HasDefaultValue(1);
                b.Property(e => e.Weather).HasConversion<string>().HasDefaultValue(AF.Shared.Enums.HomesteadWeather.Sunny);
                b.Property(e => e.PendingShipmentJson).HasDefaultValue("[]");
                b.Property(e => e.FarmProgressJson).HasDefaultValue("{}");
                b.Property(e => e.MutatedCropsJson).HasDefaultValue("[]");
                b.HasOne(e => e.OwnerPlayer)
                    .WithOne(p => p.Homestead)
                    .HasForeignKey<HomesteadEntity>(e => e.OwnerPlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<HomesteadPlotEntity>(b =>
            {
                b.ToTable("HomesteadPlots");
                b.HasKey(e => e.Id);
                b.HasIndex(e => new { e.OwnerPlayerId, e.PlotIndex }).IsUnique();
                b.Property(e => e.CropId).HasMaxLength(64);
                b.Property(e => e.FertilizerId).HasMaxLength(64);
                b.Property(e => e.SoilTier).HasConversion<string>().HasDefaultValue(AF.Shared.Enums.SoilTier.Normal);
                b.HasOne(e => e.Homestead)
                    .WithMany(h => h.Plots)
                    .HasForeignKey(e => e.OwnerPlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<HomesteadStructureEntity>(b =>
            {
                b.ToTable("HomesteadStructures");
                b.HasKey(e => e.Id);
                b.Property(e => e.StructureType).HasConversion<string>();
                b.HasIndex(e => new { e.OwnerPlayerId, e.GridX, e.GridY }).IsUnique();
                b.HasIndex(e => new { e.OwnerPlayerId, e.LinkedPlotIndex });
                b.HasOne(e => e.Homestead)
                    .WithMany(h => h.Structures)
                    .HasForeignKey(e => e.OwnerPlayerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<HomesteadStealLogEntity>(b =>
            {
                b.ToTable("HomesteadStealLogs");
                b.HasKey(e => e.Id);
                b.HasIndex(e => new { e.OwnerPlayerId, e.VisitorPlayerId, e.StolenAtUtc });
                b.Property(e => e.ItemId).IsRequired().HasMaxLength(64);
            });

            modelBuilder.Entity<TradeSessionEntity>(b =>
            {
                b.ToTable("TradeSessions");
                b.HasKey(e => e.Id);
                b.Property(e => e.Status).HasConversion<string>();
                b.Property(e => e.PlayerAOfferJson).IsRequired();
                b.Property(e => e.PlayerBOfferJson).IsRequired();
            });

            modelBuilder.Entity<EscrowContractEntity>(b =>
            {
                b.ToTable("EscrowContracts");
                b.HasKey(e => e.Id);
                b.Property(e => e.RecipeId).IsRequired().HasMaxLength(64);
                b.Property(e => e.LockedMaterialsJson).IsRequired();
                b.Property(e => e.Status).HasConversion<string>();
            });
        }
    }
}
