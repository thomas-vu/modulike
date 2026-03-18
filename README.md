# Modular AI Document Ingestion MVP

Demo project for AI-assisted insurance document ingestion.

This monorepo contains a working vertical slice of Modular's document ingestion workflow:

- PDF intake
- document classification
- field extraction
- validation and exception handling
- client record sync
- quote draft generation

The current MVP is intentionally narrow and reliable:

- quote submissions only
- PDF uploads only
- deterministic AI-style services behind swappable interfaces
- React + TypeScript frontend
- ASP.NET Core 8 API
- EF Core with PostgreSQL

## What We Built

The implemented flow mirrors the target Modular Solutions workflow:

1. `Intake`
   The uploaded PDF is stored and an ingestion job is created.
2. `Classify`
   The backend identifies whether the document is a quote submission.
3. `Extract`
   Canonical quote fields are extracted from the PDF text.
4. `Validate`
   Required fields are checked and blocking issues are surfaced.
5. `Sync`
   The system creates or updates a demo client record, attaches the document, and logs an activity.
6. `Automate`
   A quote submission draft is generated automatically.

## Repo Layout

- `apps/web-app`
  Next.js 14 operator UI for upload, polling, timeline, and job details
- `apps/api`
  ASP.NET Core 8 ingestion API with background processing
- `packages/config-eslint`
  shared ESLint config
- `packages/config-typescript`
  shared TypeScript config
- `packages/jest-presets`
  shared Jest config

## Current MVP Scope

Included:

- drag-and-drop PDF upload
- ingestion job list and details
- background processing pipeline
- deterministic classification, extraction, and validation
- Postgres-backed persistence
- retry flow for failed, unsupported, or needs-review jobs
- seeded demo knowledge articles
- generated quote draft on successful validation

Intentionally out of scope:

- claims workflow
- DOCX or email ingestion
- manual field editing
- distributed queues
- external insurer integrations
- production AI provider integrations

## Key Contracts

The v1 quote schema is:

- `insuredName`
- `brokerName`
- `brokerEmail`
- `effectiveDate`
- `businessDescription`
- `riskAddress`
- `coverageType`
- `requestedLimit`
- `deductible`
- `priorLossesDeclared`

Blocking validation requirements:

- `insuredName`
- `brokerEmail`
- `effectiveDate`
- `riskAddress`
- `coverageType`
- `requestedLimit`

## API Endpoints

The backend exposes:

- `GET /api/health`
- `GET /api/ingestion/jobs`
- `GET /api/ingestion/jobs/{jobId}`
- `POST /api/ingestion/jobs`
- `POST /api/ingestion/jobs/{jobId}/retry`

The upload endpoint accepts `multipart/form-data` and currently supports only quote PDFs.

## Local Development

### Prerequisites

- Bun
- PostgreSQL
- the repo-local .NET SDK in `.dotnet/`

The API scripts already use the bundled .NET SDK through:

- [`apps/api/scripts/with-dotnet-env.sh`]

### Environment Variables

- `NEXT_PUBLIC_BACKEND_API_URL`
- `ConnectionStrings__Postgres`
- `ConnectionStrings__Sqlite`
- `Storage__RootPath`
- `Features__UseDeterministicAi`

### Local Postgres

The local app expects a Postgres database like:

- host: `localhost`
- port: `5432`
- database: `modulike`
- user: `postgres`
- password: `postgres`

Example connection string:

```env
ConnectionStrings__Postgres=Host=localhost;Port=5432;Database=modulike;Username=postgres;Password=postgres
```

### Run the Apps

Frontend:

```bash
cd apps/web-app
bun run dev
```

API:

```bash
cd apps/api
bun run restore
bun run dev
```

Local URLs:

- frontend: `https://localhost:3000`
- API: `http://localhost:5051`
- API health: `http://localhost:5051/api/health`

### SQLite Fallback in Development

If Postgres is unavailable in `Development`, the API falls back to SQLite automatically. This is only a local convenience path; production uses PostgreSQL.

## Demo Files

Ready-to-upload PDFs live in:

- `pdf/demo-quote-submission.pdf`
- `pdf/demo-quote-needs-review.pdf`

## Testing

Frontend:

```bash
cd apps/web-app
bun run lint
bun run typecheck
bun run test
bun run build
```

API:

```bash
cd apps/api
bun run test
bun run build
```

Root:

```bash
bun run test
bun run build
```

## Production Deployment

The deployed setup uses:

- `apps/web-app` on Vercel
- `apps/api` on Azure App Service for Linux
- Neon PostgreSQL

### Vercel

Deploy the Next.js app with:

- project root directory: `apps/web-app`

Set:

```env
NEXT_PUBLIC_BACKEND_API_URL=https://<your-api-host>
```

### Azure App Service

Publish the API:

```bash
cd apps/api
./scripts/with-dotnet-env.sh dotnet publish src/Modi.Api/Modi.Api.csproj -c Release -o ./publish
cd ./publish
zip -r ../modi-api.zip .
```

Deploy the ZIP to the App Service.

Important production settings:

```env
ConnectionStrings__Postgres=Host=<neon-host>;Port=5432;Database=neondb;Username=<user>;Password=<password>;SSL Mode=Require;Channel Binding=Require
Storage__RootPath=/home/site/data/modi-storage
Features__UseDeterministicAi=true
ASPNETCORE_ENVIRONMENT=Production
WEBSITES_PORT=8080
ASPNETCORE_URLS=http://+:8080
```

The App Service also needed an explicit startup command:

```text
dotnet Modi.Api.dll
```

### Important Production Notes

- Neon's copied URL-style connection string was not accepted by the current Npgsql startup path in this app. The production fix was to convert it to semicolon-style `key=value` format.
- Azure App Service on Linux needed explicit port binding to `8080`.
- Azure App Service needed an explicit startup command for reliable launch.
- Uploaded files are currently stored on disk through the local document storage implementation. This is acceptable for an interview demo but should be replaced by blob storage for a more durable production setup.

## Implementation Notes

- The ingestion worker is an in-process background service.
- Classification, extraction, retrieval, validation, and sync are all interface-based so Azure-native providers can replace the deterministic implementations later.
- The upload endpoint disables antiforgery because this MVP uses a direct multipart upload flow from the public demo UI.

## Known Follow-Ups

- replace local file storage with Azure Blob Storage
- remove or better configure HTTPS redirection behind Azure proxying
- add claims ingestion
- add richer document format support
- swap deterministic services for real Azure AI providers
