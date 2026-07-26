# CivicReel AI One-Command Docker Compose Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Run MySQL, the ASP.NET Core backend, and the React/Vite frontend with `docker compose up --build` on Windows or Linux.

**Architecture:** Docker Compose orchestrates three services and two persistent named volumes. MySQL must become healthy before the backend starts; the backend optionally applies EF Core migrations at startup when enabled by container configuration; the Vite service exposes the existing browser UI and calls the host-published backend URL.

**Tech Stack:** Docker Compose, MySQL 8.4, .NET 10, ASP.NET Core, Entity Framework Core, Node.js 24, React 19, Vite 8.

## Global Constraints

- Preserve the existing CivicReel AI business scope and API behavior.
- The only supported start command is `docker compose up --build`.
- Do not put MySQL credentials or the OpenRouter API key in Dockerfiles, images, committed configuration, or logs.
- Keep `.env` local and commit only placeholder values in `.env.example`.
- Preserve database and uploaded PDFs in separate named Docker volumes.
- Continue exposing frontend on port 5173 and backend on port 5289.
- Do not add production hosting, HTTPS termination, authentication, OCR, or media-generation services.

---

## File Map

- `backend/CivicReel.API/Program.cs`: optionally applies existing EF Core migrations before serving requests.
- `backend/CivicReel.API/Dockerfile`: builds and runs the .NET 10 API image.
- `backend/.dockerignore`: excludes backend build output and uploaded files from the build context.
- `frontend/Dockerfile`: installs locked dependencies and starts Vite for container access.
- `frontend/.dockerignore`: excludes local dependencies and build output.
- `docker-compose.yml`: defines MySQL, backend, frontend, health/dependency ordering, ports, environment variables, and volumes.
- `.env.example`: documents required local Compose variables using placeholders.
- `.gitignore`: excludes local container configuration, logs, and uploaded/runtime files.
- `README.md`: documents the one-command startup and shutdown flow.

### Task 1: Container-safe database initialization and backend image

**Files:**
- Modify: `backend/CivicReel.API/Program.cs`
- Create: `backend/CivicReel.API/Dockerfile`
- Create: `backend/.dockerignore`

**Interfaces:**
- Consumes: `ConnectionStrings__CivicReelDb` and `Database__ApplyMigrationsOnStartup` from ASP.NET Core configuration.
- Produces: backend image listening on `http://0.0.0.0:5289`; migrated schema when startup migration is enabled.

- [ ] **Step 1: Record the failing container/configuration checks**

Run:

```powershell
docker compose config --services
Test-Path backend/CivicReel.API/Dockerfile
```

Expected before implementation: services output contains only `mysql`, and `Test-Path` returns `False`.

- [ ] **Step 2: Add opt-in migration startup**

After `var app = builder.Build();`, add:

```csharp
if (builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<CivicReelDbContext>();
    await dbContext.Database.MigrateAsync();
}
```

This remains disabled for the existing direct local run and tests because the setting is absent by default. Docker Compose will enable it.

- [ ] **Step 3: Add the backend multi-stage Dockerfile**

Create `backend/CivicReel.API/Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CivicReel.API/CivicReel.API.csproj CivicReel.API/
RUN dotnet restore CivicReel.API/CivicReel.API.csproj
COPY CivicReel.API/ CivicReel.API/
RUN dotnet publish CivicReel.API/CivicReel.API.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5289
ENTRYPOINT ["dotnet", "CivicReel.API.dll"]
```

- [ ] **Step 4: Exclude backend-only local artifacts**

Create `backend/.dockerignore`:

```text
**/bin/
**/obj/
**/TestResults/
CivicReel.API/storage/
```

- [ ] **Step 5: Verify backend tests and image build**

Run:

```powershell
dotnet test backend/CivicReel.API.Tests/CivicReel.API.Tests.csproj
docker build --file backend/CivicReel.API/Dockerfile --tag civicreel-backend-test backend
```

Expected: all backend tests pass and the backend image builds successfully.

- [ ] **Step 6: Commit when a valid Git repository is available**

```powershell
git add backend/CivicReel.API/Program.cs backend/CivicReel.API/Dockerfile backend/.dockerignore
git commit -m "feat: containerize CivicReel backend"
```

If the workspace is not a valid Git repository, report that and continue without initializing Git.

### Task 2: Frontend development container

**Files:**
- Create: `frontend/Dockerfile`
- Create: `frontend/.dockerignore`

**Interfaces:**
- Consumes: `VITE_API_BASE_URL`, defaulted by Compose to `http://localhost:5289`.
- Produces: Vite server listening on `0.0.0.0:5173`.

- [ ] **Step 1: Record the failing frontend image check**

Run:

```powershell
Test-Path frontend/Dockerfile
```

Expected before implementation: `False`.

- [ ] **Step 2: Add the Node.js 24 Dockerfile**

Create `frontend/Dockerfile`:

```dockerfile
FROM node:24-alpine
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
EXPOSE 5173
CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0", "--port", "5173"]
```

- [ ] **Step 3: Exclude frontend-only local artifacts**

Create `frontend/.dockerignore`:

```text
node_modules/
dist/
.env
*.log
```

- [ ] **Step 4: Verify frontend tests and image build**

Run:

```powershell
Set-Location frontend
npm test
npm run lint
npm run build
Set-Location ..
docker build --file frontend/Dockerfile --tag civicreel-frontend-test frontend
```

Expected: tests, lint, build, and image build all succeed.

- [ ] **Step 5: Commit when a valid Git repository is available**

```powershell
git add frontend/Dockerfile frontend/.dockerignore
git commit -m "feat: containerize CivicReel frontend"
```

If the workspace is not a valid Git repository, report that and continue without initializing Git.

### Task 3: Compose orchestration, safe configuration, and user documentation

**Files:**
- Modify: `docker-compose.yml`
- Modify: `.env.example`
- Modify: `.gitignore`
- Create: `README.md`

**Interfaces:**
- Consumes: `MYSQL_USER`, `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD`, and `OPENROUTER_API_KEY` from root `.env`.
- Produces: `mysql`, `backend`, and `frontend` Compose services; `civicreel_mysql_data` and `civicreel_documents` named volumes.

- [ ] **Step 1: Expand the placeholder environment file**

Set `.env.example` to:

```dotenv
MYSQL_USER=civicreel
MYSQL_PASSWORD=replace_with_local_password
MYSQL_ROOT_PASSWORD=replace_with_local_root_password
OPENROUTER_API_KEY=replace_with_openrouter_api_key
```

- [ ] **Step 2: Define all three Compose services**

Update `docker-compose.yml` so:

- `mysql` retains `mysql:8.4`, port 3306, its health check, and `civicreel_mysql_data`.
- `backend` builds from context `./backend` using `CivicReel.API/Dockerfile`.
- `backend` publishes `5289:5289`, uses `ASPNETCORE_URLS=http://+:5289`, enables `Database__ApplyMigrationsOnStartup=true`, maps `OpenRouter__ApiKey`, builds the MySQL connection string with host `mysql`, mounts `civicreel_documents:/app/storage/documents`, and depends on healthy MySQL.
- `frontend` builds from `./frontend`, publishes `5173:5173`, sets `VITE_API_BASE_URL=http://localhost:5289`, and depends on the backend service.

The exact backend environment block is:

```yaml
environment:
  ASPNETCORE_ENVIRONMENT: Development
  ASPNETCORE_URLS: http://+:5289
  Database__ApplyMigrationsOnStartup: "true"
  DocumentUpload__StoragePath: /app/storage/documents
  OpenRouter__ApiKey: ${OPENROUTER_API_KEY}
  ConnectionStrings__CivicReelDb: Server=mysql;Port=3306;Database=civicreel_ai;User=${MYSQL_USER};Password=${MYSQL_PASSWORD}
```

- [ ] **Step 3: Harden source ignores**

Append these entries to `.gitignore` without removing current rules:

```text
tmp/
*.log
.superpowers/
.agents/
.codex/
```

- [ ] **Step 4: Document the one-command workflow**

Create root `README.md` with:

```markdown
# CivicReel AI

## Chạy toàn bộ bằng Docker

1. Sao chép `.env.example` thành `.env`.
2. Thay các giá trị placeholder, bao gồm `OPENROUTER_API_KEY`.
3. Chạy:

   ```text
   docker compose up --build
   ```

4. Mở `http://localhost:5173`.

Backend: `http://localhost:5289`  
MySQL: `localhost:3306`

Không commit file `.env`.

## Dừng project

```text
docker compose down
```

Dữ liệu vẫn nằm trong Docker volumes. Chỉ dùng
`docker compose down --volumes` khi chủ động muốn xóa database và PDF đã lưu.
```

- [ ] **Step 5: Validate the resolved Compose model**

Run:

```powershell
docker compose config --services
docker compose config
```

Expected service order includes `mysql`, `backend`, and `frontend`; no missing-variable warnings occur when local `.env` contains all four required variables.

- [ ] **Step 6: Commit when a valid Git repository is available**

```powershell
git add docker-compose.yml .env.example .gitignore README.md
git commit -m "feat: run CivicReel with one Docker command"
```

If the workspace is not a valid Git repository, report that and continue without initializing Git.

### Task 4: End-to-end Docker verification

**Files:**
- Verify only; modify the owning task's file if a failure reveals a defect.

**Interfaces:**
- Consumes: completed images, Compose file, local `.env`, and existing migrations.
- Produces: verified one-command development environment.

- [ ] **Step 1: Validate that required local configuration exists without printing secrets**

Run:

```powershell
$required = 'MYSQL_USER','MYSQL_PASSWORD','MYSQL_ROOT_PASSWORD','OPENROUTER_API_KEY'
$keys = Get-Content .env |
    Where-Object { $_ -match '^[A-Za-z_][A-Za-z0-9_]*=' } |
    ForEach-Object { ($_ -split '=', 2)[0] }
$required | ForEach-Object {
    if ($_ -notin $keys) { throw "Missing required .env key: $_" }
}
```

Expected: no output and no secret values printed.

- [ ] **Step 2: Start the complete stack with the promised command**

Run:

```powershell
docker compose up --build --detach
```

Expected: all images build, MySQL becomes healthy, database migrations complete, and all three containers stay running.

- [ ] **Step 3: Inspect status and non-secret logs**

Run:

```powershell
docker compose ps
docker compose logs --tail 50 backend
```

Expected: `mysql` is healthy; backend and frontend are running; backend logs contain no credential or API-key values.

- [ ] **Step 4: Smoke-test published ports**

Run:

```powershell
Invoke-WebRequest -UseBasicParsing http://localhost:5173
Invoke-WebRequest -UseBasicParsing -Method Options `
    -Headers @{ Origin = 'http://localhost:5173'; 'Access-Control-Request-Method' = 'POST' } `
    http://localhost:5289/api/documents/analyze
```

Expected: frontend returns HTTP 200 and backend responds to the CORS preflight without a connection failure.

On Linux, use:

```bash
curl --fail http://localhost:5173/
curl -i -X OPTIONS \
  -H 'Origin: http://localhost:5173' \
  -H 'Access-Control-Request-Method: POST' \
  http://localhost:5289/api/documents/analyze
```

- [ ] **Step 5: Run the full non-container test suite once more**

Run:

```powershell
dotnet test backend/CivicReel.API.Tests/CivicReel.API.Tests.csproj
Set-Location frontend
npm test
npm run lint
npm run build
Set-Location ..
```

Expected: all checks pass.

- [ ] **Step 6: Hand off lifecycle commands**

Start and view logs:

```text
docker compose up --build
```

Stop containers but preserve data:

```text
docker compose down
```

Delete containers and all CivicReel Docker volume data only with explicit intent:

```text
docker compose down --volumes
```
