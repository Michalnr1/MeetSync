# MeetSync — Phased Implementation Plan

This document coordinates parallel development across the 3-person team (E2 Section 9.3.2) with strict priority on the **Architectural Baseline (ALB)**:
- **ALB Functional Requirements:** `FR-02`, `FR-07`, `FR-11`, `FR-15`, `FR-16`, `FR-21`, `FR-26`
- **ALB Non-Functional Requirements:** `NFR-02`, `NFR-06`, `NFR-12`, `NFR-13`

## Team Area Ownership (E2 Section 9.3.2)
- **Area 1 (Booking, Payments, Gateway & Infra):** `MeetSync.Domain.Core` (scheduling/pricing/states), `MeetSync.Booking.Service`, `MeetSync.Gateway`, `deploy/` Docker Compose, CI/CD.
- **Area 2 (Identity, Access, Audit, IoT & Cleaning):** `MeetSync.Domain.Core` (crypto Ed25519/HKDF/HMAC), `MeetSync.Access.Service`, `MeetSync.Cleaning.Worker`, `MeetSync.IoT.*`, `tools/iot-hardware-simulator` (Python 3.13).
- **Area 3 (Clients — Mobile & Web):** `MeetSync.Client.Shared` (RCL), `MeetSync.App.MAUI` (Blazor Hybrid + SQLite offline), `MeetSync.Web` (Blazor WebAssembly).

---

## Phase 0 — Repository, Domain Core (Booking) & Local Infrastructure
*Goal: Compilable .NET 11 monorepo, passing CI, running PG 19 + RabbitMQ 4.4, and F# booking core.*
- `P0-01` *(Area 1)* Solution structure (18 projects), CPM (`Directory.Packages.props`), `global.json` (MTP).
- `P0-02` *(Area 1)* F# `MeetSync.Domain.Core` (state machines, scheduling engine, pricing engine, C# `InteropFacade`) + `FsCheck` property tests.
- `P0-03` *(Area 1)* `deploy/docker-compose.yml` + `override` (PostgreSQL 19 with `btree_gist` & 6 roles, RabbitMQ 4.4, MinIO S3, Mailpit).
- `P0-04` *(Area 1)* `.github/workflows/ci.yml`, `main` branch protection ruleset, `AGENTS.md`, `IMPLEMENTATION_PLAN.md`, `STATUS.md`.

---

## Phase 1 — Shared Contracts, ServiceDefaults & Architecture Guardrails (Sync Point)
*Goal: Lock down shared REST DTOs, RabbitMQ event schemas, SignalR contracts, and cross-cutting defaults so Areas 1, 2, and 3 can work in parallel with zero merge conflicts.*

- `P1-01` *(Area 1 + review from Area 2 & 3)* **`MeetSync.Contracts`:**
  - RabbitMQ integration events:
    - From `Booking`: `ReservationConfirmedEvent` (includes `CleaningSlotId`), `ReservationCancelledEvent`, `RoomBlockedEvent`, `RoomRetiredEvent`
    - From `Cleaning`: `CleaningCompletedEarlyEvent`, `AccessGrantRequestedEvent`, `AccessGrantRevokedEvent`
    - From `Access`: `CleanerAvailabilityChangedEvent`, `UserContactSyncedEvent`
  - SignalR contracts: `RoomStatusChangedMessage`, IoT hub commands (`UnlockDoorCommand`, `CrlUpdateMessage`, `IoTHeartbeatMessage`, `IoTAuditBatchMessage`).
  - Core REST DTOs for Rooms, Reservations, Payments (`client_secret`, `Retry-After`), Digital Keys, Audit Log (paged 50/page), Cleaning Tasks, Diagnostics (`FR-26`).
- `P1-02` *(Area 1)* **`MeetSync.ServiceDefaults`:**
  - Serilog structured logging + `CorrelationId` middleware, OpenTelemetry, `TimeProvider.System` registration (UTC), JWT Bearer + RBAC policies (`Tenant`, `CleaningStaff`, `Administrator`), standardized `/health/live` & `/health/ready`, Brotli/Gzip response compression.
- `P1-03` *(Area 1)* **`MeetSync.Architecture.Tests` (`NetArchTest`):**
  - Automated rules verifying: zero cross-service references in `Backend`, pure `MeetSync.Domain.Core`, `Application` independent of `Infrastructure.*`/`Api`, HAL DIP in `EdgeIoT`.

---

## Phase 2 — Parallel Vertical Slices (ALB Core Implementation)
*Goal: Each area independently implements its services/clients against `MeetSync.Contracts`.*

### Area 1 — `MeetSync.Booking.Service` & `MeetSync.Gateway`
- `A1-01` **Booking Persistence (`Infrastructure.Persistence`):** EF Core 11 `BookingDbContext` for schema `booking`, initial migration (`role_migrator`), `EXCLUDE USING gist` on `sloty_czasowe`, `ON DELETE RESTRICT`, soft-delete global query filter (`status != 'Wycofana'`), `outbox_messages`, optimistic concurrency (`wersja_wspolbieznosci`), seed data for 20 conference rooms.
- `A1-02` **Room Catalog, Technical Blocks & Soft Delete (`FR-21`, `NFR-12`):** `RoomCatalogController`, `BookingOrchestrator` (CRUD rooms/pricing, finite & indefinite technical blocks, colliding reservation cancellation + refund trigger, soft-delete retire).
- `A1-03` **Reservation Flow, Stripe Sandbox & Polly 8.9 (`FR-07`, `NFR-06`, `NFR-10`, `NFR-11`):**
  - `ReservationPaymentController` (`Idempotency-Key` 10-min uniqueness, `TX1` 2-slot GIST hold `Pending` 5 min → `HTTP 409` on collision).
  - `StripePaymentGatewayClient` with Polly 8.9 (`Timeout 2s`, `Retry 2x`, `Circuit Breaker 30s`, `Bulkhead 20`) returning `HTTP 202` + `client_secret` or `HTTP 503` + `Retry-After: 15`.
  - `StripeWebhookEndpoint` (HMAC-SHA256 `Stripe-Signature` verification → `TX2` `Confirmed` + `Potwierdzenie` + `Outbox`).
- `A1-04` **Realtime, Outbox & Workers (`FR-15`, `FR-16`, `NFR-01`, `NFR-07`):**
  - `RoomStatusHub` (SignalR push `<= 1.0s`), `OutboxPublisherWorker` (`FOR UPDATE SKIP LOCKED`), `BookingEventConsumer` (`CleaningCompletedEarly` releases GIST slot), `PendingHoldExpirationWorker` (cleans expired `Pending` holds > 5 min every 30s), `BookingHealthProbe` (DB + RMQ + Stripe CB state).
- `A1-05` **API Gateway (`MeetSync.Gateway`, `FR-26`, `NFR-19`):**
  - YARP 2.3 routes (REST + SignalR WebSockets + Stripe webhook + IoT WSS), JWT validation, rate limiting (`100 req/s/IP`), stateless `HealthAggregatorBackgroundService` (15s RAM cache, `/api/diagnostics/health`).

### Area 2 — Crypto F#, `MeetSync.Access.Service`, `MeetSync.Cleaning.Worker` & Edge IoT
- `A2-01` **F# Digital Key Crypto (`MeetSync.Domain.Core`):** Add `AccessCrypto.fs` + `InteropFacade` methods: Ed25519 signing/verification of `Access Grant` (without `KeySecret`), `HKDF(RoomMasterKey, KeyId)`, QR payload `HMAC-SHA256(KeySecret, KeyId || ts)` with strict `0 <= nowUtc - ts <= 60s` (±1s) validation + `FsCheck` tests proving 100% rejection (`NFR-13`).
- `A2-02` **Access & Audit Persistence:** EF Core 11 `AccessDbContext` for schema `access_audit`, yearly range-partitioned `wpisy_rejestru_zdarzen_dostepu` with `(kod_sali, znacznik_czasu_utc DESC)` index, SQL migration revoking `UPDATE`/`DELETE` and granting `INSERT`-only to `role_audit_writer` (`NFR-12`, `NFR-18`), `AppendOnlyAuditWriter` (Dapper/Npgsql), `outbox_messages`, `inbox_processed_events`.
- `A2-03` **FIDO2/WebAuthn Auth, RBAC & GDPR (`FR-02`, `FR-25`, `NFR-14`, `NFR-15`):** `AuthFido2Controller` (`fido2-net-lib`, JWT RS256/EdDSA 15 min + rotated `RefreshToken`), dev/test fallback credential helper for automated tests, GDPR pseudonymization (`FR-25`), `AuditDiagnosticsController` (paged 50/page + Brotli `<= 800ms`, `NFR-03`).
- `A2-04` **Digital Keys, CRL & IoT Hub (`FR-11`, `NFR-02`):** `DigitalKeyUnlockController`, `AccessPolicyAndKeyService`, `IoTDeviceGatewayHub` (SignalR WSS: remote unlock, CRL push, audit ingestion, 15s heartbeat tracking), `AccessOutboxPublisherWorker` & `AccessEventConsumer`.
- `A2-05` **Cleaning Worker (`MeetSync.Cleaning.Worker`, `FR-15`, `FR-16`, `FR-27`, `NFR-07`, `NFR-08`):** EF Core 11 `CleaningDbContext` (schema `cleaning`, `outbox_messages`, `inbox_processed_events`, `cleaner_availability_cache`, `notification_recipients_cache`), RabbitMQ consumer (`Manual ACK`, `prefetch_count = 10`), Minimal API on port `8083` (`complete-early`, cleaner presence), MailKit SMTP sender to Mailpit (`INT-05`).
- `A2-06` **Edge IoT Controller & Python 3.13 Hardware Simulator (`CA-02`, `FR-11`, `NFR-02`, `NFR-09`, `NFR-13`):**
  - `MeetSync.IoT.Abstractions` (`IDoorLockActuator`, `IQrReaderAdapter`, `IFeedbackIndicator`).
  - `MeetSync.IoT.Controller` (`EdgeQrAccessValidator` < 50ms, `DoorLockCoordinator` with `SemaphoreSlim(1,1)`, SQLite `meetsync_iot_edge.db3` WAL + `synchronous=FULL`, `SignalRUpstreamClient`, `HeartbeatWorker`, `AuditSyncWorker`).
  - `MeetSync.IoT.Adapters.Simulator` + `tools/iot-hardware-simulator/` (Python 3.13 FastAPI/WebSockets simulating 20 doors, QR scanning, LEDs, latch state, and fault injection).

### Area 3 — `MeetSync.Client.Shared`, `MeetSync.Web` & `MeetSync.App.MAUI`
- `A3-01` **Shared UI & API Clients (`MeetSync.Client.Shared`):** Typed HTTP clients (with automatic `Idempotency-Key` generation & `Retry-After` handling for `NFR-06`), SignalR `RoomStatusClient`, platform abstractions (`ISecureKeyStore`, `IFido2Client`, `IOfflineStore`), shared Razor components (Room Catalog, Room Schedule grid in local TZ converted from UTC, Booking form).
- `A3-02` **Blazor Web App (`MeetSync.Web`):**
  - `Browser.Interop`: WebAuthn JS Interop (`FR-02`), Stripe Elements 3DS JS Interop (`FR-07`).
  - `Pages.Tenant`: Room search, booking + 3DS payment flow, reservation list.
  - `Pages.Admin`: Room CRUD / soft-delete retire & Technical Blocks (`FR-21`), paged 5-year Access Audit Log (`NFR-03`), Cleaning Staff availability (`FR-27`), Diagnostics Dashboard refreshing every 15s (`FR-26`, `NFR-19`).
- `A3-03` **MAUI Blazor Hybrid App (`MeetSync.App.MAUI`):**
  - `Platform.Auth` (FIDO2/Passkeys / Windows Hello), `Offline.Storage` (`meetsync_mobile_offline.db3` SQLite WAL + `server_clock_offset_ms` + `OS SecureStorage` AES-256 + 24h sync guard `RB-28`).
  - `Offline.Qr` (`PeriodicTimer` 30s calling F# `DomainFacade` for dynamic QR code generation `NFR-09`, `NFR-13`).
  - `Views.Hybrid`: Tenant mobile key (online unlock + offline QR) & Cleaning Staff task list + early room release (`FR-16`).

---

## Phase 3 — End-to-End Integration, NFR Verification & Full Dockerization
*Goal: Prove all 7 ALB FRs and 4 ALB NFRs with automated tests and single-command Docker startup.*

- `P3-01` *(Area 1 + Area 2)* **Integration Tests (`MeetSync.Integration.Tests` with `Testcontainers` + `WireMock.Net`):**
  - `NFR-06`: Simulate Stripe 503/timeout for 45s → verify reservation stays `Pending` (not cancelled) and `Access`/`Cleaning`/`Admin` stay 100% available.
  - `NFR-10` & `NFR-11`: 50 concurrent booking requests for the same slot → exactly 1 succeeds, 49 get `HTTP 409`; repeated `Idempotency-Key` creates only 1 payment.
  - `NFR-12` & `NFR-18`: Soft-delete room + GDPR anonymize user → history preserved; verify `role_audit_writer` gets PostgreSQL permission error on `UPDATE`/`DELETE`.
  - `NFR-07` & `NFR-08`: Stop `Cleaning.Worker`, confirm booking, restart worker → cleaning task created with zero message loss.
- `P3-02` *(Area 1 + Area 2)* **Load & Latency Tests (`MeetSync.LoadTests` with `NBomber`):**
  - Measure `NFR-01` (SignalR <= 1.0s), `NFR-02` (Door unlock p99 <= 1.5s), `NFR-03` (Audit page 50/100k <= 800ms), `NFR-05` (50 req/s booking spike).
- `P3-03` *(Area 1 + Area 2 + Area 3)* **Production Multi-Stage Dockerfiles & Backup Agent:**
  - Dockerfiles (`aspnet:11.0-alpine`, non-root user `app`) for `gateway`, `booking`, `access`, `cleaning`, `web`, `iot-controller`, and Python simulator.
  - Add `meetsync-pg-backup` container (`pgBackRest` + `supercronic` → MinIO S3 in dev) to `deploy/docker-compose.yml`.

---

## Phase 4 — Post-ALB Enhancements (Stretch Goals if Time Permits)
- `P4-01` Reservation extension (`FR-08`) & tenant self-cancellation with refund (`FR-09`).
- `P4-02` Issue reporting with photo upload (`FR-18`), 2nd cleaner call (`FR-19`), and 5-minute access expiry push reminders (`FR-12`).
- `P4-03` Raspberry Pi GPIO adapter (`MeetSync.IoT.Adapters.Gpio`) physical demo.