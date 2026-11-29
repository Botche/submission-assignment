# Country Document Submission API

A small ASP.NET Core backend for submitting country documents through a fixed two-step workflow:
a **country decision** (Editor uploads and submits, assigned Reviewer approves or returns) followed by
**country distribution** (Editor records the recipient). Every action is audited, and every uploaded
document version is kept as an immutable snapshot.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (current LTS)

No database server is needed. SQLite and the local blob folder are created automatically on first run.

## Run the API

```bash
dotnet run --project src/CountryDocumentSubmission.Api
```

Swagger UI: <http://localhost:5053/swagger>. Click **Authorize** and enter a user id from the table below.

Data is stored in `submissions.db` and files in `blobs/`, relative to the directory you run the command from
(configurable in `appsettings.json`). Delete both to reset.

## Run the tests

```bash
dotnet test
```

- `tests/CountryDocumentSubmission.UnitTests`: the workflow state machine in the domain.
- `tests/CountryDocumentSubmission.IntegrationTests`: the real HTTP API via `WebApplicationFactory`, each test class
  against its own throw-away SQLite file and blob folder. Covers the workflow, document history, and the authorization rules.

## Authentication (development only)

Every request must send an `X-User-Id` header with a seeded user id. A missing header or unknown user returns `401`.
The handler loads the user's country roles from the database on each request. In production, only this handler
would be replaced (for example with OIDC/JWT via Entra ID); the authorization rules don't depend on it.

| Id                                     | Name             | Country | Roles              | Why it exists                         |
|----------------------------------------|------------------|---------|--------------------|---------------------------------------|
| `00000000-0000-0000-0001-000000000001` | Elena Petrova    | BG      | Editor             | Main editor                           |
| `00000000-0000-0000-0001-000000000002` | Ivan Georgiev    | BG      | Reviewer           | Main reviewer                         |
| `00000000-0000-0000-0001-000000000003` | Maria Dimitrova  | BG      | Reviewer           | Second reviewer (non-assigned checks) |
| `00000000-0000-0000-0001-000000000004` | Andrei Popescu   | RO      | Editor             | Other country                         |
| `00000000-0000-0000-0001-000000000005` | Ioana Ionescu    | RO      | Reviewer           | Other country                         |
| `00000000-0000-0000-0001-000000000006` | Nikolai Stoyanov | BG      | Editor + Reviewer  | Separation of duties                  |
| `00000000-0000-0000-0001-000000000007` | Sofia Marin      | BG, RO  | Reviewer           | Multi-country reviewer                |

All names and data are fictional.

## Workflow

```
Draft --submit--> PendingReview --approve--> Approved --distribute--> Completed
                       |
                     return (comment required)
                       v
                   Returned --upload new version / submit--> PendingReview

Draft / PendingReview / Returned --cancel (reason required)--> Cancelled
```

## API

| Method | Path                                                  | Who                    |
|--------|-------------------------------------------------------|------------------------|
| POST   | `/api/v1/submissions` (multipart: `file`, `title`, `countryCode`) | Editor in country |
| GET    | `/api/v1/submissions?status=`                         | Any role, own countries |
| GET    | `/api/v1/submissions/{id}`                            | Any role in country    |
| PATCH  | `/api/v1/submissions/{id}` `{ title }`                | Editor (Draft/Returned) |
| POST   | `/api/v1/submissions/{id}/documents` (multipart: `file`) | Editor (Draft/Returned) |
| GET    | `/api/v1/submissions/{id}/documents`                  | Any role in country    |
| GET    | `/api/v1/submissions/{id}/documents/{version}/content`| Any role in country    |
| POST   | `/api/v1/submissions/{id}/submit` `{ reviewerId }`    | Editor                 |
| POST   | `/api/v1/submissions/{id}/approve` `{ comment? }`     | Assigned Reviewer      |
| POST   | `/api/v1/submissions/{id}/return` `{ comment }`       | Assigned Reviewer      |
| POST   | `/api/v1/submissions/{id}/distribute` `{ recipient }` | Editor                 |
| POST   | `/api/v1/submissions/{id}/cancel` `{ reason }`        | Editor                 |
| GET    | `/api/v1/submissions/{id}/history`                    | Any role in country    |
| GET    | `/api/v1/countries/{code}/reviewers`                  | Any role in country    |

Errors are returned as ProblemDetails: `400` validation, `401` no or unknown user, `403` wrong role or not the
assigned reviewer, `404` not found **or in another country**, `409` invalid state transition or concurrent update.

### Example walkthrough (curl)

```bash
API=http://localhost:5053/api/v1/submissions
EDITOR=00000000-0000-0000-0001-000000000001    # Elena Petrova, BG Editor
REVIEWER=00000000-0000-0000-0001-000000000002  # Ivan Georgiev, BG Reviewer

# 1. Editor creates a submission with document v1
ID=$(curl -s -H "X-User-Id: $EDITOR" -F "file=@decision.pdf" -F "title=Budget 2027" -F "countryCode=BG" $API | jq -r .id)

# 2. Editor submits it to the reviewer
curl -s -H "X-User-Id: $EDITOR" -H "Content-Type: application/json" -d "{\"reviewerId\":\"$REVIEWER\"}" $API/$ID/submit

# 3. Reviewer returns it for revision
curl -s -H "X-User-Id: $REVIEWER" -H "Content-Type: application/json" -d '{"comment":"Add the cost table"}' $API/$ID/return

# 4. Editor uploads v2 and resubmits; reviewer approves
curl -s -H "X-User-Id: $EDITOR" -F "file=@decision-v2.pdf" $API/$ID/documents
curl -s -H "X-User-Id: $EDITOR" -H "Content-Type: application/json" -d "{\"reviewerId\":\"$REVIEWER\"}" $API/$ID/submit
curl -s -H "X-User-Id: $REVIEWER" -H "Content-Type: application/json" -d '{}' $API/$ID/approve

# 5. Editor distributes
curl -s -H "X-User-Id: $EDITOR" -H "Content-Type: application/json" -d '{"recipient":"Regional office"}' $API/$ID/distribute

# History shows both review rounds and which version each action applied to
curl -s -H "X-User-Id: $EDITOR" $API/$ID/history | jq
```

## Design

```
src/
  Domain          Entities and the Submission state machine (no framework dependencies)
  Application     Use cases: load → authorize → call domain → audit → save; per-country authorization
  Infrastructure  EF Core (SQLite), seed data, local file blob storage
  Api             Controllers, header auth handler, exception → ProblemDetails mapping
```

- **The state machine lives in the `Submission` entity.** Controllers stay thin, and the rules can be unit tested
  without HTTP or a database.
- **Authorization is resource-based and done in the Application layer** (`SubmissionAccess`). Static
  `[Authorize(Roles=...)]` can't express "Editor *in this submission's country*". The assigned-reviewer check is
  repeated at decision time, so a reviewer who loses the role can no longer approve.
- **Data model.** `Submission.DocumentId` is a required reference to the **current** document version.
  `DocumentMetadata.SubmissionId` is a nullable back-reference. Creation works like this:
  1. Save the file to blob storage.
  2. In **one database transaction**: insert the document (`SubmissionId = null`), insert the submission pointing
     at it, then set the document's `SubmissionId`.

  Updating the document row there only fills in a reference; the snapshot content (file, hash, size, version)
  never changes. A new version follows the same idea: insert the document, then move `Submission.DocumentId` to it.
- **Snapshots and history.** Each upload creates a new `DocumentMetadata` row and a new blob (`FileMode.CreateNew`,
  never overwritten). Documents and blobs are never deleted, and their content never changes. Every audit entry
  stores the `DocumentId` it applied to, so the history shows which version was submitted, returned and approved.
- **Approved document** = `Submission.DocumentId` once the status is `Approved`/`Completed`. That's safe because
  document changes are rejected after approval (covered by tests).
- **Server-computed metadata.** SHA-256, size, version, upload time and content type (derived from the allowed
  extension) are computed by the server, never taken from the client.
- **Concurrency.** `Submission.RowVersion` is an optimistic concurrency token, refreshed on each save (SQLite has no
  native rowversion). A conflict returns `409`.

## Assumptions

- Roles are assigned per country. A user can hold both roles and several countries.
- Any Editor in the submission's country (not only the creator) may edit, submit, distribute or cancel it.
- Anyone with a role in a country can read all of that country's submissions, including drafts and
  submissions assigned to another reviewer.
- A user can't review their own submission, even if they also hold the Reviewer role (separation of duties).
- Every upload creates a new immutable version; the approved document is the latest version, locked after approval.
- Cancellation was added as a terminal state, allowed only **before** approval (an approved decision is an official record).
- The recipient is free text. No notification or delivery happens.
- Only PDF and DOCX up to 10 MB are accepted.
- Authentication is a development stand-in (header-based).

## Trade-offs

- **Two-way reference between Submission and Document.** It makes "current document" a direct lookup and lets the
  database enforce that a submission always has a document. The cost is a short window inside the creation
  transaction where `SubmissionId` is null, plus two or three saves per write instead of one. The alternative (only
  `Document.SubmissionId`, current = highest version) avoids the cycle but needs a query to find the current version.
- **The audit is the history source**, with no separate `ReviewRound` table. That means fewer tables and one place
  to look. Review rounds are reconstructed from the `Submitted → Returned/Approved` entries. A dedicated table would
  make review reporting easier.
- **Blob first, then database.** If the database step fails, the blob is orphaned but nothing references it. This is
  acceptable here; a periodic cleanup job would remove unreferenced blobs.
- **404 instead of 403 for other countries**, so the API doesn't reveal that a submission exists.
- **SQLite + `EnsureCreated`** for zero setup. Production would use SQL Server/PostgreSQL with EF migrations, and
  cloud blob storage (Azure Blob/S3) behind the same `IBlobStorage` interface.

## What I'd do next for production

Real OIDC authentication; cloud blob storage and malware scanning of uploads; EF migrations; pagination on lists;
a `ReviewRound` read model if reporting is needed; notifications on submit, return and approve; observability
(OpenTelemetry traces and metrics, structured logs); content-type sniffing instead of trusting file extensions.

## Bonus: AI-assisted document preparation (sketch)

Goal: help an Editor draft a decision document from an existing repository of PDF/DOCX files. Not implemented.

1. **Ingest.** Extract text from PDF/DOCX (for example PdfPig and OpenXML, or Azure Document Intelligence for scans),
   keep the source file, page and country as metadata.
2. **Index.** Chunk the text, create embeddings and store them in a vector index (pgvector or Azure AI Search),
   **filtered by country** so an Editor only retrieves documents from countries they have access to.
3. **Draft.** The Editor describes the decision; the tool retrieves relevant chunks and an LLM drafts the
   document from a template, **citing the source file and page** for each statement.
4. **Human in the loop.** The Editor reviews and edits the draft, then uploads it as a normal document version.
   The AI never submits or approves anything, so the existing workflow and audit stay unchanged.
5. **Safeguards.** PII redaction before indexing, logging of prompts and sources used for traceability, and
   clear labelling of AI-generated drafts.
