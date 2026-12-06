# Windows setup

## Install once

Use a Windows version currently supported by Docker Desktop, with virtualization enabled. Windows 11 is recommended. Follow the current [Docker Desktop Windows requirements](https://docs.docker.com/desktop/setup/install/windows-install/) for your machine.

1. Open PowerShell as Administrator and run `wsl --install`. Restart if prompted and finish the Linux account setup if shown.
2. Run `wsl --update`.
3. Install Docker Desktop for Windows from Docker's official site. Choose the WSL 2 backend and Linux containers.
4. Start Docker Desktop and wait for its engine to be ready. In ordinary PowerShell, check `docker version` and `docker compose version`.

For normal app use you do **not** need separate Bash/Git Bash, Git, Node.js/npm, PostgreSQL, .NET, or VS Code installations. Docker provides the app runtime. Internet access is needed for initial image/dependency downloads; core app use is local afterward. Optional cloud AI remains disabled.

## Copy the project

Extract it into a normal local folder such as `C:\Projects\PantryPal`, rather than building inside an actively syncing Drive folder. This folder must directly contain `docker-compose.yml`, `backend`, and `frontend`.

Keep the source, both `package-lock.json` files, configuration files, scripts, and documentation. Do not transfer `node_modules`, `.tools`, `.cache`, `.angular`, `bin`, `obj`, `dist`, browser reports, or `.DS_Store`. For a fresh kitchen, omit `.local` from the transfer copy. Preserve the original `.local` on the old machine: it contains the native database and session keys. Moving existing kitchen data requires PostgreSQL dump/restore, not copying macOS database files to Windows.

## First launch

Open ordinary PowerShell with Docker Desktop running:

```powershell
cd C:\Projects\PantryPal
if (!(Test-Path .env)) { Copy-Item .env.example .env }
docker compose up --build --wait --wait-timeout 120
docker compose ps
```

The first build can take several minutes. Open **http://127.0.0.1:4200** when the stack is healthy, then create your local account. Use the same browser hostname consistently. No email is sent.

**Do not run `bootstrap.sh`, `dev.sh`, or `npm install` in this workflow.** Those scripts are for native development without Docker. The Bootstrap CSS framework is not used by PantryPal.

## Later launches and updates

With Docker Desktop running, from the project folder:

```powershell
docker compose up -d --wait
```

After replacing source files with a new version, run `docker compose up --build --wait --wait-timeout 120` again. Back up important data before an upgrade. Stop with `docker compose down`; normal stops/restarts preserve your database and session keys. **Do not add `--volumes` or delete Docker volumes unless you intend to erase that data.**

## Troubleshooting

```powershell
docker compose ps
docker compose logs --tail 100
```

- Cannot connect to Docker: start Docker Desktop and check that it uses Linux containers.
- Port already allocated: stop the conflicting application; do not change the API hostname in the browser or delete volumes.
- Unstyled page from an older build: copy the updated `frontend/pantrypal-web/angular.json`, run `docker compose up -d --build --no-deps web`, then press `Ctrl+F5`. No Bootstrap package is missing.
- Database/API unavailable: inspect the logs. The first start applies migrations and may take a few seconds. Do not reset volumes as a troubleshooting shortcut.

## Private database backups

With the default database/user names and the stack running:

```powershell
New-Item -ItemType Directory -Force backups | Out-Null
$backup = "backups/pantrypal-$(Get-Date -Format yyyyMMdd-HHmmss).dump"
docker compose exec -T database pg_dump -U pantrypal -d pantrypal -Fc -f /tmp/pantrypal.dump
docker compose cp database:/tmp/pantrypal.dump $backup
```

Stop if either Docker command reports an error. If you changed the database/user in `.env`, use those values. The container writes the binary dump directly; avoid piping a binary dump through PowerShell text redirection. Keep the dump private and outside public source uploads. It includes account password hashes, kitchen data, and any saved conversations; protect it accordingly. Periodically test restoration into a **separate database**, never overwrite the only copy of a real kitchen. Database backup does not include session-protection keys; users sign in again on a fresh machine.

See [release verification](release-v1.md) for the current tested platforms and remaining checks.
