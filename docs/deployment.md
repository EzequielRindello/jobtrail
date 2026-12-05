# Deployment

JobTrail is deployed from the `main` branch on two free hosts:

| Part            | Host                        | Config in the repo              | Deploys when                                  |
| --------------- | --------------------------- | ------------------------------- | --------------------------------------------- |
| PostgreSQL      | Render (Free Postgres)      | `render.yaml`                   | created once                                  |
| API (.NET 10)   | Render (Docker web service) | `render.yaml`, `api/Dockerfile` | a push to `main` changes `api/` and CI passes |
| Web app (React) | Vercel                      | `web/vercel.json`               | any push to `main`                            |
| Extension       | not hosted                  | `extension/`                    | built on your machine and loaded unpacked     |

```
Browser ──> Vercel (static web app) ──fetch──> Render API (Docker) ──> Render PostgreSQL
Extension ───────────────────────────fetch──┘
```

Nothing secret is in the repo: Render creates the database password and the JWT key itself, and the only values typed by hand are the two public URLs.

## How it works

- **API image.** Render has no native .NET runtime, so it builds `api/Dockerfile`: the .NET SDK image publishes the API, and the smaller ASP.NET runtime image runs it on port 8080 as a non-root user.
- **Database URL.** Render gives the connection string as a `postgresql://user:password@host:5432/db` URL. Npgsql does not read URLs, so `PostgresConnectionString.Normalize` (in `api/JobTrail.Api/Data/`) turns it into `Host=...;Database=...` on startup. Local user-secrets connection strings pass through unchanged.
- **Migrations.** Render's free plan has no step to run commands before a new version starts, so the API applies pending EF Core migrations itself when `Database__MigrateOnStartup` is `true` (set in `render.yaml`). Development always does it.
- **Demo account.** With `Database__SeedDemoData=true` the API creates the [demo account](../README.md#demo-account) on the first start, the same as locally. It never changes it after that.
- **Health check.** Render calls `GET /health` and only switches traffic to the new version when it answers `200 Healthy`.
- **Deploy from `main` only.** `render.yaml` uses `branch: main` and `autoDeployTrigger: checksPass`, so the API waits for the CI workflow to pass. `web/vercel.json` turns off Vercel's automatic deploys for every branch except `main`.
- **Single page app.** The web app uses React Router, so `web/vercel.json` rewrites every path to `index.html`. Without it, reloading `/board` gives a 404.
- **CORS.** The API only accepts browser requests from the origins in `Cors:AllowedOrigins`. On Render, `Cors__AllowedOrigins__0` holds the Vercel URL.

## First deploy (once)

You need a [Render](https://render.com) account and a [Vercel](https://vercel.com) account, both signed in with GitHub, with access to the `EzequielRindello/jobtrail` repository.

### 1. Merge into `main`

Render and Vercel read the config files from `main`, so merge `development` into `main` first (pull request, CI green).

### 2. Pick the web app's name

Decide the Vercel project name now, because the API needs its URL. The project `jobtrail` gets `https://jobtrail.vercel.app` if the name is free (Vercel adds a suffix otherwise). You can fix the URL on Render later (step 5).

### 3. API and database on Render

1. On the Render dashboard: **New > Blueprint**.
2. Connect the `jobtrail` repository and choose the `main` branch. Render reads `render.yaml` and lists `jobtrail-db` (Postgres) and `jobtrail-api` (web service), both on the Free plan.
3. It asks for the one value it cannot create, `Cors__AllowedOrigins__0`: type the web app URL from step 2, with `https://` and no trailing slash, e.g. `https://jobtrail.vercel.app`.
4. Click **Deploy Blueprint**. The database comes first, then the API image builds (about 5 minutes the first time).
5. When `jobtrail-api` shows **Live**, copy its URL from the top of its page, e.g. `https://jobtrail-api.onrender.com`. Open `<API URL>/health` in the browser: it must say `Healthy`.

The logs (`jobtrail-api` > **Logs**) show the migrations being applied on the first start.

### 4. Web app on Vercel

1. On the Vercel dashboard: **Add New > Project**, import the `jobtrail` repository.
2. **Project Name**: the name from step 2.
3. **Root Directory**: click **Edit** and choose `web`. Vercel finds `web/vercel.json` and the Vite framework (build `npm run build`, output `dist`).
4. **Environment Variables**: add `VITE_API_BASE_URL` with the API URL from step 3.5 (no trailing slash). Vite writes it into the files at build time, so it must be set before the build.
5. Click **Deploy**. When it finishes, open **Settings > Domains** and copy the production domain.

### 5. Check the CORS origin

If the Vercel domain is not exactly the URL you typed in step 3.3, open `jobtrail-api` > **Environment** on Render, fix `Cors__AllowedOrigins__0` and click **Save, rebuild, and deploy**.

### 6. Try it

1. Open the Vercel URL and sign in with the demo account (or register a new user).
2. Move a card on the board, open an application, export the CSV, and reload the page on `/board` (it must not give a 404).
3. If the page says it cannot reach the server, see [Troubleshooting](#troubleshooting).

## Extension against the deployed API

The extension is not published to a store. To use it with the deployed app, create `extension/.env.local` (git-ignored) with:

```
VITE_API_URL=https://jobtrail-api.onrender.com
VITE_WEB_URL=https://jobtrail.vercel.app
```

Use your own URLs, then from `extension/` run `npm run build` and click the reload button of JobTrail in `chrome://extensions`. The manifest already allows `localhost:5080` and Render addresses (`https://*.onrender.com/*`); an API on any other host must be added to `host_permissions` in `extension/public/manifest.json`. Delete `.env.local` and build again to go back to the local API.

## Everyday flow

1. Work on a feature branch and merge it into `development` as usual. Nothing deploys.
2. To release, open a pull request from `development` to `main` and merge it when CI is green.
3. Vercel deploys the web app right away. Render waits for the CI run of that commit on `main` and then deploys the API, but only if something under `api/` changed.
4. A new migration needs nothing extra: the API applies it when the new version starts.

Both dashboards keep the previous versions: Vercel **Deployments > Promote** and Render **Events > Rollback** go back to one. A rollback does not undo a migration that already ran.

## Environment variables

Render (`jobtrail-api` > **Environment**), all defined in `render.yaml`:

| Variable                     | Value                                  | Set by                     |
| ---------------------------- | -------------------------------------- | -------------------------- |
| `PORT`                       | `8080`                                 | `render.yaml`              |
| `ConnectionStrings__Default` | internal `postgresql://` URL of the DB | Render, from `jobtrail-db` |
| `Jwt__Key`                   | random 256-bit value                   | Render, generated once     |
| `Cors__AllowedOrigins__0`    | Vercel URL                             | you, in step 3             |
| `Database__MigrateOnStartup` | `true`                                 | `render.yaml`              |
| `Database__SeedDemoData`     | `true` (`false` to skip the demo user) | `render.yaml`              |

Vercel (project > **Settings > Environment Variables**):

| Variable            | Value          |
| ------------------- | -------------- |
| `VITE_API_BASE_URL` | Render API URL |

A change to a Vercel variable only reaches the site after a new deploy (**Deployments > ... > Redeploy**). Render deploys again by itself when a variable is saved.

## Free plan limits

- **The API sleeps.** A free Render web service stops after 15 minutes without requests, and the next request takes about a minute while it starts. Open the web app (or `<API URL>/health`) a minute before a demo.
- **The database expires.** A free Render Postgres database is deleted 30 days after it was created (14 more days of grace to upgrade). Create it close to the final demo, and note the date. To keep the app running longer, upgrade it to a paid plan, or delete it and run the Blueprint again (the API migrates and seeds the new one, but user data is lost).
- **One free database per workspace**, 1 GB, no backups.
- If Render rejects `plan: free` for the database in the Blueprint, create the database from **New > Postgres** with the Free instance type, name it `jobtrail-db` in the same region (Oregon), and sync the Blueprint again.

## Troubleshooting

| Symptom                                                  | Cause and fix                                                                                                                                                                                            |
| -------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Web app: "We could not reach the JobTrail server"        | The API is waking up (wait a minute), `VITE_API_BASE_URL` is missing or wrong on Vercel (fix and redeploy), or the browser console shows a CORS error (fix `Cors__AllowedOrigins__0` on Render, step 5). |
| 404 when reloading a page on Vercel                      | Root Directory is not `web`, so Vercel did not read `web/vercel.json`.                                                                                                                                   |
| Render deploy fails with `Jwt:Key must have at least 32` | `Jwt__Key` is missing. Add it under **Environment** with **Generate**.                                                                                                                                   |
| Render deploy fails on startup with a database error     | Check that `jobtrail-db` is available and in the same region, and read the API logs for the failing migration.                                                                                           |
| The API did not deploy after a merge                     | Nothing under `api/` changed, or CI failed on `main` (`checksPass` waits for it). Deploy by hand with **Manual Deploy > Deploy latest commit**.                                                          |
| A feature branch deployed on Vercel                      | `web/vercel.json` limits automatic deploys to `main`. If one slips through, turn on **Settings > Git > Ignored Build Step** with "Only build production".                                                |
