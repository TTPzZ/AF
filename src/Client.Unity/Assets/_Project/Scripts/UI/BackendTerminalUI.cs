using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using AF.Client.Combat;
using AF.Client.Core;
using AF.Client.Homestead;
using AF.Client.Network;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AF.Client.UI
{
    public class BackendTerminalUI : MonoBehaviour, IInteractable
    {
        private enum Tab
        {
            Auth,
            Lobby,
            Homestead,
            CraftTrade,
            Escrow
        }

        [SerializeField] private bool showModalOnStart;

        private bool _isOpen;
        private Tab _activeTab = Tab.Auth;

        private string _backendUrl = "http://localhost:8080";
        private string _username = "hero1";
        private string _password = "Password123!";
        private string _displayName = "Hero One";

        private string _lobbyName = "Coop Boss Run";
        private string _visitOwnerIdInput = string.Empty;
        private string _tradeTargetIdInput = string.Empty;
        private string _tradeGoldInput = "25";
        private string _tradeItemIdInput = "crop_wheat";
        private string _tradeItemQtyInput = "1";
        private string _escrowRecipeId = "recipe_iron_blade";
        private string _escrowFeeInput = "50";
        private string _escrowContractIdInput = string.Empty;

        private SignalRWebSocketClient _signalR;
        private CoopSessionManager _coop;
        private List<LobbyDto> _lobbies = new List<LobbyDto>();
        private readonly HashSet<Guid> _selectedTradeEquipmentIds = new HashSet<Guid>();
        private Vector2 _scrollPos;

        public string InteractionPrompt => "Open Backend & Social Terminal [E / Tab]";

        public void ToggleVisible() => _isOpen = !_isOpen;
        public void SetVisible(bool visible) => _isOpen = visible;

        private void Awake()
        {
            _isOpen = showModalOnStart;
            _backendUrl = GameSessionState.Instance.BackendBaseUrl;
            _signalR = FindFirstObjectByType<SignalRWebSocketClient>() ?? gameObject.AddComponent<SignalRWebSocketClient>();
            _coop = FindFirstObjectByType<CoopSessionManager>();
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

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            {
                _isOpen = !_isOpen;
            }
        }

        public void Interact(GameObject interactor)
        {
            _isOpen = !_isOpen;
        }

        private void OnLobbyUpdated(LobbyDto dto)
        {
            if (dto == null) return;
            GameSessionState.Instance.ActiveLobby = dto;
            GameSessionState.Instance.SetStatus($"[SignalR] Lobby '{dto.Name}' updated ({dto.Members.Count}/{dto.MaxPlayers})");
        }

        private void OnHomesteadEvent(HomesteadNotificationDto note)
        {
            if (note == null) return;
            GameSessionState.Instance.SetStatus($"[SignalR] {note.ActorDisplayName} {note.Action} plot #{note.PlotIndex + 1} ({note.ItemId})");
        }

        private void OnTradeUpdated(TradeSessionDto trade)
        {
            if (trade == null) return;
            GameSessionState.Instance.ActiveTrade = trade;
            GameSessionState.Instance.SetStatus($"[SignalR] Trade {trade.Id} -> {trade.Status}");
        }

        private void OnEscrowUpdated(EscrowContractDto contract)
        {
            if (contract == null) return;
            GameSessionState.Instance.SetStatus($"[SignalR] Escrow {contract.RecipeId} -> {contract.Status}");
            _ = RefreshEscrowAsync();
        }

        private void OnGUI()
        {
            if (Application.isBatchMode) return;

            DrawHudOverlay();

            if (_isOpen)
            {
                DrawTerminalModal();
            }
        }

        private void DrawHudOverlay()
        {
            var session = GameSessionState.Instance;
            var player = FindFirstObjectByType<PlayerCombatController>();

            GUILayout.BeginArea(new Rect(12, 12, 420, 210), GUI.skin.box);
            GUILayout.Label($"AF Vertical Slice | Scene: {SceneManager.GetActiveScene().name}");
            if (player != null)
            {
                GUILayout.Label($"HP: {player.CombatModel.CurrentHp:0}/{player.CombatModel.MaxHp:0} | Stamina: {player.CombatModel.CurrentStamina:0}/{player.CombatModel.MaxStamina:0}");
            }
            GUILayout.Label($"Player: {(session.IsAuthenticated ? session.Profile.DisplayName : "Guest")} | Gold: {session.Profile?.Gold ?? 0}");
            GUILayout.Label($"Buff: {session.Profile?.ActiveBuff?.SourceItemId ?? "None"} | TripLoot stacks: {session.TripLoot.Count}");
            GUILayout.Label($"NGO: {(NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening ? (NetworkManager.Singleton.IsHost ? "Host" : "Client") : "Offline")} | SignalR: {(_signalR != null && _signalR.IsConnected ? "Connected" : "Disconnected")}");
            GUILayout.Label($"Status: {session.LastStatusMessage}");
            if (GUILayout.Button(_isOpen ? "Close Terminal [Tab]" : "Open Terminal [Tab]"))
            {
                _isOpen = !_isOpen;
            }
            GUILayout.EndArea();
        }

        private void DrawTerminalModal()
        {
            GUILayout.BeginArea(new Rect(12, 230, 560, 440), GUI.skin.window);
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(_activeTab == Tab.Auth, "Auth/Profile", GUI.skin.button)) _activeTab = Tab.Auth;
            if (GUILayout.Toggle(_activeTab == Tab.Lobby, "Lobby/NGO", GUI.skin.button)) _activeTab = Tab.Lobby;
            if (GUILayout.Toggle(_activeTab == Tab.Homestead, "Homestead", GUI.skin.button)) _activeTab = Tab.Homestead;
            if (GUILayout.Toggle(_activeTab == Tab.CraftTrade, "Cook/Trade", GUI.skin.button)) _activeTab = Tab.CraftTrade;
            if (GUILayout.Toggle(_activeTab == Tab.Escrow, "Escrow", GUI.skin.button)) _activeTab = Tab.Escrow;
            GUILayout.EndHorizontal();

            _scrollPos = GUILayout.BeginScrollView(_scrollPos);
            switch (_activeTab)
            {
                case Tab.Auth: DrawAuthTab(); break;
                case Tab.Lobby: DrawLobbyTab(); break;
                case Tab.Homestead: DrawHomesteadTab(); break;
                case Tab.CraftTrade: DrawCraftTradeTab(); break;
                case Tab.Escrow: DrawEscrowTab(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawAuthTab()
        {
            GUILayout.Label("Backend URL:");
            _backendUrl = GUILayout.TextField(_backendUrl);
            GameSessionState.Instance.BackendBaseUrl = _backendUrl;

            GUILayout.Label("Username / Password / DisplayName:");
            _username = GUILayout.TextField(_username);
            _password = GUILayout.TextField(_password);
            _displayName = GUILayout.TextField(_displayName);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Register")) _ = RegisterAsync();
            if (GUILayout.Button("Login")) _ = LoginAsync();
            if (GUILayout.Button("Refresh Profile")) _ = RefreshProfileAsync();
            GUILayout.EndHorizontal();

            var profile = GameSessionState.Instance.Profile;
            if (profile != null && profile.Id != Guid.Empty)
            {
                GUILayout.Label($"PlayerId: {profile.Id}");
                var sb = new StringBuilder("Professions: ");
                foreach (var p in profile.Professions)
                {
                    sb.Append($"{p.Profession} L{p.Level}({p.Xp}xp) ");
                }
                GUILayout.Label(sb.ToString());
                var invSb = new StringBuilder("Inventory: ");
                foreach (var item in profile.Inventory)
                {
                    invSb.Append($"{item.ItemId}x{item.Quantity} ");
                }
                GUILayout.Label(invSb.ToString());
                GUILayout.Label($"Equipment ({profile.Equipment.Count}):");
                foreach (var eq in profile.Equipment)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{eq.ItemId} [{eq.QualityTier}] ATK+{eq.AttackBonus} DEF+{eq.DefenseBonus} Dur {eq.Durability}/{eq.MaxDurability} by {eq.CrafterName} {(eq.IsEquipped ? "[Equipped]" : "")}");
                    if (!eq.IsEquipped && GUILayout.Button("Equip", GUILayout.Width(70)))
                    {
                        _ = EquipEquipmentAsync(eq.Id);
                    }
                    GUILayout.EndHorizontal();
                }
            }
        }

        private void DrawLobbyTab()
        {
            GUILayout.Label("Lobby Name:");
            _lobbyName = GUILayout.TextField(_lobbyName);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Create Lobby & Host NGO")) _ = CreateLobbyAndHostAsync();
            if (GUILayout.Button("List Lobbies")) _ = ListLobbiesAsync();
            if (GUILayout.Button("Start Local Host")) _ = StartLocalHostAsync();
            if (GUILayout.Button("Shutdown NGO")) _coop?.ShutdownCoop();
            GUILayout.EndHorizontal();

            foreach (var l in _lobbies)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{l.Name} ({l.Members.Count}/{l.MaxPlayers}) [{l.HostAddress}:{l.Port}]");
                if (GUILayout.Button("Join")) _ = JoinLobbyAndClientAsync(l);
                GUILayout.EndHorizontal();
            }
        }

        private void DrawHomesteadTab()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Load My Homestead")) _ = LoadMyHomesteadAsync();
            if (GUILayout.Button("Enable Stealing")) _ = UpdateStealSettingsAsync(true);
            if (GUILayout.Button("Disable Stealing")) _ = UpdateStealSettingsAsync(false);
            GUILayout.EndHorizontal();

            var myH = GameSessionState.Instance.MyHomestead;
            if (myH != null)
            {
                GUILayout.Label($"My Homestead (AllowVisitorSteal={myH.AllowVisitorSteal}):");
                for (int i = 0; i < myH.Plots.Count; i++)
                {
                    var p = myH.Plots[i];
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"Plot {p.PlotIndex}: {(string.IsNullOrEmpty(p.CropId) ? "Empty" : p.CropId)} Watered={p.IsWatered}");
                    if (GUILayout.Button("Plant Wheat")) _ = PlantAsync(p.PlotIndex, "seed_wheat");
                    if (GUILayout.Button("Water")) _ = WaterAsync(p.PlotIndex);
                    if (GUILayout.Button("Harvest")) _ = HarvestAsync(p.PlotIndex);
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(8);
            GUILayout.Label("Visit / Steal Owner PlayerId:");
            _visitOwnerIdInput = GUILayout.TextField(_visitOwnerIdInput);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Visit Homestead")) _ = VisitHomesteadAsync();
            if (GUILayout.Button("Help Water Plot 0")) _ = HelpWaterVisitedAsync(0);
            if (GUILayout.Button("Steal Plot 0")) _ = StealVisitedAsync(0);
            GUILayout.EndHorizontal();
        }

        private void DrawCraftTradeTab()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Cook Hearty Stew")) _ = CookRecipeAsync("recipe_hearty_stew");
            if (GUILayout.Button("Cook Iron Tonic")) _ = CookRecipeAsync("recipe_iron_tonic");
            if (GUILayout.Button("Go Boss Arena"))
            {
                var nm = NetworkManager.Singleton;
                if (nm != null && nm.IsListening)
                {
                    if (nm.IsServer) nm.SceneManager.LoadScene(AFSceneNames.BossArenaScene, LoadSceneMode.Single);
                    else GameSessionState.Instance.SetStatus("Only the Co-op Host can trigger networked scene transitions.");
                }
                else
                {
                    SceneManager.LoadScene(AFSceneNames.BossArenaScene);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("2-Step Lock Trade (Target PlayerId):");
            _tradeTargetIdInput = GUILayout.TextField(_tradeTargetIdInput);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Gold:");
            _tradeGoldInput = GUILayout.TextField(_tradeGoldInput);
            GUILayout.Label("ItemId:");
            _tradeItemIdInput = GUILayout.TextField(_tradeItemIdInput);
            GUILayout.Label("Qty:");
            _tradeItemQtyInput = GUILayout.TextField(_tradeItemQtyInput);
            GUILayout.EndHorizontal();

            var equipList = GameSessionState.Instance.Profile?.Equipment;
            if (equipList != null && equipList.Count > 0)
            {
                GUILayout.Label("Attach Unequipped Gear to Trade Offer:");
                foreach (var eq in equipList)
                {
                    if (eq.IsEquipped) continue;
                    bool selected = _selectedTradeEquipmentIds.Contains(eq.Id);
                    bool next = GUILayout.Toggle(selected, $"{eq.ItemId} [{eq.QualityTier}] by {eq.CrafterName}");
                    if (next != selected)
                    {
                        if (next) _selectedTradeEquipmentIds.Add(eq.Id);
                        else _selectedTradeEquipmentIds.Remove(eq.Id);
                    }
                }
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Create Trade")) _ = CreateTradeAsync();
            if (GUILayout.Button("Offer")) _ = UpdateTradeOfferAsync();
            if (GUILayout.Button("Lock")) _ = LockTradeAsync(true);
            if (GUILayout.Button("Unlock")) _ = LockTradeAsync(false);
            if (GUILayout.Button("Confirm")) _ = ConfirmTradeAsync();
            if (GUILayout.Button("Cancel")) _ = CancelTradeAsync();
            GUILayout.EndHorizontal();

            if (GameSessionState.Instance.ActiveTrade != null)
            {
                var t = GameSessionState.Instance.ActiveTrade;
                GUILayout.Label($"Trade {t.Id}: {t.Status} | A Locked={t.PlayerA.Locked} Confirmed={t.PlayerA.Confirmed} | B Locked={t.PlayerB.Locked} Confirmed={t.PlayerB.Confirmed}");
            }
        }

        private void DrawEscrowTab()
        {
            GUILayout.Label("Create Crafting Escrow (RecipeId & GoldFee):");
            GUILayout.BeginHorizontal();
            _escrowRecipeId = GUILayout.TextField(_escrowRecipeId);
            _escrowFeeInput = GUILayout.TextField(_escrowFeeInput);
            if (GUILayout.Button("Create Escrow")) _ = CreateEscrowAsync();
            if (GUILayout.Button("Refresh List")) _ = RefreshEscrowAsync();
            GUILayout.EndHorizontal();

            foreach (var c in GameSessionState.Instance.EscrowContracts)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{c.RecipeId} Fee:{c.GoldFee} [{c.Status}]");
                if (c.Status == EscrowStatus.Open && GUILayout.Button("Accept")) _ = AcceptEscrowAsync(c.Id);
                if (c.Status == EscrowStatus.InProgress && GUILayout.Button("Complete")) _ = CompleteEscrowAsync(c.Id);
                if ((c.Status == EscrowStatus.Open || c.Status == EscrowStatus.InProgress) && GUILayout.Button("Cancel")) _ = CancelEscrowAsync(c.Id);
                GUILayout.EndHorizontal();
            }
        }

        private BackendRestClient CreateClient()
        {
            var c = new BackendRestClient(GameSessionState.Instance.BackendBaseUrl);
            c.SetAuthToken(GameSessionState.Instance.JwtToken);
            return c;
        }

        private async Task RegisterAsync()
        {
            var res = await CreateClient().RegisterAsync(_username, _password, _displayName);
            if (res.Success)
            {
                GameSessionState.Instance.SetAuth(res.Data);
                await _signalR.ConnectAsync(GameSessionState.Instance.BackendBaseUrl, res.Data.Token);
                await LoadMyHomesteadAsync();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Register failed");
            }
        }

        private async Task LoginAsync()
        {
            var res = await CreateClient().LoginAsync(_username, _password);
            if (res.Success)
            {
                GameSessionState.Instance.SetAuth(res.Data);
                await _signalR.ConnectAsync(GameSessionState.Instance.BackendBaseUrl, res.Data.Token);
                await LoadMyHomesteadAsync();
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Login failed");
            }
        }

        private async Task RefreshProfileAsync()
        {
            var res = await CreateClient().GetMyProfileAsync();
            if (res.Success) GameSessionState.Instance.SetProfile(res.Data);
        }

        private async Task EquipEquipmentAsync(Guid equipmentInstanceId)
        {
            var res = await CreateClient().EquipAsync(equipmentInstanceId);
            if (res.Success)
            {
                GameSessionState.Instance.SetProfile(res.Data);
                GameSessionState.Instance.SetStatus("Equipped gear!");
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Equip failed");
            }
        }

        private async Task StartLocalHostAsync()
        {
            if (_coop != null)
            {
                bool ok = await _coop.StartHostCoopAsync();
                GameSessionState.Instance.SetStatus(ok ? $"NGO Host started ({_coop.ActiveTransportMode})" : "NGO Host failed");
            }
        }

        private async Task CreateLobbyAndHostAsync()
        {
            string joinCode = string.Empty;
            if (_coop != null)
            {
                await _coop.StartHostCoopAsync();
                joinCode = _coop.ActiveJoinCode;
            }

            var res = await CreateClient().CreateLobbyAsync(new CreateLobbyRequest
            {
                Name = _lobbyName,
                RelayJoinCode = joinCode,
                HostAddress = "127.0.0.1",
                Port = 7777,
                MaxPlayers = 4
            });
            if (res.Success)
            {
                GameSessionState.Instance.ActiveLobby = res.Data;
                if (_signalR.IsConnected) await _signalR.JoinLobbyGroupAsync(res.Data.Id.ToString());
                GameSessionState.Instance.SetStatus($"Created lobby '{res.Data.Name}'");
                await ListLobbiesAsync();
            }
        }

        private async Task ListLobbiesAsync()
        {
            var res = await CreateClient().ListLobbiesAsync();
            if (res.Success && res.Data != null) _lobbies = res.Data;
        }

        private async Task JoinLobbyAndClientAsync(LobbyDto lobby)
        {
            var res = await CreateClient().JoinLobbyAsync(lobby.Id);
            if (res.Success)
            {
                GameSessionState.Instance.ActiveLobby = res.Data;
                if (_signalR.IsConnected) await _signalR.JoinLobbyGroupAsync(res.Data.Id.ToString());
                if (_coop != null) await _coop.StartClientCoopAsync(res.Data.HostAddress, (ushort)res.Data.Port, res.Data.RelayJoinCode);
            }
        }

        private async Task LoadMyHomesteadAsync()
        {
            var res = await CreateClient().GetMyHomesteadAsync();
            if (res.Success) GameSessionState.Instance.MyHomestead = res.Data;
        }

        private async Task UpdateStealSettingsAsync(bool allow)
        {
            var res = await CreateClient().UpdateHomesteadSettingsAsync(new HomesteadSettingsRequest { AllowVisitorSteal = allow });
            if (res.Success) GameSessionState.Instance.MyHomestead = res.Data;
        }

        private async Task PlantAsync(int plotIndex, string seedId)
        {
            var res = await CreateClient().PlantCropAsync(plotIndex, seedId);
            if (res.Success) GameSessionState.Instance.MyHomestead = res.Data;
        }

        private async Task WaterAsync(int plotIndex)
        {
            var res = await CreateClient().WaterPlotAsync(plotIndex);
            if (res.Success) GameSessionState.Instance.MyHomestead = res.Data;
        }

        private async Task HarvestAsync(int plotIndex)
        {
            var res = await CreateClient().HarvestPlotAsync(plotIndex);
            if (res.Success)
            {
                GameSessionState.Instance.MyHomestead = res.Data;
                await RefreshProfileAsync();
            }
        }

        private async Task VisitHomesteadAsync()
        {
            if (!Guid.TryParse(_visitOwnerIdInput, out var ownerId)) return;
            var res = await CreateClient().GetHomesteadAsync(ownerId);
            if (res.Success)
            {
                GameSessionState.Instance.VisitedHomestead = res.Data;
                GameSessionState.Instance.SetStatus($"Visiting {res.Data.OwnerDisplayName} (Steal={res.Data.AllowVisitorSteal})");
            }
        }

        private async Task HelpWaterVisitedAsync(int plotIndex)
        {
            if (!Guid.TryParse(_visitOwnerIdInput, out var ownerId)) return;
            var res = await CreateClient().HelpWaterAsync(ownerId, plotIndex);
            if (res.Success) GameSessionState.Instance.VisitedHomestead = res.Data;
        }

        private async Task StealVisitedAsync(int plotIndex)
        {
            if (!Guid.TryParse(_visitOwnerIdInput, out var ownerId)) return;
            var res = await CreateClient().StealFromHomesteadAsync(ownerId, plotIndex);
            if (res.Success)
            {
                GameSessionState.Instance.VisitedHomestead = res.Data;
                await RefreshProfileAsync();
                GameSessionState.Instance.SetStatus("Stole 1 seed!");
            }
            else
            {
                GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Steal rejected");
            }
        }

        private async Task CookRecipeAsync(string recipeId)
        {
            var res = await CreateClient().CookAsync(recipeId);
            if (res.Success) GameSessionState.Instance.UpdateBuffAndInventory(res.Data);
            else GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Cook failed");
        }

        private async Task CreateTradeAsync()
        {
            if (!Guid.TryParse(_tradeTargetIdInput, out var targetId)) return;
            var res = await CreateClient().CreateTradeAsync(targetId);
            if (res.Success) GameSessionState.Instance.ActiveTrade = res.Data;
        }

        private async Task UpdateTradeOfferAsync()
        {
            var trade = GameSessionState.Instance.ActiveTrade;
            if (trade == null) return;
            long.TryParse(_tradeGoldInput, out long gold);
            int.TryParse(_tradeItemQtyInput, out int qty);
            var req = new TradeOfferRequest { GoldAmount = gold };
            if (!string.IsNullOrWhiteSpace(_tradeItemIdInput) && qty > 0)
            {
                req.Items.Add(new TradeOfferItemDto { ItemId = _tradeItemIdInput.Trim(), Quantity = qty });
            }
            foreach (var eqId in _selectedTradeEquipmentIds)
            {
                req.EquipmentInstanceIds.Add(eqId);
            }
            var res = await CreateClient().UpdateTradeOfferAsync(trade.Id, req);
            if (res.Success) GameSessionState.Instance.ActiveTrade = res.Data;
        }

        private async Task LockTradeAsync(bool locked)
        {
            var trade = GameSessionState.Instance.ActiveTrade;
            if (trade == null) return;
            var res = await CreateClient().LockTradeAsync(trade.Id, locked);
            if (res.Success) GameSessionState.Instance.ActiveTrade = res.Data;
        }

        private async Task ConfirmTradeAsync()
        {
            var trade = GameSessionState.Instance.ActiveTrade;
            if (trade == null) return;
            var res = await CreateClient().ConfirmTradeAsync(trade.Id);
            if (res.Success) GameSessionState.Instance.ActiveTrade = res.Data;
        }

        private async Task CancelTradeAsync()
        {
            var trade = GameSessionState.Instance.ActiveTrade;
            if (trade == null) return;
            var res = await CreateClient().CancelTradeAsync(trade.Id);
            if (res.Success) GameSessionState.Instance.ActiveTrade = res.Data;
        }

        private async Task CreateEscrowAsync()
        {
            long.TryParse(_escrowFeeInput, out long fee);
            var res = await CreateClient().CreateEscrowAsync(_escrowRecipeId, fee);
            if (res.Success) await RefreshEscrowAsync();
            else GameSessionState.Instance.SetStatus(res.Error?.Message ?? "Escrow create failed");
        }

        private async Task RefreshEscrowAsync()
        {
            var res = await CreateClient().ListEscrowAsync();
            if (res.Success && res.Data != null)
            {
                GameSessionState.Instance.EscrowContracts.Clear();
                GameSessionState.Instance.EscrowContracts.AddRange(res.Data);
            }
        }

        private async Task AcceptEscrowAsync(Guid id)
        {
            var res = await CreateClient().AcceptEscrowAsync(id);
            if (res.Success) await RefreshEscrowAsync();
        }

        private async Task CompleteEscrowAsync(Guid id)
        {
            var res = await CreateClient().CompleteEscrowAsync(id);
            if (res.Success) await RefreshEscrowAsync();
        }

        private async Task CancelEscrowAsync(Guid id)
        {
            var res = await CreateClient().CancelEscrowAsync(id);
            if (res.Success) await RefreshEscrowAsync();
        }
    }
}
