# JobTrail

Job application tracker: a browser extension that saves the job post you are looking at in one click, and a web app with a board that tracks every application from **Saved** to **Offer**.

> Senior project for CSE 499 (BYU-Idaho). Work in progress.

## Features

**Core**

- **User accounts:** register, log in and log out. Each user only sees their own applications.
- **Browser extension (Chrome and Edge):** one click reads the job post on the current tab (title, company, location, description and link) from the page's structured job data. The user reviews and edits it before saving, or fills it in by hand when the page has no structured data.
- **Application board:** a kanban board with the stages Saved, Applied, Interview, Offer and Rejected. Drag a card to change its stage; every change is recorded with its date.
- **Application details:** notes, contact person, salary range, resume version and key dates. A copy of the job description is kept even if the original post is taken down.
- **Search and filters:** by company or job title, stage and date.

**Enhancements**

- CSV export of all applications.
- Follow-up reminders with an extension badge and browser notifications.
- Statistics: a summary of the search, applications per week, the response funnel, the response rate per resume version and the average time in each stage.
- Skills match: which of your skills a job post asks for, and which are missing.

## Tech stack

| Part              | Technology                                                          |
| ----------------- | ------------------------------------------------------------------- |
| Web app           | React, Vite, TypeScript                                             |
| Browser extension | TypeScript, Manifest V3 (Chrome and Edge)                           |
| API               | ASP.NET Core Web API (.NET 10), Entity Framework Core, JWT, Swagger |
| Database          | PostgreSQL                                                          |
| Tests             | xUnit (API), Vitest (web app and extension)                         |
| CI                | GitHub Actions                                                      |

## Repository structure

```
jobtrail/
├── api/                   ASP.NET Core Web API
│   ├── JobTrail.Api/        controllers, services, EF Core models and migrations
│   ├── JobTrail.Api.Tests/  xUnit tests
│   └── Dockerfile           API image for the deploy
├── web/                   React web app
├── extension/             Browser extension (Chrome and Edge)
├── docs/                  Database design and deployment guide
├── docker-compose.yml     Local PostgreSQL
└── render.yaml            Render Blueprint (API and database deploy)
```

## Getting started

### Prerequisites

- [Git](https://git-scm.com/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (10.0.100 or later)
- [Node.js](https://nodejs.org/) 22.22 or later, or 24.15 or later (the minimum the test tools declare; check with `node -v`)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (runs PostgreSQL), or your own PostgreSQL 16+
- Chrome or Edge, for the extension

### 1. Database

From the repo root, create your `.env` file and choose a password in it:

```bash
cp .env.example .env
docker compose up -d
```

This starts PostgreSQL 17 on **localhost:5433** (5433 so it doesn't clash with a PostgreSQL already installed on 5432). The data is kept in a Docker volume between restarts. `docker compose down` stops it.

### 2. API

Secrets are kept out of the repo with [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets). From `api/`:

```bash
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=jobtrail;Username=jobtrail;Password=<POSTGRES_PASSWORD from .env>" --project JobTrail.Api
dotnet user-secrets set "Jwt:Key" "<random string, at least 32 characters>" --project JobTrail.Api
dotnet run --project JobTrail.Api
```

To generate a JWT key: `openssl rand -base64 48` (macOS, Linux, Git Bash) or, in PowerShell 7, `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))`.

The API runs on **http://localhost:5080** in the Development environment (set by `Properties/launchSettings.json`). In Development, and only there, it creates or updates the database tables on startup, creates a demo account you can log in with right away (see [Demo account](#demo-account)), and serves the interactive API docs at **http://localhost:5080/swagger**: register or log in there, copy the `token`, click **Authorize** and paste it to try the protected endpoints.

Tests: `dotnet test` from `api/` (they use an in-memory database, so PostgreSQL is not needed).

#### Demo account

Log in with `jobtrail@jobtrail.com` / `Password1!` (local Development, and the deployed demo). The account belongs to a fictional junior full-stack developer who has been job hunting for about seven weeks, so every screen has something to show:

- 45 applications in all five stages (5 Saved, 22 Applied, 4 Interview, 1 Offer, 13 Rejected), sent at a realistic pace of 4 to 7 a week: about half never get an answer, some get a quick rejection and a few reach an interview. They have their stage history, notes, salary ranges, contacts and three resume versions that get different response rates, so the Dashboard statistics tell a story.
- 12 job descriptions with a strong, an average and a weak skills match. The other applications are shorter cards without one, which also shows the empty state.
- 9 follow-up reminders: two overdue, one due today and six in the next 8 days, so the Dashboard list, the extension badge and a notification all have something to show.
- 8 skills: C#, .NET, ASP.NET Core, React, TypeScript, JavaScript, SQL and Git.

Every company, person, link (`example.com`, `example.org`, `example.net`) and email is made up. Dates are relative to the day the account is created, so the demo never looks old.

The account is created once, the first time the API starts. After that the API never changes it, so what you add or move stays. The only exception is a demo account made by the first, smaller version of this data (15 applications): the API replaces it once, by itself, with the current one. To start over, delete the user and start the API again; its applications, history and skills are deleted with it:

```bash
docker exec jobtrail-db psql -U jobtrail -d jobtrail -c "delete from users where email = 'jobtrail@jobtrail.com';"
```

Use your `POSTGRES_USER` and `POSTGRES_DB` from `.env` if you changed them.

### 3. Web app

From `web/`, tell the web app where the API is by creating the file `web/.env.local` (it is not committed) with this line:

```
VITE_API_BASE_URL=http://localhost:5080
```

Then:

```bash
npm install
npm run dev
```

Without that variable the web app calls its own address and cannot reach the API. It runs on **http://localhost:5173** (the API accepts requests from this origin). If that port is taken, Vite picks another one and the API rejects its requests (CORS), so stop whatever uses 5173 first. Sign in with your account or the demo user.

### 4. Browser extension

From `extension/`:

```bash
npm install
npm run build
```

Then load it in the browser:

1. Open `chrome://extensions` (Chrome) or `edge://extensions` (Edge) and turn on **Developer mode**.
2. Click **Load unpacked** and choose the `extension/dist` folder.
3. Pin JobTrail to the toolbar, open a job post and click the JobTrail button. Sign in with your account (or the demo user) and click **Save to board**.

After changing the code, run `npm run build` again and click the reload button of JobTrail in `chrome://extensions` (or `edge://extensions`). `npm run watch` rebuilds on every save, without the type check of `npm run build`. Tests: `npm test`.

The extension reads the job from the [schema.org JobPosting](https://schema.org/JobPosting) data that many job sites publish for search engines. The popup shows what it found in a form, so you can fix any field before saving. On pages without it, the popup says so and offers **Enter it manually**. It talks to the API at `http://localhost:5080` and links to the web app at `http://localhost:5173`. To point it somewhere else, create `extension/.env.local` with `VITE_API_URL=...` (and `VITE_WEB_URL=...`) and build again. The manifest allows `localhost:5080` and Render addresses (`*.onrender.com`); any other API address must be added to `host_permissions` in `extension/public/manifest.json` (see [Deployment](#deployment)).

The popup checks your board before saving. If the link is already saved, or another job has the same title and company, it shows only a warning with the stage of the saved one and a **Save anyway** button that opens the form, in case it is a different job.

**Follow-up reminders:** the extension checks your reminders when the browser starts and every 30 minutes (the `alarms` permission). The toolbar badge shows how many are due (today or overdue), each due one shows a browser notification once (the `notifications` permission; clicking it opens the application), and the popup lists them with **Mark as done**. Set the follow-up date in the web app, when adding an application or on its details page.

#### Tested job sites

The extension has no list of sites: it reads any page that publishes `JobPosting` data. These are the sites checked on real posts (November 2026):

| Site                                                 | Result                                                                                                       |
| ---------------------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| Lever                                                | Works                                                                                                        |
| Greenhouse (company career pages)                    | Works                                                                                                        |
| Ashby                                                | Works                                                                                                        |
| Workable                                             | Works                                                                                                        |
| Workday                                              | Works (when a company sends an empty name, as Adobe does, it is taken from the site address)                 |
| Greenhouse (`job-boards.greenhouse.io` hosted pages) | Manual only                                                                                                  |
| SmartRecruiters                                      | Manual only                                                                                                  |
| LinkedIn                                             | Manual only                                                                                                  |
| Indeed                                               | Manual only                                                                                                  |
| Get on Board                                         | Manual only                                                                                                  |
| We Work Remotely                                     | Manual only                                                                                                  |
| Glassdoor                                            | Works on a single job page (`/job-listing/...`). The search page with a job open on the side has no job data |

**Works**: title and company are found. **Manual only**: the page has no job data, so the popup offers **Enter it manually**.

### 5. Checks

The same checks CI runs on every pull request. ESLint and Prettier are installed at the repo root, so run `npm install` there once.

| Where        | Command                                                            | What it checks                               |
| ------------ | ------------------------------------------------------------------ | -------------------------------------------- |
| repo root    | `npm run lint`                                                     | ESLint on the web app and the extension      |
| repo root    | `npm run format:check`                                             | Prettier formatting (`npm run format` fixes) |
| `api/`       | `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test` | C# formatting, build and the xUnit tests     |
| `web/`       | `npm test`, `npm run build`                                        | Vitest tests and the production build        |
| `extension/` | `npm test`, `npm run build`                                        | Vitest tests, type check and the build       |

The API tests use an in-memory database, and the web and extension tests replace the API, so none of them needs Docker or a running API.

## Deployment

The `main` branch is deployed on free plans: the API and PostgreSQL on [Render](https://render.com) (`render.yaml`, `api/Dockerfile`) and the web app on [Vercel](https://vercel.com) (`web/vercel.json`). Merging into `main` deploys both. The first setup, the environment variables, the free plan limits and troubleshooting are in **[docs/deployment.md](docs/deployment.md)**.

## API

All endpoints are documented in Swagger (Development only).

**Accounts**

| Endpoint                  | Token | Body                               | Result                                                  |
| ------------------------- | ----- | ---------------------------------- | ------------------------------------------------------- |
| `POST /api/auth/register` | no    | `{ email, password, displayName }` | `200` with `{ token, expiresAt, user }`, `409` if taken |
| `POST /api/auth/login`    | no    | `{ email, password }`              | `200` with `{ token, expiresAt, user }`, `401` if wrong |
| `POST /api/auth/logout`   | yes   |                                    | `204`. That token stops working; other devices stay in  |
| `GET /api/auth/me`        | yes   |                                    | `200` with `{ id, email, displayName }`, `401` if not   |

**Applications** (all need the token; each user only sees and changes their own, any other id gives `404`)

| Endpoint                                  | Body                                     | Result                                                              |
| ----------------------------------------- | ---------------------------------------- | ------------------------------------------------------------------- |
| `GET /api/applications`                   |                                          | `200` with the list for the board, newest first                     |
| `GET /api/applications/export`            |                                          | `200` CSV file (same filters as the list, see below)                |
| `GET /api/applications/duplicates`        |                                          | `200` with saved applications like `?url=&title=&company=`          |
| `GET /api/applications/{id}`              |                                          | `200` with every field and `history` (its stage changes)            |
| `POST /api/applications`                  | `{ title, company, ...details, stage? }` | `200` with the new application; `stage` defaults to saved           |
| `PUT /api/applications/{id}`              | `{ title, company, ...details }`         | `200`. Replaces the details; the stage does not change              |
| `PUT /api/applications/{id}/stage`        | `{ stage }`                              | `200`. Adds a row to `history` if the stage is new                  |
| `DELETE /api/applications/{id}`           |                                          | `204`, together with its history                                    |
| `GET /api/applications/{id}/skills-match` |                                          | `200` with `{ matched, missing, score, hasDescription, hasSkills }` |

- **Details:** `location`, `url`, `description`, `salaryRange`, `contactName`, `contactEmail`, `resumeVersion`, `notes`, `appliedOn` and `followUpOn` (both `YYYY-MM-DD`). `title` and `company` are required. Responses also have `followUpDone`; a new `followUpOn` makes the reminder pending again.
- **Stages:** `saved`, `applied`, `interview`, `offer` and `rejected`. Moving an application to `applied` fills `appliedOn` with today if it is empty.
- **Skills match:** compares the user's skills with the saved job description. `matched` are the user's skills named in it, `missing` are common skills it names that the user does not have, and `score` is matched out of all of them, as a percentage. Whole words in any case: `Java` does not match `JavaScript`, and `C#`, `.NET` and `Node.js` work. Without a description the lists are empty and `hasDescription` is `false`.
- **Filters:** `GET /api/applications` takes these, all optional: `search` (company or job title, any case), `stage`, `from` and `to` (`YYYY-MM-DD`, both days included), and `dateField` (`saved`, the default, or `applied`) to choose which date `from`/`to` filter by.
- **Time zone:** the web app and the extension send the device's time zone on every request as `X-Time-Zone` (an IANA name such as `America/Argentina/Buenos_Aires`). The API uses it to decide which day it is: the automatic `appliedOn`, the `saved` `from`/`to` filters, the "Saved on" column of the CSV and which reminders are due. Without the header, or with a name it does not know, days are UTC days (so in Argentina after 21:00 "today" would already be tomorrow).

**Reminders** (all need the token; each user only sees and changes their own, any other id gives `404`)

| Endpoint                                  | Body | Result                                                                                                          |
| ----------------------------------------- | ---- | --------------------------------------------------------------------------------------------------------------- |
| `GET /api/reminders`                      |      | `200` with the pending follow-ups, soonest first: `{ applicationId, title, company, stage, followUpOn, isDue }` |
| `PUT /api/reminders/{applicationId}/done` |      | `204`. The reminder stops showing until a new date is set                                                       |

A reminder is the `followUpOn` date of an application. `isDue` is `true` when that day is today or already passed.

**Statistics** (needs the token; counts only the signed-in user's applications)

| Endpoint              | Body | Result                                                                                                   |
| --------------------- | ---- | -------------------------------------------------------------------------------------------------------- |
| `GET /api/statistics` |      | `200` with `{ applicationsPerWeek, responseRate, averageDaysPerStage, summary, funnel, resumeVersions }` |

- **applicationsPerWeek:** the last 8 weeks, oldest first, as `{ weekStart, count }`. Weeks start on Monday, empty weeks have `count: 0`, and an application counts in the week of its `appliedOn`.
- **responseRate:** `{ appliedCount, respondedCount, percentage, averageDaysToFirstResponse }`. `appliedCount` is how many applications reached `applied`, `respondedCount` how many of those later moved to `interview`, `offer` or `rejected`. `percentage` has one decimal and is `null` when `appliedCount` is 0. `averageDaysToFirstResponse` is the average time from `applied` to that first answer, `null` when there is none yet.
- **averageDaysPerStage:** one `{ stage, averageDays }` per stage, in board order, from the stage history. The stage an application is in now is not counted because it has not ended. `averageDays` has one decimal and is `null` when no application has left that stage yet.
- **summary:** `{ total, saved, active, rejected, awaitingResponse }`, by the stage each application is in now. `active` is `applied` plus `interview`; `awaitingResponse` counts the ones in `applied` for 14 days or more.
- **funnel:** `{ applied, responded, interview, offer }`: of the applications that reached `applied`, how many got an answer, reached `interview` and reached `offer` afterwards.
- **resumeVersions:** `{ version, applied, responded, percentage }` per resume version, for the applications that reached `applied`, most used first. `version` is `null` for applications without one.

**Skills** (all need the token; each user only sees and changes their own, any other id gives `404`)

| Endpoint                  | Body       | Result                                                     |
| ------------------------- | ---------- | ---------------------------------------------------------- |
| `GET /api/skills`         |            | `200` with the user's skills, sorted by name               |
| `POST /api/skills`        | `{ name }` | `200` with the new skill; `409` if the user already has it |
| `DELETE /api/skills/{id}` |            | `204`                                                      |

A skill name is up to 50 characters, and two names that differ only in upper or lower case count as the same skill.

Send the token on every protected request as `Authorization: Bearer <token>`. Tokens last 7 days. Errors use the standard [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) JSON format, and validation errors (`400`) list the problem for each field under `errors`.

The database design is described in [docs/database.md](docs/database.md).

## Team

- Ezequiel Rindello
- Vera Antamanova

## Favorite quotes

Each team member adds one favorite quote here.

> Surely he hath borne our griefs, and carried our sorrows: yet we did esteem him stricken, smitten of God, and afflicted. But he was wounded for our transgressions, he was bruised for our iniquities: the chastisement of our peace was upon him; and with his stripes we are healed.
>
> Isaiah 53:4-5 (KJV), chosen by Ezequiel Rindello

> And if men come unto me I will show unto them their weakness. I give unto men weakness that they may be humble; and my grace is sufficient for all men that humble themselves before me; for if they humble themselves before me, and have faith in me, then will I make weak things become strong unto them.
>
> Ether 12:27 (Book of Mormon), chosen by Vera Antamanova
