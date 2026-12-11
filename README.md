# ClassMate

Sheridan College, **PROG30000 — Enterprise Software Systems, Group 2**.

ClassMate helps students connect through their semester courses. Students register with an approved institutional email domain, enroll in courses and use course chats. Admins manage accounts and courses and can archive chats early.

## Team contributions

| Member | Main contribution |
|---|---|
| [Farhaan Qaisar Usmani](https://github.com/FarhaanQaisarUsmani-personal) | Initial solution setup; registration, login/logout, profiles, Identity/session integration, user administration, enrollment and Courses MVC page; dashboard, Admin course interface and development catalog. |
| [Ariston Philip Michael](https://github.com/ariston-michael) | Shared entities/relationships, Identity-compatible `AppDbContext`, SQLite, initial migrations/seeds, institution/domain/semester/course administration APIs, personal/course deadline APIs, catalog services, validation/security helpers and representative controller tests; team integration and corrections. |
| [Artem Kotliar](https://github.com/NotRyuzaki01) | Course conversation services/APIs and MVC chat interface; message persistence, membership checks, default-chat/concurrent-message handling, semester-end read-only chats and Admin archiving. |
| [Joseph Thomas](https://github.com/dragosaber) | MVC page implementation, design and CSS styling for landing, login/logout, registration, authentication, profile, courses, chats and administration; multiple shared layouts and responsive presentation. |

The commit history retains each member's original commits. Contributions overlap where teammates integrated or corrected shared code.

## Implemented scope

- Registration with approved-domain checks, login/logout, editable display names and profiles.
- Semester/course selection, enrollment/withdrawal and institution-specific enrollment limits.
- Dashboard with enrolled courses, conversation counts and upcoming personal/course deadlines.
- Course chats with saved messages, Send/Refresh, and semester-end or Admin-triggered archiving.
- Admin account listing/Student disabling and course create/edit/delete screens.
- Protected institution, email-domain, semester, course and deadline APIs.

**Scope limits:** classmate discovery and dedicated deadline create/edit/delete screens are not implemented. Deadline APIs and dashboard deadline summaries are available. SignalR, private/direct chats, separate groups and message moderation are excluded by team agreement. Email-domain checks and “verified” mockup labels do not confirm mailbox ownership.

## Architecture

The existing solution follows the classroom Northwind client/API pattern. MVC returns HTML and calls the API; API services enforce business rules and access SQLite. Separate applications keep page rendering and backend rules apart, but both must run.

```mermaid
flowchart TD
    Browser[Browser: Razor forms and HTML] --> MVC[MVC controllers]
    MVC --> Client[Client services and HttpClient]
    Client -->|HTTPS and JSON DTOs| API[Web API controllers]
    API --> Services[Service interfaces and implementations]
    Services --> Context[AppDbContext and Identity]
    Context --> DB[(SQLite)]
```

| Project | Responsibility |
|---|---|
| `ClassMate` | ASP.NET Core MVC, Razor views, ViewModels, CSS/JavaScript and HTTP client services. |
| `ClassMate-API` | ASP.NET Core Web API, DTOs/services, Identity, EF Core 8 context, SQLite and migrations. |
| `ClassMate.Tests` | MSTest/Moq controller tests and SQLite-backed registration/migration checks. |

### Authentication and request protection

The API authenticates with an Identity cookie. MVC stores that cookie in each user's server-side session and forwards it in HTTPS requests; the normal MVC browser flow does not expose the API cookie to the browser. Session state alone is not authentication. MVC form posts and API state-changing requests validate their respective antiforgery tokens. There is no JWT/bearer authentication.

API authentication cookies and MVC sessions use 30-minute inactivity settings. Session/authentication cookies are `HttpOnly`, `Secure` and `SameSite=Strict`. MVC sessions and API authentication tickets are held in memory, so restarting an application can require signing in again.

## Shared database

All ten application entities use one `AppDbContext : IdentityDbContext<ApplicationUser>`. Identity adds its own user/role tables. The diagram shows the main relationships; repeated institution foreign keys and Identity support tables are omitted.

```mermaid
erDiagram
    Institution ||--o{ InstitutionEmailDomain : approves
    Institution ||--o{ ApplicationUser : contains
    Institution ||--o{ Semester : offers
    Semester ||--o{ Course : contains
    ApplicationUser ||--o{ Enrollment : has
    Course ||--o{ Enrollment : has
    Institution ||--o{ Conversation : scopes
    Course o|--o{ Conversation : links
    ApplicationUser ||--o{ ConversationParticipant : joins
    Conversation ||--o{ ConversationParticipant : includes
    Conversation ||--o{ Message : contains
    ConversationParticipant ||--o{ Message : sends
    ApplicationUser ||--o{ Deadline : owns
    Semester ||--o{ Deadline : contains
    Course o|--o{ Deadline : links
```

Important rules:

- Email domains are unique. Removing an approved domain blocks new registrations using it; email format/domain validation does not prove ownership.
- Enrollment uses the composite key `UserId + CourseId`. Semester limits come from the institution; seeded values are Sheridan 7, Humber 6 and Seneca 5 and are illustrative project settings.
- A course belongs to an institution and semester. At most one default chat is allowed per course; the chat is created when needed. Other conversation structures are not implemented as workflows.
- Current course enrollment is required to read/send messages. Withdrawal removes access. Missing chats return API `404`; nonmembers receive `403`, which MVC displays as `404` for chat details.
- Messages contain 1–4000 characters. Semester-ended/Admin-archived chats reject new sends; already-started sends may finish under the team's accepted rule.
- Personal deadlines are private to their owner. Course deadline reads require the appropriate institution/enrollment access; course modifications remain Admin-only provisionally.
- Admins may disable Student accounts, but not themselves or other Admins. Referenced records cannot be deleted when that would break relationships.
- Anonymous protected API requests return `401`; insufficient roles return `403`. Protected MVC pages redirect anonymous users to login.

## Run locally

Install the **.NET 8 SDK**. From the repository root:

```sh
dotnet tool restore
dotnet restore ClassMate.sln
dotnet build ClassMate.sln
dotnet ef database update --project ClassMate-API
dotnet dev-certs https --trust
```

Run the applications in **two separate terminals**:

```sh
# Terminal 1: API
dotnet run --project ClassMate-API --launch-profile https
```

```sh
# Terminal 2: MVC
dotnet run --project ClassMate --launch-profile https
```

- Website: https://localhost:7267
- API: https://localhost:7126; Swagger: https://localhost:7126/swagger in Development.
- Default database: `ClassMate-API/classmate.db`. Each teammate uses a separate local file and the same committed migration history. Never commit SQLite files or credentials.
- The HTTPS certificate must be trusted for MVC's API calls. Stop each terminal with Ctrl+C.
- Visual Studio users can select the shared **ClassMate — API + MVC** launch profile. Rider users can create a local compound configuration for the two HTTPS profiles. `Start-ClassMate.ps1` is an optional Windows-specific published-app launcher, not required for the commands above.

### Seeds and optional development data

Migrations supply Student/Admin roles, three institutions, approved domains, four semesters and four initial course offerings. They seed no user credentials or messages.

Development API startup automatically applies pending migrations. If startup creates a new database, it also imports the shared development catalog. To import that catalog into an existing database, stop the API and run:

```sh
dotnet run --project ClassMate-API --launch-profile https -- --DevelopmentDemo:ImportCourseCatalog=true
```

This adds missing catalog offerings without overwriting existing ones; a fresh catalog has **18 offerings**. Return to the normal launch command afterwards. The larger locally prepared demo dataset, accounts, messages and private login sheet are not distributed by migrations or this import.

### Optional local Admin account

Before starting the Development API, set a strong password of your own using local user secrets:

```sh
dotnet user-secrets set "DevelopmentDemo:AdminPassword" "<your-own-strong-password>" --project ClassMate-API
```

Development startup creates `admin@classmate.test` through Identity if it does not already exist. Sign in through MVC with your chosen password. Existing account passwords/roles are preserved; an existing non-Admin account with that email is not promoted. No Admin is created when no password is configured. This setup runs only in Development.

Students register through the website using an approved domain, such as `@sheridancollege.ca` for the seeded Sheridan configuration. Admin provisioning is separate from student registration.

## Verification

```sh
dotnet test ClassMate.sln
```

Last verified on **10 December 2026**: build completed with zero warnings/errors; all **26 tests passed**. The suite contains mocked controller tests and real SQLite registration/migration checks; it is not a full browser/authentication test suite.

The integrated version also passed 106 API/MVC/dashboard/Admin assertions using disposable SQLite and genuine login/antiforgery flows. All seven migrations applied, no pending model changes or foreign-key violations were found, and development catalog import was checked for repeatability. These are recorded verification results, not an additional committed test suite. Final team browser rehearsal and cross-platform setup checks remain; the Windows launcher was not executed during macOS verification.
