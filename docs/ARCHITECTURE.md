# AF Monorepo Architecture

## 1. High-Level System Diagram

```text
+-----------------------------------------------------------------------------------+
|                        Unity 6 Client (6000.0.41f1, URP)                          |
|  - Top-down / Isometric 3D (HomesteadScene <-> BossArenaScene)                    |
|  - Unity Netcode for GameObjects (Host-Client, max 4 players, DirectIP / Relay)   |
|  - Input System (WASD + Mouse Aim/Attack/Parry, Gamepad bindings)                 |
|  - Hardcore Combat (Dodge i-frames, Parry stagger, Telegraph, Softcore penalty)   |
|  - Chill Homestead (Farming, Cooking, Fishing, Mining, Trade/Escrow Terminal)     |
|                                                                                   |
|  [BackendRestClient (UnityWebRequest)]   [SignalRWebSocketClient (0x1E WS)]       |
+-------------------+-----------------------------------+---------------------------+
                    | HTTPS / REST (JSON)               | WebSocket /hubs/game
                    | + AF.Shared.dll (netstandard2.1)  | (CamelCase + StringEnum + UTC)
                    v                                   v
+-----------------------------------------------------------------------------------+
|                     AF.Backend (ASP.NET Core 9, port 8080)                        |
|  - JWT Auth (HS256, Bearer + ?access_token= for SignalR)                          |
|  - Controllers: Auth, Players, Lobbies, Homestead, Trades, Escrow                 |
|  - SignalR Hub: /hubs/game (LobbyUpdated, HomesteadEvent, TradeUpdated, Escrow)   |
|  - Concurrency: PostgreSQL Transactions + SELECT ... FOR UPDATE (asc Guid order)  |
+-------------------+-----------------------------------+---------------------------+
                    | EF Core / Npgsql                  | StackExchange.Redis
                    v                                   v
         +---------------------+             +---------------------+
         |  PostgreSQL 16      |             |  Redis 7            |
         |  - Players, Gear    |             |  - Homestead cache  |
         |  - Professions      |             |  - Steal rate/TTL   |
         |  - Homestead Plots  |             |  - Lobby metadata   |
         |  - Trades & Escrow  |             +---------------------+
         +---------------------+
```

## 2. Shared Contract Strategy (`AF.Shared`)

- **Target Framework**: `netstandard2.1` (`LangVersion 9.0`, zero NuGet dependencies) so a single compiled assembly runs identically on `.NET 9.0` (`AF.Backend`) and **Unity 6 (`Mono` / `IL2CPP`)**.
- **MSBuild Deterministic Copy**: Building `AF.Shared.csproj` copies `AF.Shared.dll` directly into `src/Client.Unity/Assets/_Project/Plugins/AF.Shared/AF.Shared.dll` (which is tracked alongside `AF.Shared.dll.meta` so fresh clones open cleanly in Unity CLI).
- **Cross-Serializer Parity (`System.Text.Json` <-> `Newtonsoft.Json`)**:
  - All DTOs are plain `public class` types with parameterless constructors, auto-properties, and `List<T>` collections (no `Dictionary<,>`, `record`, or `init` setters).
  - Canonical wire format: `camelCase` property names, string-encoded enum names, and ISO-8601 UTC timestamps (`DateTimeKind.Utc`).
- **Deterministic Game Logic**: `GameCatalog`, `ProfessionMath`, `CraftingMath`, and `CombatMath` live in `AF.Shared` so damage/stamina/durability, crafting quality tiers, and profession XP curves match 100% between client prediction/UI and server authority.

## 3. Backend Authority, Concurrency & Real-Time Sync (`AF.Backend`)

- **Multi-Profession Cross-Linking**:
  - Six independent professions (`Farming`, `Fishing`, `Mining`, `Blacksmithing`, `CookingAlchemy`, `Warrior`) with per-profession XP and level progression.
  - Cross-profession material graph: Farming crops + Fishing catches feed `CookingAlchemy` combat buff meals; Mining ores + Farming fiber + Warrior/Boss drops feed `Blacksmithing` weapon/armor crafting.
- **Offline-Capable Homesteads (PostgreSQL + Redis)**:
  - Owners persist 6 plots (`HomesteadPlots`) and privacy/steal settings (`AllowVisitorSteal`, `StealQuotaPerVisitor`, `StealCooldownSeconds`).
  - Redis caches `homestead:{ownerPlayerId}` for fast reads even when the owner is offline, and enforces per-visitor steal rate limits alongside durable `HomesteadStealLogs`.
  - Visitors can help water crops (`2x` growth speed) or steal `1` matching `seed_*` item when `AllowVisitorSteal == true` (rejected with `403 Forbidden` when disabled).
- **PostgreSQL `FOR UPDATE` Transactional Integrity**:
  - **2-Step Lock Trade**: Changing any offer resets both players' `Locked` and `Confirmed` flags. Confirming locks `TradeSession` and both `Players`/inventories/equipment rows via `SELECT ... FOR UPDATE` in **ascending `Guid` order** to prevent deadlocks, re-validates asset ownership inside the transaction, and atomically swaps items/gold (unequipping transferred gear).
  - **Atomic Crafting Escrow**: Client locks required materials + gold fee into an `EscrowContract` (`Open`). A Blacksmith accepts (`InProgress`), crafts on `/complete` where the server computes `QualityTier` and stat bonuses from the Blacksmith's `Blacksmithing` level, stamps `CrafterPlayerId` and `CrafterName` onto the `EquipmentInstance`, transfers ownership to the Client, and pays the gold fee to the Blacksmith atomically. Cancelling refunds all locked materials and gold fee safely.
- **SignalR `/hubs/game`**:
  - Authenticated via JWT (`?access_token=`). Pushes `LobbyUpdated`, `HomesteadEvent`, `TradeUpdated`, and `EscrowUpdated` to connected player/lobby groups.

## 4. Unity 6 Client Architecture (`src/Client.Unity`)

- **Rendering & Scenes**: URP (`17.0.4`) top-down/isometric 3D camera using clean primitive 3D placeholder meshes/materials generated deterministically by `AFProjectGenerator`.
  - `HomesteadScene`: Base plots, Cooking Station, Fishing Spot, Backend Terminal, and Teleport Portal to the Boss Arena.
  - `BossArenaScene`: Mining Ore Nodes, Boss arena with telegraph rings, Player/Boss spawns, and Return Portal.
- **Co-op Networking (NGO + Transport Abstraction)**:
  - `CoopSessionManager` wraps `NetworkManager` + `UnityTransport` via `INetworkTransportAdapter`. Uses `DirectIp` (`127.0.0.1:7777`) by default for zero-config local/CI execution and switches to `UnityRelay` when UGS Relay is configured.
  - `ConnectionApprovalCallback` enforces a strict **max 4 players** cap (`EvaluateConnectionApproval`).
- **Input & Dual Gameplay Loops**:
  - `PlayerControls.inputactions` binds `WASD` + Mouse (`Move`, `Aim`, `Attack`, `Parry`, `Dodge`, `Interact`) with full Gamepad fallback bindings.
  - **Hardcore Combat**: Pure C# state machines (`CombatStateModel`, `BossStateModel`) manage stamina costs/regen, dodge i-frames, parry window stagger/reflection, and boss `Telegraph -> Attack -> Recover` phases.
  - **Softcore Survival Penalty**: Death clears active food buffs, drops unextracted expedition `TripLoot` into a recoverable `DeathLootBag`, reduces equipped gear durability (syncing `/api/players/me/death-penalty`), and **never permanently deletes crafted gear** (0-durability gear stays equipped at reduced effectiveness).

## 5. DevOps & CI/CD

- **Containerization (`devops/Dockerfile` + `docker-compose.yml`)**: Multi-stage `.NET 9.0` SDK/ASP.NET build with `curl` healthchecks and `depends_on: condition: service_healthy` across `postgres:16-alpine`, `redis:7-alpine`, and `backend`.
- **GitHub Actions (`.github/workflows/ci.yml`)**:
  - `backend-and-shared`: Spins up Postgres 16 + Redis 7 service containers and runs `dotnet restore`, `dotnet build -c Release`, and `dotnet test -c Release`.
  - `docker-build`: Verifies `devops/Dockerfile` builds cleanly.
  - `unity-checks`: Validates Unity 6 project files, `.asmdef` layout, and `AF.Shared.dll` + `.meta` presence; executes `game-ci/unity-test-runner@v4` when `secrets.UNITY_LICENSE` is present.
