using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Shared.Dtos;
using UnityEngine;

namespace AF.Client.UI
{
    public class BackendTerminalUI : MonoBehaviour, IInteractable
    {
        [SerializeField] private bool showModalOnStart;

        private SignalRWebSocketClient _signalR;

        public string InteractionPrompt => LocalizationManager.Get("prompt.terminal");

        public static GameObject EnsureUiBootstrapped()
        {
            if (RpgMenuController.Instance != null)
            {
                return RpgMenuController.Instance.gameObject;
            }

            var existing = FindFirstObjectByType<RpgMenuController>();
            if (existing != null)
            {
                return existing.gameObject;
            }

            return AFUiTheme.BuildUIRoot();
        }

        public void ToggleVisible()
        {
            EnsureUiBootstrapped();
            RpgMenuController.Instance?.Toggle();
        }

        public void SetVisible(bool visible)
        {
            EnsureUiBootstrapped();
            RpgMenuController.Instance?.SetOpen(visible);
        }

        private void Awake()
        {
            _signalR = FindFirstObjectByType<SignalRWebSocketClient>() ?? gameObject.AddComponent<SignalRWebSocketClient>();
        }

        private void Start()
        {
            EnsureUiBootstrapped();
            if (showModalOnStart)
            {
                SetVisible(true);
            }
        }

        private void OnEnable()
        {
            if (_signalR != null)
            {
                _signalR.LobbyUpdated += OnLobbyUpdated;
                _signalR.HomesteadEvent += OnHomesteadEvent;
                _signalR.TradeUpdated += OnTradeUpdated;
                _signalR.EscrowUpdated += OnEscrowUpdated;
            }
        }

        private void OnDisable()
        {
            if (_signalR != null)
            {
                _signalR.LobbyUpdated -= OnLobbyUpdated;
                _signalR.HomesteadEvent -= OnHomesteadEvent;
                _signalR.TradeUpdated -= OnTradeUpdated;
                _signalR.EscrowUpdated -= OnEscrowUpdated;
            }
        }

        public void Interact(GameObject interactor)
        {
            ToggleVisible();
        }

        private void OnLobbyUpdated(LobbyDto dto)
        {
            if (dto == null) return;
            GameSessionState.Instance.ActiveLobby = dto;
            string msg = $"[SignalR] Lobby '{dto.Name}' ({dto.Members.Count}/{dto.MaxPlayers})";
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
            if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen && RpgMenuController.Instance.ActiveTab == RpgTab.LobbyHomestead)
            {
                RpgMenuController.Instance.RefreshActiveTab();
            }
        }

        private void OnHomesteadEvent(HomesteadNotificationDto note)
        {
            if (note == null) return;
            string msg = $"[SignalR] {note.ActorDisplayName} {note.Action} #{note.PlotIndex + 1} ({note.ItemId})";
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
        }

        private void OnTradeUpdated(TradeSessionDto trade)
        {
            if (trade == null) return;
            GameSessionState.Instance.ActiveTrade = trade;
            string msg = $"[SignalR] Trade {trade.Id} -> {trade.Status}";
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
            if (RpgMenuController.Instance != null && RpgMenuController.Instance.IsOpen && RpgMenuController.Instance.ActiveTab == RpgTab.Trade)
            {
                RpgMenuController.Instance.RefreshActiveTab();
            }
        }

        private void OnEscrowUpdated(EscrowContractDto contract)
        {
            if (contract == null) return;
            string msg = $"[SignalR] Escrow {LocalizationManager.GetRecipeName(contract.RecipeId)} -> {contract.Status}";
            GameSessionState.Instance.SetStatus(msg);
            GameSessionState.Instance.PushToast(msg);
            if (RpgMenuController.Instance != null)
            {
                _ = RpgMenuController.Instance.RefreshEscrowAsync();
            }
        }
    }
}
