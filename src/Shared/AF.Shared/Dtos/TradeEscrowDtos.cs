using System;
using System.Collections.Generic;
using AF.Shared.Enums;

namespace AF.Shared.Dtos
{
    public class CreateTradeRequest
    {
        public Guid TargetPlayerId { get; set; }
    }

    public class TradeOfferItemDto
    {
        public string ItemId { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    public class TradeOfferRequest
    {
        public long GoldAmount { get; set; }
        public List<TradeOfferItemDto> Items { get; set; } = new List<TradeOfferItemDto>();
        public List<Guid> EquipmentInstanceIds { get; set; } = new List<Guid>();
    }

    public class TradeLockRequest
    {
        public bool Locked { get; set; }
    }

    public class TradeParticipantOfferDto
    {
        public Guid PlayerId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public long GoldAmount { get; set; }
        public List<TradeOfferItemDto> Items { get; set; } = new List<TradeOfferItemDto>();
        public List<Guid> EquipmentInstanceIds { get; set; } = new List<Guid>();
        public bool Locked { get; set; }
        public bool Confirmed { get; set; }
    }

    public class TradeSessionDto
    {
        public Guid Id { get; set; }
        public TradeStatus Status { get; set; }
        public TradeParticipantOfferDto PlayerA { get; set; } = new TradeParticipantOfferDto();
        public TradeParticipantOfferDto PlayerB { get; set; } = new TradeParticipantOfferDto();
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
    }

    public class CreateEscrowRequest
    {
        public string RecipeId { get; set; } = string.Empty;
        public long GoldFee { get; set; }
    }

    public class EscrowContractDto
    {
        public Guid Id { get; set; }
        public Guid ClientPlayerId { get; set; }
        public string ClientDisplayName { get; set; } = string.Empty;
        public Guid? BlacksmithPlayerId { get; set; }
        public string BlacksmithDisplayName { get; set; } = string.Empty;
        public string RecipeId { get; set; } = string.Empty;
        public long GoldFee { get; set; }
        public List<InventoryStackDto> LockedMaterials { get; set; } = new List<InventoryStackDto>();
        public EscrowStatus Status { get; set; }
        public Guid? ResultEquipmentInstanceId { get; set; }
        public EquipmentInstanceDto ResultEquipment { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? AcceptedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
    }
}
