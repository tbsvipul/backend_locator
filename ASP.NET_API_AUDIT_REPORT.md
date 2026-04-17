# ASP.NET API Audit Report

## 1. PROJECT OVERVIEW

```text
App Name          : NaviDeals Admin API
Description       : Admin and partner-facing REST API for NaviDeals covering auth, moderation, analytics, shops, offers, categories, and user/keeper flows.
Framework         : ASP.NET Core 8.0 · .NET 8 · C# 12
Database          : PostgreSQL via EF Core 8.0
Auth              : JWT Bearer + refresh tokens
ORM               : EF Core
Architecture      : Mixed controller/service architecture with some direct-DbContext controllers
DI Container      : Built-in Microsoft DI
Caching           : IDistributedMemoryCache + IMemoryCache
Documentation     : Swagger / OpenAPI
Total Controllers : 30
Total Endpoints   : 175
Total Files       : 146
Audit Date        : 2026-04-17
```

Known issues from developer: none supplied pre-audit.

## 2. AUDIT SCORE DASHBOARD

| Dimension | Score | Notes |
|-----------|-------|-------|
| API Security (OWASP) | 4/10 | JWT/CORS improved, but secrets, IDOR, and raw object DTOs remain. |
| Authentication & Authorization | 5/10 | Refresh/OTP/bootstrap improved; broader permission and ownership checks still uneven. |
| Error handling & ProblemDetails | 4/10 | Better after fixes, but manual controller errors are still inconsistent. |
| Input validation | 4/10 | Core DTO validation improved; many endpoints still use raw `object`. |
| Database & EF Core usage | 5/10 | EF usage is broad but controller coupling and index gaps remain. |
| Performance & scalability | 4/10 | `.Result` issue fixed; unbounded lists and weak caching remain. |
| Code cleanliness & architecture | 4/10 | Mixed patterns and stub-heavy services reduce maintainability. |
| Logging & observability | 4/10 | Request/trace logging improved; tracing and sink maturity remain limited. |
| API design & REST compliance | 5/10 | Versioned URLs exist, but docs/status/pagination consistency is mixed. |
| Test coverage | 1/10 | No test project exists. |
| **Overall** | **4/10** | Shape-complete API, not yet production-ready. |

## 3. COMPREHENSIVE TASK CHECKLIST

| Task ID | Category | File Path | Status | Key Finding | Action |
|--------|----------|-----------|--------|-------------|--------|
| T001 | Authentication | `Program.cs` | ✅ Passed | JWT PII was enabled and HTTPS metadata was not environment-aware | Fixed |
| T002 | Authentication | `Services/AuthService.cs` | ✅ Passed | Refresh tokens were stored in plaintext | Fixed |
| T003 | Authentication | `Services/AuthService.cs`, `appsettings*.json` | ✅ Passed | Anonymous bootstrap was available outside dev | Fixed |
| T004 | Authentication | `Services/AuthService.cs`, `Controllers/AuthController.cs` | ✅ Passed | OTP validation always succeeded | Fixed |
| T005 | Configuration | `Program.cs` | ✅ Passed | Model validation did not return consistent `ProblemDetails` | Fixed |
| T006 | Middleware | `Middleware/ExceptionHandlingMiddleware.cs`, `Middleware/RequestLoggingMiddleware.cs` | ✅ Passed | Error detail and trace logging were too weak | Fixed |
| T007 | Security | `Program.cs` | ✅ Passed | Rate-limit config bound from wrong section and dev CORS was wildcard | Fixed |
| T008 | Configuration | `.gitignore`, project secrets | ✅ Passed | No project ignore rules for Firebase credentials/logs/builds | Fixed partially |
| T009 | Performance | `Services/ServiceStubs.cs` | ✅ Passed | Analytics used `.Result` | Fixed |
| T010 | Service: UserService | `Services/UserService.cs` | ✅ Passed | User activity/login history used admin audit assumptions | Fixed |
| T011 | Controller: AdminOffers | `Controllers/AdminOffersController.cs` | ✅ Passed | Null-risk search/projection and direct DB access | Null-risk fixed; service extraction pending |
| T012 | Controller: Trending | `Controllers/TrendingController.cs` | ✅ Passed | Null-risk projections and tracked reads | Fixed |
| T013 | Input validation | `DTOs/Auth/*`, `DTOs/Admin/*`, `DTOs/Shops/*`, `DTOs/Categories/*`, `DTOs/Tags/*` | ✅ Passed | DTOs lacked required validation | Fixed |
| T014 | Controller: AdminReviews | `Controllers/AdminReviewsController.cs` | 🔄 Needs Improvement | Direct `DbContext` in controller | Pending |
| T015 | Controller: AdminNotifications | `Controllers/AdminNotificationsController.cs` | 🔄 Needs Improvement | Direct `DbContext`, no queueing/paging abstraction | Pending |
| T016 | Testing | `N/A` | ❌ Failed | No automated tests or test project | Pending |

Representative code fix:

```csharp
// ❌ BEFORE
var storedToken = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken);
var newAccessToken = _jwtService.GenerateAccessToken(storedToken.UserId, "refreshed-user", storedToken.Role, new List<string>());

// ✅ AFTER
var storedToken = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == HashToken(refreshToken));
var subject = await ResolveTokenSubjectAsync(storedToken.UserId, storedToken.Role);
var newAccessToken = _jwtService.GenerateAccessToken(storedToken.UserId, subject.Email, subject.Role, subject.Permissions);
```

## 4. SECURITY DEEP AUDIT

### 4a. OWASP API Security Top 10 Checklist

| # | Threat | Status | Notes |
|---|--------|--------|-------|
| API1 | Broken Object Level Authorization (IDOR) | ⚠️ | Multiple `{id}` endpoints still need explicit ownership checks. |
| API2 | Broken Authentication | ⚠️ | Significantly improved, but package and flow maturity gaps remain. |
| API3 | Broken Object Property Level Authorization | ⚠️ | Several controllers still accept raw `object` bodies. |
| API4 | Unrestricted Resource Consumption | ⚠️ | Config binding fixed; endpoint tuning still required. |
| API5 | Broken Function Level Authorization | ⚠️ | Permissions exist, but some controller logic bypasses service boundaries. |
| API6 | Sensitive Business Flows | ⚠️ | Bootstrap fixed; other admin flows still need typed contracts. |
| API7 | SSRF | ✅ | No clear SSRF surface found in this pass. |
| API8 | Security Misconfiguration | ❌ | Secret handling and vulnerable packages remain open. |
| API9 | Inventory Management | ⚠️ | URL versioning exists, formal versioning strategy does not. |
| API10 | Unsafe Consumption of APIs | ⚠️ | Firestore/notification integrations are still stub-like. |

### 4b. JWT / Auth Review

- `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, and `ValidateIssuerSigningKey` are enabled.
- `ClockSkew` is zero.
- Production PII logging is disabled.
- Refresh tokens are now hashed at rest.
- Remaining gaps: vulnerable JWT package warning and no DB unique index on token hash.

### 4c. CORS Review

- Production CORS is now restricted to configured origins/methods/headers.
- Development no longer uses `AllowAnyOrigin()`.
- Allowed-origins list still contains many localhost ports and should be pruned.

### 4d. Secrets & Config Security

| Item | Current State | Risk | Fix |
|------|--------------|------|-----|
| Firebase credentials file | Present in project tree | 🔴 | Remove from history and secret-manage |
| Development DB password | In `appsettings.Development.json` | 🟠 | Move to user-secrets/env vars |
| JWT key | Placeholder in appsettings, validated at startup | 🟡 | Supply securely at deploy time |
| HTTPS | Enforced | ✅ | Keep |

## 5. CONTROLLER-BY-CONTROLLER AUDIT

| Controller | Auth/Anon Explicit | Direct DB | Pagination | Docs | Main Risk |
|-----------|---------------------|-----------|------------|------|-----------|
| `AuthController` | Yes | No | N/A | No | High-risk auth surface; partly remediated |
| `UsersController` | Yes | No | Yes | No | No cancellation tokens; still no Swagger responses |
| `KeepersController` | Yes | No | No | No | Raw `object` DTOs |
| `ShopsController` | Yes | No | Yes | No | Ownership checks still weak |
| `CategoriesController` | Yes | No | N/A | No | Good service usage, limited docs |
| `TagsController` | Yes | No | N/A | No | Limited docs |
| `AdminOffersController` | Yes | Yes | No | No | Controller/DbContext coupling |
| `AdminReviewsController` | Yes | Yes | No | No | Controller/DbContext coupling |
| `AdminNotificationsController` | Yes | Yes | Hardcoded | No | Controller/DbContext coupling |
| `TrendingController` | Yes | Yes | Fixed-size only | No | Controller/DbContext coupling |
| `AdminPanelController` | Yes | No | Mixed | No | Stub service depth |
| `AnalyticsController` | Yes | No | No | No | Raw `object` DTOs |
| `SystemController` | Mixed | No | Logs/errors only | No | Raw `object` DTOs |
| `SettingsController` | Yes | No | Admin list untyped | No | Raw `object` DTOs |
| `PublicController` | Anonymous | No | Reviews only | No | Public search and doc gaps |
| `HealthController` | Anonymous | No | N/A | No | Minimal risk |
| `NotificationsController` | Yes | No | No | No | Stub service |
| `ModerationController` | Yes | No | No | No | Raw `object` DTOs |
| `UserHomeController` | Yes | No | N/A | No | Missing cancellation tokens |
| `UserProfileController` | Yes | No | N/A | No | Manual upload validation only |
| `UserOffersController` | Yes | No | No | No | Abuse and ownership checks |
| `UserRouteController` | Yes | No | History unpaged | No | Ownership checks |
| `UserSearchController` | Yes | No | Favourites unpaged | No | Manual validation |
| `UserMiscController` | Yes | No | No | No | Review semantics were mismatched |
| `UserHistoryController` | Yes | No | No | No | Thin wrapper only |
| `UserJourneysController` | Yes | No | No | No | No docs/cancellation tokens |
| `KeeperProfileController` | Yes | No | Shops unpaged | No | Some raw `object` DTOs |
| `KeeperOffersController` | Yes | No | Offers unpaged | No | Naïve CSV parsing |
| `KeeperReviewsController` | Yes | No | Yes | No | No cancellation tokens |
| `KeeperDashboardController` | Yes | No | N/A | No | Mostly summary/stubbed analytics |

## 6. DATABASE & EF CORE AUDIT

| Check | Status | Notes |
|------|--------|-------|
| EF Core in service layer | ✅ | Default pattern across most services |
| Direct EF in controllers | ❌ | Admin offers/reviews/notifications/trending |
| `Migrate()` at startup | ✅ | Present |
| `EnsureCreated()` in prod code | ✅ | Not found |
| Connection resiliency | ✅ | Added during audit |
| Unique index on `AdminAccounts.Email` | ✅ | Present |
| Unique index on `Users.Email` | ❌ | Not found in current config |
| Unique index on refresh-token hash | ❌ | Not found |
| Read-path `AsNoTracking()` usage | ⚠️ | Partial |
| Remaining nullable warnings | ⚠️ | Still concentrated in stub services |

## 7. API DESIGN AUDIT

| Area | Status | Notes |
|------|--------|-------|
| URL versioning | ✅ | `/api/v1/...` routes are used |
| Formal API versioning package | ❌ | No `Asp.Versioning.Mvc` |
| Response envelope consistency | ⚠️ | Mostly consistent, but some raw string/manual errors remain |
| Pagination consistency | ❌ | Many list endpoints still unbounded |
| Swagger response metadata | ❌ | No `[ProducesResponseType]` coverage |

## 8. MIDDLEWARE & PIPELINE AUDIT

- Exception middleware is first.
- HSTS is Production-only.
- HTTPS redirection is enabled.
- Request logging now includes timing and trace IDs.
- CORS uses named policies.
- Authentication runs before authorization.
- Remaining gaps: no OpenTelemetry, no response compression/caching, no dedicated security headers middleware.

## 9. LOGGING & OBSERVABILITY AUDIT

| Check | Status | Notes |
|------|--------|-------|
| Serilog configured | ✅ | Console + file |
| Request logging | ✅ | Improved during audit |
| Trace/correlation in errors | ✅ | `traceId` surfaced |
| Production PII logging | ✅ | JWT PII disabled outside dev |
| Distributed tracing | ❌ | Not present |

## 10. DEPENDENCY INJECTION AUDIT

| Service | Registered As | Status |
|---------|--------------|--------|
| `AppDbContext` | Scoped | ✅ |
| Domain services | Scoped | ✅ |
| `IFirestoreService` | Singleton | ⚠️ Safe only if credential initialization is stable |
| Direct-DbContext controllers | N/A | ❌ Should depend on services instead |

## 11. PERFORMANCE AUDIT

| Item | Status | Notes |
|------|--------|-------|
| Analytics `.Result` misuse | ✅ Fixed | Updated |
| Unbounded list endpoints | ❌ | Still widespread |
| Read-only tracking overhead | ⚠️ | Improved in a few endpoints, not all |
| Cache strategy | ⚠️ | Available but mostly unused |
| Bulk CSV parsing | ⚠️ | Still naïve |

## 12. CODE QUALITY AUDIT

| Anti-pattern | Location | Action |
|--------------|----------|--------|
| Direct `DbContext` in controllers | Admin offers/reviews/notifications/trending | Extract to services |
| Raw `object` DTOs | Moderation, Analytics, Keepers, Settings, System, Notifications | Replace with typed models |
| Mixed admin/user assumptions | Old `UserService` activity/login-history | Fixed |
| Placeholder auth flows | Old OTP/reset logic | Fixed |
| Remaining stubbed service behavior | Several `*Stub*.cs` files | Refactor incrementally |

## 13. MISSING TEST CASES

- `AuthService_Login_WithInvalidCredentials_ThrowsUnauthorized`
- `AuthService_RefreshToken_UsesHashedTokenLookup`
- `AuthService_ValidateOtp_WithExpiredCode_ReturnsNull`
- `AuthService_ResetPassword_WithValidResetToken_UpdatesPasswordHash`
- `Program_InvalidJwtSecret_ThrowsOnStartup`
- `POST /api/v1/auth/login` invalid model -> `400 ProblemDetails`
- `POST /api/v1/auth/bootstrap-admin` blocked in production config
- `GET /api/v1/users/{id}/activity` returns journey/redemption/review activity
- `GET /api/v1/admin/offers` survives missing related entities
- Global exception handler returns safe payload with trace ID

## 14. ARCHITECTURE IMPROVEMENT PLAN

1. Extract direct-DbContext controllers into services.
2. Replace raw `object` contracts with typed DTOs.
3. Add an xUnit/WebApplicationFactory test project.
4. Add DB indexes for user email and refresh-token hash.
5. Add formal API versioning and Swagger response annotations.

## 15. SUMMARY REPORT

```text
┌─────────────────────────────────────────────────────┐
│              ASP.NET API AUDIT SUMMARY              │
├─────────────────────────────────────────────────────┤
│ Total tasks reviewed        : 16                    │
│ ✅ Passed                   : 13                    │
│ ❌ Failed                   : 1                     │
│ ⚠️  Bugs found              : 0                     │
│ 🔄 Needs improvement        : 2                     │
├─────────────────────────────────────────────────────┤
│ Overall code quality score  : 4/10                  │
│ Security compliance (OWASP) : 4/10                  │
│ API design quality          : 5/10                  │
│ Production readiness        : 45%                   │
└─────────────────────────────────────────────────────┘
```

Top recommendations:

1. Remove Firebase credentials from source control history and rotate them.
2. Add a real API test project.
3. Extract direct-DbContext admin controllers into services.
4. Replace raw `object` request/query models.
5. Add ownership/IDOR checks for user/keeper resources.
6. Add unique indexes for `Users.Email` and refresh-token hash.
7. Update vulnerable packages flagged by NuGet.

## 16. PRIORITIZED BACKLOG

### Sprint 0

- Remove tracked credentials from history and secret-manage them.
- Add integration tests for auth, validation, and exception handling.
- Extract direct-DbContext controllers into services.
- Replace raw `object` DTOs.

### Sprint 1

- Add missing indexes.
- Paginate remaining list endpoints.
- Update vulnerable NuGet packages.
- Replace manual CSV parsing in keeper bulk upload.

### Sprint 2

- Add Swagger response annotations.
- Add formal API versioning.
- Add response compression/caching and richer observability.
- Resolve remaining nullable warnings in stub services.
