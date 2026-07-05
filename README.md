# Notification Service

A minimal .NET 10 Web API that validates, orchestrates, and forwards notification
requests (SMS, Viber, Push) to existing external provider services. It does not
send notifications itself — it's a thin dispatch layer with per-recipient
delivery tracking.

## Why it's built this way

The design deliberately avoids common enterprise patterns that don't earn
their keep here: no generic repositories, no CQRS/MediatR, no factory for
three known channels, no interfaces with a single implementation. Every
class exists because it does one concrete job.

- **Three explicit dispatch methods**, not one generic "send" — SMS/Viber
  are bulk (one HTTP call for the whole batch); Push is per-recipient (one
  call per user, dispatched concurrently). Forcing them through a shared
  abstraction would hide that difference instead of simplifying it.
- **Typed `HttpClient`s** (`SmsClient`, `ViberClient`, `PushClient`) via
  `HttpClientFactory` — pooled connections, one class per provider, no
  interface needed since each has exactly one implementation.
- **`SentNotificationsStore`** is a small Dapper-based class with two
  methods (`InsertAsync`, `InsertManyAsync`) — not a repository/unit-of-work
  layer, since there's exactly one table to write to.

## Project structure

```
NotificationService/
├── NotificationService.csproj
├── Program.cs                          # DI wiring
├── appsettings.json                     # Provider URLs + DB connection string
├── Controllers/
│   └── NotificationsController.cs       # POST /notifications/{sms,viber,push}
├── Models/
│   ├── NotificationRequest.cs           # Request DTO + validation
│   ├── Translation.cs
│   ├── NotificationResponse.cs          # Response DTO + per-recipient results
│   └── SentNotification.cs              # sent_notifications table row
├── Clients/
│   ├── SmsClient.cs                     # bulk, one call per request
│   ├── ViberClient.cs                   # bulk, one call per request
│   └── PushClient.cs                    # one call per recipient
├── Services/
│   └── NotificationDispatchService.cs   # orchestrates client + persistence per channel
├── Data/
│   └── SentNotificationsStore.cs        # Dapper inserts into sent_notifications
├── requests.http                        # sample requests (VS Code / Rider / VS)
└── sample-requests/                     # sample request bodies as plain JSON
    ├── sms-request.json
    ├── viber-request.json
    ├── push-request.json
    └── invalid-requests.json
```

## Running it

Requires the .NET 10 SDK.

```bash
dotnet restore
dotnet run
```

Update `appsettings.json` first with real values:

```json
{
  "NotificationProviders": {
    "Sms": "https://your-sms-provider/...",
    "Viber": "https://your-viber-provider/...",
    "Push": "https://your-push-provider/..."
  },
  "ConnectionStrings": {
    "Default": "Server=...;Database=...;..."
  }
}
```

The `sent_notifications` table is assumed to already exist (per the original
spec) with columns: `id, channel, notification_id, user_id, is_sent, timestamp`.

## API

### `POST /notifications/sms`
### `POST /notifications/viber`
### `POST /notifications/push`

**Request body** (same shape for all three; `phone` is only needed for
SMS/Viber):

```json
{
  "notificationId": "order-1001",
  "users": [
    { "userId": "5f8a1b2c-1111-4a2b-9c3d-000000000001", "phone": "+40712345678", "preferredLanguage": "en" },
    { "userId": "5f8a1b2c-1111-4a2b-9c3d-000000000002", "phone": "+40711111111", "preferredLanguage": "ro" }
  ],
  "translations": [
    { "language": "en", "subject": "Order Created", "message": "Your order was created." },
    { "language": "ro", "subject": "Comandă creată", "message": "Comanda a fost creată." }
  ]
}
```

- `notificationId` is optional — if omitted, the service generates one so all
  persisted rows for the request share the same id.
- Each user needs a valid `userId` (non-empty GUID) and a `preferredLanguage`.
  `phone` is only required to actually reach that user on SMS/Viber — a user
  missing it is skipped on those channels (see below) but is fine for Push.
- The message sent to each recipient is picked from `translations` by
  matching `preferredLanguage`. If no translation matches a user's preferred
  language, the service falls back to the first translation in the list and
  logs it — it does not fail that recipient outright.
- At least one recipient and at least one valid translation (non-empty
  `language` and `message`) are required, or the API returns `400`.

**Response body:**

```json
{
  "notificationId": "order-1001",
  "totalCount": 2,
  "successCount": 2,
  "failureCount": 0,
  "results": [
    { "recipientId": "5f8a1b2c-1111-4a2b-9c3d-000000000001", "isSent": true, "error": null },
    { "recipientId": "5f8a1b2c-1111-4a2b-9c3d-000000000002", "isSent": true, "error": null }
  ]
}
```

`recipientId` is always the recipient's `userId`.

- `200 OK` — at least one recipient succeeded.
- `400 Bad Request` — validation failed (see error message in the body).
- `502 Bad Gateway` — all recipients failed at the provider level, or an
  unhandled exception occurred while processing the request.

Try it with `requests.http` or the JSON bodies in `sample-requests/`.

## Delivery behavior per channel

| Channel | Dispatch                                                                 | DB rows written |
|---------|---------------------------------------------------------------------------|-----------------|
| SMS     | Recipients grouped by resolved language; one bulk call per language group | One row per recipient, sharing its group's call result |
| Viber   | Same grouping as SMS                                                       | Same as SMS |
| Push    | One call per recipient, sent concurrently, each with its own resolved translation | One row per recipient, written immediately after that individual call completes |

For SMS/Viber, recipients missing a `phone` are never sent to the provider —
they're recorded as a failed delivery locally (`"No phone number available."`)
without an HTTP call being made for them, and every other recipient in the
request is unaffected.

Push recipients are independent: if one fails (provider error or exception),
the rest continue unaffected, and the failure is logged with the recipient id
and error for troubleshooting.

## user_id note

Every recipient now always has a real `userId`, so `sent_notifications.user_id`
is populated directly from it on every channel — no more fallback needed for
phone-only recipients.

## Performance notes

This is a synchronous forwarding API — it's built to handle typical batch
sizes (tens to low hundreds of recipients per request) with low overhead:
async I/O throughout, pooled HTTP connections, and concurrent (not
sequential) push dispatch.

It is **not** built to handle very large batches (e.g. hundreds of thousands
of recipients) in a single synchronous request — that would need a
queue-backed background processing design (accept-and-return-202, worker with
bounded concurrency, batched DB writes, explicit rate-limit handling) rather
than the current request/response model. See conversation history for the
full breakdown if you're scaling toward that.

## Not yet verified

This was written without a .NET SDK available to compile it. The code
follows standard, current ASP.NET Core idioms, but run a `dotnet build`
before trusting it in anything real.
