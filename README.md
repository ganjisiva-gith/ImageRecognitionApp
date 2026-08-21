# Image Recognition App — Angular + .NET + PostgreSQL

A full-stack application for uploading images (drag-and-drop), running AI-based image
analysis and OCR text extraction, storing results in PostgreSQL, browsing history, and
re-processing any past image.

- **Frontend:** Angular 18 (standalone components), drag-and-drop upload, live preview, history grid, detail view
- **Backend:** ASP.NET Core 8 Web API, EF Core + Npgsql
- **AI Analysis:** pluggable service — ships with a built-in analyzer (no API key needed) that inspects real pixel data (orientation, brightness, dominant colors); optionally swap in OpenAI GPT-4o Vision
- **OCR:** Tesseract (via the `Tesseract` NuGet wrapper)
- **Database:** PostgreSQL
- **Storage:** local disk (swappable behind an interface)

---

## 1. Project structure

```
ImageRecognitionApp/
├── backend/
│   └── ImageRecognition.API/
│       ├── Controllers/ImagesController.cs
│       ├── Models/ImageRecord.cs, Models/Dtos/ImageDtos.cs
│       ├── Data/AppDbContext.cs
│       ├── Services/            # storage, OCR, AI analysis, processing orchestrator
│       ├── tessdata/            # put eng.traineddata here (see step 4)
│       ├── appsettings.json
│       ├── Program.cs
│       ├── Dockerfile
│       └── ImageRecognition.API.csproj
├── frontend/
│   └── src/app/
│       ├── components/upload/         # drag-and-drop + preview + results
│       ├── components/history/        # grid of past uploads
│       ├── components/image-detail/   # full detail + reprocess/delete
│       ├── services/image.service.ts
│       └── models/image-record.model.ts
├── docker-compose.yml
└── README.md   ← you are here
```

---

## 2. Prerequisites

Install these locally (or skip straight to **Option B: Docker** in step 6):

| Tool | Version | Link |
|---|---|---|
| .NET SDK | 8.0+ | https://dotnet.microsoft.com/download |
| Node.js | 20.x+ | https://nodejs.org |
| Angular CLI | 18.x | `npm install -g @angular/cli` |
| PostgreSQL | 14+ | https://www.postgresql.org/download/ |
| EF Core CLI tools | latest | `dotnet tool install --global dotnet-ef` |
| Tesseract OCR data | — | see step 4 below (no system install needed, just a data file) |

---

## 3. Set up PostgreSQL

Create a database (matches the default connection string in `appsettings.json`):

```sql
CREATE DATABASE imagerecognition;
```

If your Postgres username/password/host differ from `postgres` / `postgres` / `localhost:5432`,
update the connection string in:
`backend/ImageRecognition.API/appsettings.json` → `ConnectionStrings:DefaultConnection`

```
Host=localhost;Port=5432;Database=imagerecognition;Username=postgres;Password=postgres
```

> Tip: for production, put the real connection string in `dotnet user-secrets` or an
> environment variable (`ConnectionStrings__DefaultConnection`) instead of the checked-in file.

---

## 4. OCR language data (Tesseract)

The OCR service needs a trained language file. Download the English model into
`backend/ImageRecognition.API/tessdata/`:

```bash
cd backend/ImageRecognition.API/tessdata
curl -L -o eng.traineddata https://github.com/tesseract-ocr/tessdata_fast/raw/main/eng.traineddata
```

(Swap `eng` for any other language code you need, and update `Ocr:Language` in
`appsettings.json` accordingly. Multiple languages can be combined, e.g. `"eng+fra"`.)

**Linux only:** the `Tesseract` NuGet package needs the native `liblept`/`libtesseract`
libraries on the machine running the API (already handled in the provided Dockerfile via
`libleptonica-dev` / `libtesseract-dev`). On Windows/macOS the NuGet package bundles what it needs.
If you hit a `DllNotFoundException` for `leptonica`/`tesseract`, install them via your package
manager (`apt-get install libleptonica-dev libtesseract-dev` on Debian/Ubuntu,
`brew install tesseract leptonica` on macOS).

---

## 5. Run the backend (API)

```bash
cd backend/ImageRecognition.API
dotnet restore

# Create the initial EF Core migration (first time only)
dotnet ef migrations add InitialCreate

# Apply it (Program.cs also auto-applies migrations on startup,
# but running it explicitly first time is a good sanity check)
dotnet ef database update

dotnet run
```

The API will start on `https://localhost:5001` (and `http://localhost:5000`), with Swagger
UI at `https://localhost:5001/swagger`.

### Endpoints

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/images/upload` | multipart upload (`file` field) → saves, runs AI + OCR, returns full result |
| `GET` | `/api/images?page=1&pageSize=20` | paged history list |
| `GET` | `/api/images/{id}` | full detail for one image |
| `GET` | `/api/images/{id}/file` | raw image bytes (used as `<img src>`) |
| `POST` | `/api/images/{id}/reprocess` | re-runs AI analysis + OCR against the stored file |
| `DELETE` | `/api/images/{id}` | deletes the DB record and the stored file |

---

## 6. Run the frontend

### Option A: local Node/Angular

```bash
cd frontend
npm install
npm start
```

Opens on `http://localhost:4200` and calls the API at the URL configured in
`src/environments/environment.ts` (`https://localhost:5001/api` by default).

If your API runs on a different port, update `apiUrl` there (and in
`environment.prod.ts` for production builds, which instead proxies through `/api` — see the
nginx config below).

### Option B: Docker Compose (Postgres + API + Angular, all at once)

From the repository root:

```bash
docker compose up --build
```

This starts:
- **postgres** on `localhost:5432`
- **backend** (API) on `localhost:5000`, auto-applying EF Core migrations on boot
- **frontend** (Angular build served by nginx, which proxies `/api/*` to the backend) on `localhost:4200`

Open `http://localhost:4200` and you're up and running — no local .NET/Node/Postgres
installs required, just Docker.

> Note: place `eng.traineddata` in `backend/ImageRecognition.API/tessdata/` **before**
> running `docker compose up` — that folder is volume-mounted into the API container.

---

## 7. Using the app

1. **Upload** — go to the Upload tab, drag an image onto the drop zone (or click "Browse
   files"). You'll see an instant local preview before anything is sent to the server.
2. Click **Upload & Analyze** — the image is stored, and the backend runs AI analysis and
   OCR text extraction concurrently. Results (summary, labels, extracted text) appear inline.
3. **History** — every processed image appears as a card with a thumbnail, status badge,
   and AI summary. Click a card for full details.
4. **Detail view** — see the full-size image, complete AI labels, full OCR text, and
   timestamps. Use **Reprocess** to re-run analysis (useful after changing the AI provider
   or OCR language), or **Delete** to remove it permanently.

---

## 8. Switching to a real AI vision model (optional)

By default, `AiAnalysis:Provider` is `"Mock"`, which uses `MockAiAnalysisService` — a
built-in analyzer that requires no API key and works immediately (it computes orientation,
brightness, and dominant colors from actual pixel data).

To use OpenAI's GPT-4o Vision instead for richer, natural-language descriptions:

1. In `appsettings.json` (or better, `dotnet user-secrets` / environment variables), set:
   ```json
   "AiAnalysis": {
     "Provider": "OpenAI",
     "OpenAI": { "ApiKey": "sk-...", "Model": "gpt-4o-mini" }
   }
   ```
2. Restart the API. `Program.cs` reads this setting at startup and wires up
   `OpenAiVisionAnalysisService` instead.

To integrate a different provider (Azure AI Vision, Google Cloud Vision, AWS Rekognition,
a local model, etc.), implement `IAiAnalysisService` (one method: `AnalyzeAsync`) and
register it in `Program.cs` the same way — the controller and processing pipeline don't
need to change.

---

## 9. Extending storage (optional)

Uploaded files are stored on local disk via `IFileStorageService` /
`LocalFileStorageService`. To use S3, Azure Blob Storage, etc., implement
`IFileStorageService` and register your implementation in `Program.cs` in place of
`LocalFileStorageService`.

---

## 10. Troubleshooting

| Symptom | Fix |
|---|---|
| `Npgsql.PostgresException` on startup | Check `ConnectionStrings:DefaultConnection`, confirm Postgres is running and the `imagerecognition` database exists |
| OCR always returns empty text | Confirm `eng.traineddata` exists in `tessdata/` and `Ocr:TessDataPath` points at it |
| `DllNotFoundException: leptonica-1.xx.x` | Install native Tesseract/Leptonica libraries for your OS (see step 4) |
| CORS error in the browser console | Confirm the Angular dev server origin matches the policy in `Program.cs` (`http://localhost:4200` by default) |
| Images don't show in History | Confirm the API's `/api/images/{id}/file` endpoint is reachable, and `environment.ts` `apiUrl` matches your running API |
| `dotnet ef` command not found | `dotnet tool install --global dotnet-ef` and ensure `~/.dotnet/tools` is on your PATH |

---

## 11. Tech summary

- **Backend:** ASP.NET Core 8 Web API, EF Core 8 + Npgsql, Tesseract OCR, SixLabors.ImageSharp
  for pixel-level image analysis, Swagger/OpenAPI.
- **Frontend:** Angular 18 standalone components, RxJS, native HTML5 drag-and-drop APIs
  (no third-party upload library needed), plain CSS design system (no framework lock-in).
- **Data model:** a single `ImageRecord` table capturing file metadata, processing status,
  AI summary/labels (JSON), OCR text/confidence, and reprocess count — simple enough to
  extend with tags, user ownership, or soft-delete as needed.
