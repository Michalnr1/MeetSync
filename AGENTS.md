# AGENTS.md — MeetSync Engineering & Architecture Guide

This repository implements **MeetSync**, a distributed conference room booking, digital access control, and cleaning orchestration system.
The binding architectural specification is located in `docs/` (`E2 - MeetSync.pdf`). Always check `docs/IMPLEMENTATION_PLAN.md` and `docs/STATUS.md` before starting any task.

## 1. Tech Stack & Runtime Versions
- **Platform:** .NET 11 (`net11.0`), **C# 15** (services, UI, Edge IoT), **F#** (`MeetSync.Domain.Core` & property tests).
- **Database:** PostgreSQL 19 (`meetsync_db`) with 3 isolated schemas (`booking`, `access_audit`, `cleaning`) + SQLite 3 (`meetsync_mobile_offline.db3` in MAUI, `meetsync_iot_edge.db3` in IoT).
- **Messaging:** RabbitMQ 4.4 (`durable` queues, `Manual ACK`, `Dead Letter Queue`, `prefetch_count = 10`).
- **Gateway & Realtime:** YARP 2.3 (`MeetSync.Gateway`), ASP.NET Core SignalR (WebSockets/WSS — **NO MQTT**).
- **Clients:** `.NET 11 MAUI Blazor Hybrid` (`MeetSync.App.MAUI`), `Blazor WebAssembly Standalone` (`MeetSync.Web`), shared RCL (`MeetSync.Client.Shared`).
- **External Hardware Simulator:** Python 3.13 in `tools/iot-hardware-simulator/` (communicating over `INT-02` with `MeetSync.IoT.Adapters.Simulator`).
- **Testing:** `xUnit v3` (`xunit.v3.mtp-v2`) running on `Microsoft.Testing.Platform`, `FsCheck.Xunit.v3`, `Testcontainers`, `WireMock.Net`, `NetArchTest.Rules`, `NBomber`.

## 2. Hard Architectural Invariants (NEVER Violate)
1. **Database-per-Service Isolation (`ADR-01`):**
   - `MeetSync.Booking.Service`, `MeetSync.Access.Service`, and `MeetSync.Cleaning.Worker` MUST NOT reference each other as project references and MUST NOT query each other's PostgreSQL schemas.
   - Each service connects using its own least-privilege role (`role_booking`, `role_access_app`, `role_audit_writer`, `role_cleaning`).
   - All EF Core 11 migrations run under `role_migrator`.
   - Npgsql connection pool limit: **max 25 connections per service instance** (`max_connections = 200` in PG 19).
2. **Functional Core, Imperative Shell (`ADR-02`):**
   - `MeetSync.Domain.Core` (F#) MUST have **zero** project references and **zero** I/O, EF Core, ASP.NET Core, HTTP, or system-clock dependencies.
   - Current UTC time MUST be obtained in C# via `TimeProvider.GetUtcNow()` and passed explicitly as `DateTimeOffset` to F# functions.
   - C# code MUST call F# exclusively through the CLS-compliant facade in `MeetSync.Domain.Core.Interop`.
3. **Strict UTC Everywhere (`NFR-20`):**
   - Store and validate all timestamps in UTC (`TIMESTAMPTZ` in PostgreSQL, ISO-8601 `Z` in JSON/SQLite). Local timezone conversion happens ONLY in UI presentation layers.
4. **Zero Double-Booking & Two Short Transactions (`ADR-05`, `ADR-07`, `NFR-10`):**
   - Booking creates **two** active slots atomically in `booking.sloty_czasowe` (`Booking` + 30-min `CleaningBuffer`) guarded by `EXCLUDE USING gist (kod_sali WITH =, przedzial WITH &&) WHERE (czy_aktywny = true)`.
   - Never hold a DB transaction open while calling Stripe API. Use `TX1 (COMMIT: Pending, 5-min hold)` → `Stripe PaymentIntent (Polly)` → `3DS/SCA on client` → `Stripe Webhook` → `TX2 (COMMIT: Confirmed + Outbox)`.
   - Polly 8.9 Stripe pipeline: `Timeout = 2s`, `Retry <= 2` (`0.5s`, `1.0s` + jitter), `Circuit Breaker` (50% / 30s / min 4 req → open 30s, `HTTP 503` + `Retry-After: 15`), `Bulkhead = 20`.
5. **No Dual Write (`NFR-07`):**
   - Every service that publishes RabbitMQ events (`Booking`, `Access`, `Cleaning`) MUST use its schema's `outbox_messages` table inside the same ACID transaction as the state change, and every consumer MUST deduplicate via `inbox_processed_events` + `Manual ACK`.
6. **5-Year Retention & Append-Only Audit (`ADR-06`, `NFR-12`, `NFR-18`):**
   - Retiring a room uses soft delete (`status = 'Wycofana'`, never SQL `DELETE`). All business FKs use `ON DELETE RESTRICT`.
   - `access_audit.wpisy_rejestru_zdarzen_dostepu` is range-partitioned by year and written EXCLUSIVELY via `role_audit_writer` (`INSERT`-only; no `UPDATE`/`DELETE`).
   - GDPR account deletion (`FR-25`) pseudonymizes PII columns in `konta_uzytkownikow` and deletes FIDO2 credentials & push tokens without breaking audit history.
7. **Offline QR Security (`ADR-04`, `NFR-09`, `NFR-13`):**
   - `1 DigitalKey = 1 UserAccount`.
   - `Access Grant` (`{KeyId, UserId, Role, RoomId, ValidFromUTC, ValidToUTC}`) is signed with Ed25519 and **NEVER contains `KeySecret`**.
   - `KeySecret = HKDF(RoomMasterKey, KeyId)`. Mobile QR payload contains signed `Access Grant + ts (UTC adjusted by serverClockOffset) + HMAC-SHA256(KeySecret, KeyId || ts)`.
   - IoT controller accepts a QR code ONLY when `0 <= nowUtc - ts <= 60s` (±1s tolerance), within `[ValidFromUTC, ValidToUTC]`, and not in `local_crl_entries`.
8. **IoT Hardware Abstraction (`CA-02`):**
   - `MeetSync.IoT.Abstractions` defines `IDoorLockActuator`, `IQrReaderAdapter`, `IFeedbackIndicator`.
   - Adapters (`Simulator`, `Gpio`) depend ONLY on `MeetSync.IoT.Abstractions`. Only `MeetSync.IoT.Controller` (`Host`) acts as Composition Root.
   - Protect physical door latch actuation with `SemaphoreSlim(1, 1)`.

## 3. Code & Repository Conventions
- **Language:** All code, identifiers, SQL objects/migrations comments, XML docs, commit messages, and PR descriptions MUST be in **English**.
  - *Note on DB column names:* Match the snake_case schema defined in `E2` section 8.2 (or consistently map C# English entity properties to E2 SQL column names via EF Core `HasColumnName`).
- **Central Package Management:** Manage ALL NuGet versions in `Directory.Packages.props`. Never add `Version="..."` to `.csproj` or `.fsproj`.
- **Internal Namespaces / Folders:** Follow the exact package structure from `E2` sections `9.2.2`–`9.2.8` (`Host`, `Api`/`Endpoints`, `Application`, `Workers`, `Infrastructure.*`, etc.). `Application` MUST NOT depend on `Infrastructure.*` or `Api`.
- **Zero Warnings in Release:** `TreatWarningsAsErrors` is enabled in Release builds for all non-MAUI projects.

## 4. Build & Test Commands
Due to a .NET 11 SDK issue with `dotnet test --solution` and MAUI projects, always run tests per project:
```powershell
dotnet test --project tests/MeetSync.Domain.Core.Tests/MeetSync.Domain.Core.Tests.fsproj
dotnet test --project tests/MeetSync.Architecture.Tests/MeetSync.Architecture.Tests.csproj
dotnet test --project tests/MeetSync.Integration.Tests/MeetSync.Integration.Tests.csproj
```

Local infrastructure (PostgreSQL 19, RabbitMQ 4.4, MinIO S3, Mailpit):

```powershell
docker compose -f deploy/docker-compose.yml -f deploy/docker-compose.override.yml --env-file deploy/.env up -d
```

## 5. Git Workflow & Status Tracking

* **Branching:** Never commit directly to `main`. Use the following naming convention:
  * `feat/<scope>-<short-desc>`
  * `fix/<scope>-<short-desc>`
  * `chore/<scope>-<short-desc>`
* **Pull Requests:** Every PR **MUST** pass CI checks (`Build & Test (.NET 11)` + `Validate Docker Compose`) and be reviewed by another team member.
* **Status Tracking:** Before opening a PR, update `docs/STATUS.md` to mark completed tasks (`[x]`) or in-progress tasks (`[~]`) and note any contract changes.