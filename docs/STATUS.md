# MeetSync — Implementation Status Tracker

> **Rule for Humans & AI Agents:** Update this file in every Pull Request.
> Legend: `[x]` Done (merged to `main`) | `[~]` In Progress | `[ ]` Not Started | `[!]` Blocked

**Last updated:** 2026-12-22

---

## Current Milestone: Phase 1 — Shared Contracts & ServiceDefaults

### Phase 0 — Foundation
- [x] `P0-01` Solution skeleton (18 projects), CPM (`Directory.Packages.props`), `global.json` (MTP) *(Area 1)*
- [x] `P0-02` F# `MeetSync.Domain.Core` (state machines, scheduling, pricing, `InteropFacade`) + `FsCheck` tests *(Area 1)*
- [x] `P0-03` Local Docker Compose infrastructure (PostgreSQL 19 + init roles/`btree_gist`, RabbitMQ 4.4, MinIO, Mailpit) *(Area 1)*
- [x] `P0-04` GitHub Actions CI (`ci.yml`), `main` Ruleset protection, `AGENTS.md` & implementation plan *(Area 1)*

### Phase 1 — Shared Contracts & Guardrails (Unblocks Parallel Work)
- [ ] `P1-01` `MeetSync.Contracts` (REST DTOs, RabbitMQ events, SignalR messages) *(Area 1 — review Area 2 & 3)*
- [ ] `P1-02` `MeetSync.ServiceDefaults` (Serilog, OpenTelemetry, `TimeProvider`, JWT/RBAC, HealthChecks, Brotli) *(Area 1)*
- [ ] `P1-03` `MeetSync.Architecture.Tests` (`NetArchTest` rules for E2 section 9.2) *(Area 1)*

### Phase 2 — Area 1 (Booking, Payments & Gateway)
- [ ] `A1-01` `BookingDbContext`, PG 19 migrations (`EXCLUDE USING gist`, `ON DELETE RESTRICT`, `outbox_messages`), 20-room seed
- [ ] `A1-02` Room Catalog CRUD, Technical Blocks (finite/indefinite) & Soft-Delete Retire (`FR-21`, `NFR-12`)
- [ ] `A1-03` Reservation hold `TX1`, Stripe Sandbox + Polly 8.9 (`2s/2x/CB30s/BH20`), `Idempotency-Key`, 3DS webhook `TX2` (`FR-07`, `NFR-06`, `NFR-10`, `NFR-11`)
- [ ] `A1-04` `RoomStatusHub` (SignalR), `OutboxPublisherWorker`, `BookingEventConsumer`, `PendingHoldExpirationWorker`, `BookingHealthProbe`
- [ ] `A1-05` `MeetSync.Gateway` (YARP 2.3 routing, JWT/RBAC, rate limiting, 15s stateless Health Aggregator for `FR-26`)

### Phase 2 — Area 2 (Identity, Access, Audit, Cleaning & Edge IoT)
- [ ] `A2-01` F# `AccessCrypto.fs` (Ed25519 + HKDF + `ts` HMAC <= 60s) + `FsCheck` tests (`NFR-13`)
- [ ] `A2-02` `AccessDbContext`, yearly partitioned audit table, `role_audit_writer` `INSERT`-only, Dapper `AppendOnlyAuditWriter` (`NFR-12`, `NFR-18`)
- [ ] `A2-03` FIDO2/WebAuthn auth (`fido2-net-lib`), JWT + refresh token rotation, GDPR pseudonymization, paged audit API (`FR-02`, `FR-25`, `NFR-03`)
- [ ] `A2-04` Digital Keys (`1 key = 1 user`), CRL management, `IoTDeviceGatewayHub` (SignalR WSS), `Access` Outbox/Inbox (`FR-11`, `NFR-02`)
- [ ] `A2-05` `MeetSync.Cleaning.Worker` (schema `cleaning`, RabbitMQ `Manual ACK`, Minimal API `:8083`, `FR-15`, `FR-16`, `FR-27`, Mailpit `INT-05`)
- [ ] `A2-06` `MeetSync.IoT.Abstractions`, `MeetSync.IoT.Controller` (SQLite WAL + `SemaphoreSlim`), `Adapters.Simulator` + Python 3.13 `iot-hardware-simulator`

### Phase 2 — Area 3 (Clients — Mobile & Web)
- [ ] `A3-01` `MeetSync.Client.Shared` (typed HTTP/SignalR clients, `Idempotency-Key`/`Retry-After`, shared Razor components)
- [ ] `A3-02` `MeetSync.Web` (WebAuthn JS, Stripe Elements 3DS, Tenant portal, Admin panels for `FR-21`, `FR-26`, `FR-27`)
- [ ] `A3-03` `MeetSync.App.MAUI` (FIDO2, SQLite `mobile_cache` + `server_clock_offset_ms`, `SecureStorage` AES-256, 30s offline QR, Cleaner UI `FR-16`)

### Phase 3 — Verification & Dockerization
- [ ] `P3-01` `MeetSync.Integration.Tests` (`Testcontainers` + `WireMock.Net` covering `NFR-06`, `NFR-07`, `NFR-10`, `NFR-11`, `NFR-12`, `NFR-18`)
- [ ] `P3-02` `MeetSync.LoadTests` (`NBomber` covering `NFR-01`, `NFR-02`, `NFR-03`, `NFR-05`)
- [ ] `P3-03` Multi-stage Dockerfiles for all services + `meetsync-pg-backup` container (`pgBackRest` → MinIO S3)

---

## ALB Verification Matrix (E2 Section 2.1)

| Requirement | Target Metric | Implementation Status | Verified By |
| :--- | :--- | :---: | :--- |
| **FR-02** | Passwordless FIDO2 auth + 3-role RBAC | `[ ]` | `A2-03`, `A3-02`, `A3-03` |
| **FR-07** | Room booking + Stripe payment (3DS/SCA) | `[ ]` | `A1-03`, `A3-02` |
| **FR-11** | Digital Key (online/offline QR) & door unlock | `[ ]` | `A2-01`, `A2-04`, `A2-06`, `A3-03` |
| **FR-15** | Auto 30-min cleaning window & task after payment | `[ ]` | `A1-04`, `A2-05` |
| **FR-16** | Cleaner early room release + live status update | `[ ]` | `A1-04`, `A2-05`, `A3-03` |
| **FR-21** | Technical blocks, soft-delete retire, audit view | `[ ]` | `A1-02`, `A2-03`, `A3-02` |
| **FR-26** | Diagnostics panel (DB, RMQ, IoT, Stripe) <= 30s | `[ ]` | `A1-05`, `A2-04`, `A3-02` |
| **NFR-02** | Door unlock reaction time <= 1.5s (p99) | `[ ]` | `P3-02` |
| **NFR-06** | Stripe outage <= 60s no cancel; 100% isolation | `[ ]` | `P3-01` |
| **NFR-12** | 5-year retention & integrity (retire + GDPR) | `[ ]` | `P3-01` |
| **NFR-13** | 100% reject QR > 60s or outside slot (NTP <= 1s) | `[ ]` | `A2-01`, `P3-01` |
