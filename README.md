# MyFirstMVC

An ASP.NET Core MVC (.NET 10) web application for browsing developer courses and initiating online course enrollment payments using the **Kashier Payment Gateway** in **TEST mode**.

This project is built incrementally. **Milestone 1** is currently implemented: displaying courses, resolving course prices strictly on the backend, creating a Kashier test payment session, and redirecting the user to Kashier's hosted checkout page.

---

## 1. Technologies & Dependencies

### Backend
- **.NET 10 (`net10.0`)** — ASP.NET Core MVC (`Microsoft.NET.Sdk.Web`)
- **ASP.NET Core DI & `IHttpClientFactory`** — Typed `HttpClient` registration for `KashierService`
- **`System.Text.Json`** — JSON serialization (`JsonContent.Create`) and response parsing (`JsonDocument`)
- **ASP.NET Core User Secrets** — Local secret storage (`UserSecretsId` configured in `MyFirstMVC.csproj`)
- **Entity Framework Core packages** (`Microsoft.EntityFrameworkCore.SqlServer` `10.0.1`, `Microsoft.EntityFrameworkCore.Tools` `10.0.1`) — Referenced in `MyFirstMVC.csproj` for future database persistence; **not yet wired to a `DbContext`** (course data is currently served from an in-memory catalog).

### Frontend & UI
- **Razor Views (`.cshtml`)** with **Bootstrap 5** (`wwwroot/lib/bootstrap`) and **jQuery** (`wwwroot/lib/jquery`)
- **Inter** font (loaded from Google Fonts in `Views/Shared/_Layout.cshtml`)
- **Stripe-inspired CSS Design Tokens** (`wwwroot/css/design-tokens.css` & `wwwroot/css/site.css`)

### External API
- **Kashier v3 Payment Sessions API (TEST environment)**: `POST https://test-api.kashier.io/v3/payment/sessions`

---

## 2. Project Structure

```text
MyFirstMVC/
├── Controllers/
│   ├── CoursesController.cs      # Serves the /Courses catalog page
│   ├── HomeController.cs         # Serves / (Home), /Home/Privacy, and /Home/Error
│   └── PaymentsController.cs     # Handles POST /Payments/Checkout and GET /Payments/Return
├── Models/
│   ├── Course.cs                 # Course entity (Id, Name, Description, Instructor, ImageUrl, Price)
│   └── ErrorViewModel.cs         # Standard MVC error view model
├── Properties/
│   └── launchSettings.json       # Local development profiles (http://localhost:5127, https://localhost:7294)
├── Services/
│   ├── CourseService.cs          # In-memory course catalog and server-side price lookup
│   └── KashierService.cs         # Typed HttpClient service for creating Kashier TEST payment sessions
├── Views/
│   ├── Courses/
│   │   └── Index.cshtml          # Course cards grid with Enroll Now POST forms
│   ├── Home/
│   │   ├── Index.cshtml          # Landing page with gradient-mesh hero and catalog preview
│   │   └── Privacy.cshtml        # Privacy & payment handling overview
│   ├── Shared/
│   │   ├── _Layout.cshtml        # Shared navbar, Google Fonts, CSS tokens, and footer
│   │   ├── Error.cshtml          # Error page
│   │   └── _ValidationScriptsPartial.cshtml
│   ├── _ViewImports.cshtml
│   └── _ViewStart.cshtml
├── wwwroot/
│   ├── css/
│   │   ├── design-tokens.css     # CSS custom properties (colors, typography, spacing, radii, shadows)
│   │   └── site.css              # Stripe-inspired component styles built on design-tokens.css
│   ├── images/
│   │   └── courses/              # Course card icons (aspnet.jpg, csharp.jpg, sql.jpg)
│   └── lib/                      # Client-side Bootstrap and jQuery libraries
├── appsettings.json              # Non-secret base configuration (logging, AllowedHosts)
├── appsettings.Development.json  # Development logging overrides
├── MyFirstMVC.csproj             # Project SDK, target framework, UserSecretsId, NuGet packages
└── Program.cs                    # Service registration and HTTP request pipeline
```

---

## 3. Application Architecture & Request Flow

### Dependency Injection (`Program.cs`)
`Program.cs` registers:
- `AddControllersWithViews()` for MVC controllers and Razor views.
- `AddSingleton<CourseService>()` so both `CoursesController` and `PaymentsController` read from the same course catalog.
- `AddHttpClient<KashierService>()` using `IHttpClientFactory` so `HttpClient` lifetimes and connection pooling are managed properly.

Routing uses the standard MVC pattern:
```csharp
pattern: "{controller=Home}/{action=Index}/{id?}"
```

### End-to-End Enrollment Flow
1. **Browse Courses (`GET /Courses`)**:
   - `CoursesController.Index()` calls `CourseService.GetAll()` and passes `IReadOnlyList<Course>` to `Views/Courses/Index.cshtml`.
2. **Initiate Checkout (`POST /Payments/Checkout`)**:
   - Clicking **Enroll Now** on a course card submits a CSRF-protected `<form>` (`[ValidateAntiForgeryToken]`) containing only `courseId` (never a price).
   - `PaymentsController.Checkout(int courseId)` looks up the course via `CourseService.GetById(courseId)`. If not found, it sets `TempData["PaymentError"]` and redirects to `/Courses`.
   - The backend determines the authoritative `course.Price`, generates a unique `orderId`, builds `merchantRedirectUrl` via `Url.Action(nameof(Return), "Payments", null, Request.Scheme)`, and calls `KashierService.CreatePaymentSessionAsync(...)`.
   - On success, `PaymentsController` redirects the browser to the `sessionUrl` returned by Kashier.
   - On failure, `PaymentsController` logs the error and redirects back to `/Courses` with a user-friendly `TempData["PaymentError"]` message.
3. **Return Redirect (`GET /Payments/Return`)**:
   - After checkout on Kashier's hosted page, Kashier redirects the browser back to `/Payments/Return`.
   - Currently (Milestone 1), `PaymentsController.Return()` returns a placeholder `Content(...)` response noting that server-side verification will be added in a later milestone.

---

## 4. Course Browsing & Data Handling

Courses are defined in `Services/CourseService.cs` using the `Course` model (`Models/Course.cs`):

| Id | Name | Instructor | Price (EGP) | Image |
|---:|---|---|---:|---|
| `1` | ASP.NET Core Fundamentals | Abdallah Samer | `100` | `/images/courses/aspnet.jpg` |
| `2` | C# Programming | Omar Hassan | `150` | `/images/courses/csharp.jpg` |
| `3` | SQL for Developers | Nour El-Din | `200` | `/images/courses/sql.jpg` |

**Security principle:** The browser only submits `courseId`. The price is always fetched from `CourseService` on the server before calling Kashier, preventing price tampering from client-side forms or browser dev tools.

---

## 5. Kashier Payment Integration (TEST Mode)

All Kashier API communication lives in `Services/KashierService.cs` and targets **TEST mode only**:

- **Endpoint:** `POST https://test-api.kashier.io/v3/payment/sessions`
- **Credentials & Headers:**
  - `Kashier:SecretKey` → sent in the `Authorization` header (raw key value)
  - `Kashier:ApiKey` → sent in the `api-key` header
  - `Kashier:MerchantId` → sent in the JSON request body (`merchantId`)
- **Request Payload:**
  - `expireAt`: UTC timestamp 30 minutes in the future (`yyyy-MM-ddTHH:mm:ss.fffZ`)
  - `maxFailureAttempts`: `3`
  - `amount`: formatted with `CultureInfo.InvariantCulture` (`"F2"`, e.g. `"100.00"`)
  - `currency`: `"EGP"`
  - `order`: unique per-attempt order ID (`ORD-{courseId}-{yyyyMMddHHmmss}-{guid}`)
  - `merchantId`: configured Merchant ID
  - `merchantRedirect`: absolute URL to `/Payments/Return` generated by `Url.Action(...)`
  - `display`: `"en"`
  - `type`: `"one-time"`
  - `allowedMethods`: `"card,wallet"`
  - `customer`: `{ email, reference }` (currently uses a placeholder email `"student@example.com"` in `PaymentsController.Checkout`)
- **Response Handling:**
  - Checks `response.IsSuccessStatusCode`; non-success responses are logged (status code, order ID, response body—never credentials) and throw an `InvalidOperationException`.
  - Parses JSON and extracts `sessionUrl` to redirect the customer to Kashier's hosted checkout page.

---

## 6. Configuring .NET User Secrets Locally

`MyFirstMVC.csproj` already has `<UserSecretsId>` configured, and `WebApplication.CreateBuilder(args)` automatically loads User Secrets in the `Development` environment.

Run these commands from the project root (`MyFirstMVC/`) with your **Kashier TEST credentials**:

```bash
dotnet user-secrets set "Kashier:MerchantId" "<YOUR_TEST_MERCHANT_ID>"
dotnet user-secrets set "Kashier:ApiKey" "<YOUR_TEST_API_KEY>"
dotnet user-secrets set "Kashier:SecretKey" "<YOUR_TEST_SECRET_KEY>"
```

To verify that the keys are stored (do not commit or share the output):

```bash
dotnet user-secrets list
```

---

## 7. Running the Application

1. Ensure your User Secrets are configured (see above).
2. Run the application from the `MyFirstMVC/` directory:

```bash
dotnet run
```

Or with hot reload:

```bash
dotnet watch
```

3. Open one of the URLs defined in `Properties/launchSettings.json`:
   - `http://localhost:5127` (`http` profile)
   - `https://localhost:7294` (`https` profile)
4. Navigate to `/Courses` and click **Enroll Now** on any course to test creating a Kashier test payment session.

---

## 8. UI Design System & Styling

The UI uses a Stripe-inspired design system built on top of Bootstrap 5:
- **`wwwroot/css/design-tokens.css`**: Defines CSS custom properties (`--color-primary: #533afd`, `--color-ink: #0d253d`, `--color-canvas: #ffffff`, `--color-canvas-soft: #f6f9fc`, `--color-canvas-cream: #f5e9d4`, `--color-hairline: #e3e8ee`, spacing, radii, and elevation shadows).
- **`wwwroot/css/site.css`**: Implements the sticky translucent navbar, pill buttons (`.btn-stripe-primary`, `.btn-stripe-secondary`), gradient-mesh hero (`.stripe-mesh-hero`), composited catalog preview mockup, hairline course cards, `.tnum` tabular-figure pricing, and responsive mobile touch targets (`min-height: 44px`).
- **Typography**: Loads **Inter** from Google Fonts with `ss01` stylistic alternates enabled globally and `tnum` tabular numerals applied to prices and counts.
- **Views**: `Views/Shared/_Layout.cshtml`, `Views/Home/Index.cshtml`, `Views/Courses/Index.cshtml`, and `Views/Home/Privacy.cshtml`.

---

## 9. Implemented vs. Future Features

### Currently Implemented (Milestone 1)
- Home, Courses, and Privacy pages with Stripe-inspired UI
- In-memory course catalog (`CourseService`) with instructors, course icons, and server-side pricing
- CSRF-protected `POST /Payments/Checkout` action
- Kashier v3 TEST session creation (`POST https://test-api.kashier.io/v3/payment/sessions`) using User Secrets
- Redirect to Kashier hosted checkout (`sessionUrl`)
- Placeholder `GET /Payments/Return` endpoint

### Not Yet Implemented (Planned / Future Milestones)
- Server-side payment verification (`GET /v3/payment/sessions/{sessionId}`)
- Redirect HMAC-SHA256 `signature` validation
- Server-to-server Kashier webhook handling (`serverWebhook`)
- Database persistence for courses, orders, and enrollments (using the referenced EF Core SQL Server packages)
- User authentication and real customer email/profile binding
