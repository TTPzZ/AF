using System;
using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Dtos
{
    public class CreateLobbyRequest
    {
        public string Name { get; set; } = string.Empty;
        public string RelayJoinCode { get; set; } = string.Empty;
        public string HostAddress { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 7777;
        public int MaxPlayers { get; set; } = 4;
    }

    public class LobbyMemberDto
    {
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public DateTime JoinedAtUtc { get; set; }
    }

    public class LobbyDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public Guid HostPlayerId { get; set; }
        public string RelayJoinCode { get; set; } = string.Empty;
        public string HostAddress { get; set; } = string.Empty;
        public int Port { get; set; }
        public int MaxPlayers { get; set; }
        public LobbyStatus Status { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public List<LobbyMemberDto> Members { get; set; } = new List<LobbyMemberDto>();
    }

    public class HomesteadPlotDto
    {
        public int PlotIndex { get; set; }
        public string CropId { get; set; }
        public DateTime? PlantedAtUtc { get; set; }
        public int GrowthSeconds { get; set; }
        public bool IsWatered { get; set; }
        public int StealCount { get; set; }
        public DateTime? ReadyAtUtc { get; set; }
    }

    public class HomesteadDto
    {
        public Guid OwnerPlayerId { get; set; }
        public string OwnerDisplayName { get; set; } = string.Empty;
        public bool AllowVisitorSteal { get; set; }
        public int StealQuotaPerVisitor { get; set; }
        public int StealCooldownSeconds { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public List<HomesteadPlotDto> Plots { get; set; } = new List<HomesteadPlotDto>();
    }

    public class HomesteadSettingsRequest
    {
        public bool AllowVisitorSteal { get; set; }
        public int StealQuotaPerVisitor { get; set; } = 2;
        public int StealCooldownSeconds { get; set; } = 300;
    }

    public class PlantCropRequest
    {
        public int PlotIndex { get; set; }
        public string SeedItemId { get; set; } = string.Empty;
    }

    public class PlotActionRequest
    {
        public int PlotIndex { get; set; }
    }

    public class HomesteadNotificationDto
    {
        public Guid OwnerPlayerId { get; set; }
        public Guid ActorPlayerId { get; set; }
        public string ActorDisplayName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public int PlotIndex { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public DateTime OccurredAtUtc { get; set; }
    }
}
