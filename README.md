# KeepAlive

Pings a list of health URLs so free-tier apps do not go cold. Log in, add a project name and URL.

Each tick (at most 5 minutes) the app calls its own `/health`, then the project that has waited longest.
Every project is pinged once per window: `tick = min(5 min, window / project count)`.

## Server environment variables

MonsterASP: website > Scripting > Environment variables, then Restart application.

| Name | Value |
|---|---|
| `ConnectionStrings__Default` | SQL Server connection string. The table is created on first start. |
| `LOGIN_ID` | Login ID |
| `LOGIN_PASSWORD` | Login password |
| `SELF_URL` | Public address of this app, such as `https://yoursite.runasp.net` |
| `PING_WINDOW_MINUTES` | Optional, default 20 |

## Deploy

MonsterASP: website > Git deploy > Build .NET app, with this repository and branch `main`.
After a code change, push to `main`, then click Build & publish.

## Wake-up

`wake.yml` calls the app every 3 hours in case it stopped. It reads the address from the
repository variable `APP_URL` (Settings > Secrets and variables > Actions > Variables).
