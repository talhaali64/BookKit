# 📅 BookKit

**Self-hosted appointment booking** for salons, clinics, tutors, and any business that takes appointments — a public booking wizard for customers, an admin schedule for staff, and automated reminders. No per-seat SaaS fees; runs on a $5 box.

Built with **.NET 9, Blazor Server, EF Core (SQLite)** — REST API with Swagger alongside the UI, so it embeds into any existing site or process.

![Booking wizard](docs/booking-page.png)

## What it does

- **Public booking wizard** — service → staff → live availability → confirm. Slots come from each staff member's weekly schedule (work days + shift hours) minus existing bookings, with a configurable lead time and step (default: 15-min grid, 1-hour minimum notice).
- **Double-booking safe** — a booking is accepted only if its exact slot is still free *at write time*; shift bounds, lead time, and overlaps are re-checked in one place (`BookingService`).
- **Admin schedule** — per-staff day columns, booking list with one-click *Done / No-show / Cancel* (cancelling frees the slot immediately).
- **Reminders** — a background worker sends each confirmed booking one reminder when it enters the window (default 24 h before), delivered as webhook JSON (SMS/email gateway, Zapier, n8n) or logged in demo mode.
- **Services & staff manager** — edit offerings, prices, shift hours, and work days inline.

```mermaid
flowchart LR
    A[Customer picks<br/>service + staff + day] --> B[SlotCalculator<br/>shift − bookings − lead time]
    B --> C{Book slot}
    C -->|still free| D[(Confirmed booking)]
    C -->|taken meanwhile| E[409 — pick another]
    D --> F[ReminderWorker<br/>24h before]
    F --> G[Webhook → SMS / email / n8n]
```

## Quick start

```bash
git clone <this repo>
cd BookKit
dotnet run --project src/BookKit --urls http://localhost:5200
# → http://localhost:5200          (booking wizard + admin)
# → http://localhost:5200/swagger  (REST API)
```

Zero setup — the SQLite schema and a believable salon (4 services, 3 staff with different schedules, sample bookings) are seeded on first run.

### Docker

```bash
docker compose up --build
# → http://localhost:8080
```

### Deploy to Render (free)

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/talhaali64/BookKit)

One click → a live demo on Render's free tier, pre-seeded with a sample salon so the booking wizard works immediately.

## REST API

Everything the UI does is also an endpoint — full docs at `/swagger`:

| Method | Route | Purpose |
|---|---|---|
| `GET` | `/api/availability?serviceId=&staffId=&date=` | Free slots for a day |
| `POST` | `/api/bookings` | Book (409 + reason if the slot was just taken) |
| `GET` | `/api/bookings?from=&to=&status=` | Query bookings |
| `POST` | `/api/bookings/{id}/cancel` · `/complete` · `/no-show` | Lifecycle |
| `GET/POST/PUT` | `/api/services`, `/api/staff` | Catalog management |
| `GET` | `/api/health` | Health check |

Reminder webhook payload:

```json
{
  "booking_id": 5,
  "customer": "Ayesha Siddiqui",
  "phone": "+92 300 1234567",
  "service": "Haircut",
  "staff": "Bilal",
  "start_utc": "2026-06-13T11:00:00Z",
  "message": "Reminder: Ayesha Siddiqui, your 'Haircut' with Bilal is on Jun 13 at 11:00 UTC."
}
```

## Architecture notes

- **`SlotCalculator` is pure** — shift window, service duration, overlap and lead-time rules with an injected clock; the entire availability engine is unit-tested without a database.
- **One rule source** — the API and the Blazor UI both go through `BookingService`, so there is exactly one definition of "this slot is bookable".
- **Reminders are idempotent** — `ReminderSentAtUtc` guarantees one reminder per booking even across restarts.
- **SQLite + `EnsureCreated`** for zero-setup demos; swap the provider in one line for Postgres.

## Tests

```bash
dotnet test
# 12 tests: slot math (shift bounds, overlaps, lead time, day-off), booking rules
# (double-booking, cancel-frees-slot, past slots, validation)
```

## Tech stack

.NET 9 · ASP.NET Core · Blazor Server · EF Core 9 (SQLite) · Swashbuckle/Swagger · xUnit · Docker

---

*Portfolio project by Talha — backend & automation engineering. Extensions I can build per client: SMS gateways (Twilio/local providers), Google Calendar sync, deposits via Stripe, multi-location, customer time zones.*
