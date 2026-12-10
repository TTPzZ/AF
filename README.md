# AF — Action RPG & Survival Sandbox Monorepo

Vertical Slice / Prototype monorepo for a Top-down / Isometric 3D **Action RPG + Survival Sandbox** combining a **Hardcore Co-op Combat Loop** with a **Chill Homestead & Player-Driven Economy**.

## Monorepo Structure

```text
AF/
├── .github/workflows/ci.yml        # GitHub Actions CI (.NET tests, Docker build, Unity checks)
├── devops/Dockerfile               # Multi-stage .NET 9.0 ASP.NET Core container image
├── docker-compose.yml              # Local PostgreSQL 16 + Redis 7 + AF.Backend stack
├── docs/ARCHITECTURE.md            # System architecture & cross-module contracts
├── AF.sln                          # .NET solution (AF.Shared, AF.Backend, AF.Backend.Tests)
├── src/
│   ├── Shared/AF.Shared/           # netstandard2.1 DTOs, Enums, GameCatalog & Deterministic Math
│   ├── Backend/AF.Backend/         # ASP.NET Core 9 REST + SignalR + EF Core (Postgres) + Redis
│   └── Client.Unity/               # Unity 6 (6000.0.41f1) URP + NGO Co-op + Input System
└── tests/
    └── AF.Backend.Tests/           # Real Postgres + Redis integration & concurrency tests
```

## Prerequisites

- **.NET SDK**: `9.0` (`9.0.202`+)
- **Docker Desktop**: Docker Engine + Docker Compose v2
- **Unity Editor**: `6000.0.41f1` (Universal Render Pipeline)
- **Git**: `2.46`+

## Quick Start

### 1. Environment Configuration (Optional)

`docker-compose.yml` ships with ready-to-run development defaults (`af_user` / `af_pass` / `af_db`, port `8080`). To customize settings locally, copy `.env.example` to `.env`:

```powershell
Copy-Item .env.example .env
```

### 2. Start Backend, PostgreSQL & Redis via Docker Compose

```powershell
docker compose up -d --build
docker compose ps
```

Verify all services (`postgres`, `redis`, `backend`) reach `healthy`, then probe readiness:

```powershell
Invoke-RestMethod http://localhost:8080/health
Invoke-RestMethod http://localhost:8080/ready
```

### 3. Build & Test Shared + Backend (.NET 9)

With PostgreSQL (`5432`) and Redis (`6379`) running (e.g. via `docker compose up -d postgres redis`):

```powershell
dotnet build AF.sln -c Release
dotnet test AF.sln -c Release --no-build
```

> Note: Building `AF.Shared` automatically updates `src/Client.Unity/Assets/_Project/Plugins/AF.Shared/AF.Shared.dll` when the Unity `Assets` directory exists.

### 4. Open & Run Unity 6 Client (`6000.0.41f1`)

1. Open `src/Client.Unity` in **Unity Hub** using editor **`6000.0.41f1`**.
2. To regenerate scenes, prefabs, URP assets, and InputActions via CLI:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.0.41f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "c:\Users\Phuc\OneDrive\Máy tính\AF\src\Client.Unity" -executeMethod AF.Client.Editor.AFProjectGenerator.GenerateAllFromCli -logFile unity_gen.log
```

3. Run Unity automated tests via CLI (`EditMode` and `PlayMode`):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.0.41f1\Editor\Unity.exe" -batchmode -nographics -projectPath "c:\Users\Phuc\OneDrive\Máy tính\AF\src\Client.Unity" -runTests -testPlatform EditMode -testResults editmode-results.xml -logFile unity_editmode.log
& "C:\Program Files\Unity\Hub\Editor\6000.0.41f1\Editor\Unity.exe" -batchmode -nographics -projectPath "c:\Users\Phuc\OneDrive\Máy tính\AF\src\Client.Unity" -runTests -testPlatform PlayMode -testResults playmode-results.xml -logFile unity_playmode.log
```

## Connecting to GitHub

This repository is initialized locally on `main` and ready to attach to a GitHub remote:

```powershell
git remote add origin https://github.com/<your-org-or-user>/<your-repo>.git
git branch -M main
git push -u origin main
```

Once pushed, GitHub Actions (`.github/workflows/ci.yml`) runs `.NET 9` build/tests against PostgreSQL + Redis, validates the `devops/Dockerfile` build, verifies the Unity 6 project layout, and runs Unity EditMode/PlayMode tests when `UNITY_LICENSE` is configured in repository secrets.
