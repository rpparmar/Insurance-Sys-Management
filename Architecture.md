# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run Commands

All commands run from the solution root or the WebApp directory.

```bash
# Build the entire solution
dotnet build Insurancesys.web.sln

# Run the web application (from InsureSys.WebApp/)
dotnet run --project InsureSys.WebApp/Insurancesys.web.csproj

# Build for release
dotnet publish InsureSys.WebApp/Insurancesys.web.csproj -c Release -o ./publish

# EF Core migrations for Master DB (run from InsuranceSys.Infrastructure/)
dotnet ef migrations add <MigrationName> --context MasterDbContext --startup-project ../InsureSys.WebApp
dotnet ef database update --context MasterDbContext --startup-project ../InsureSys.WebApp

# EF Core migrations for Tenant DB schema (run from InsuranceSys.Infrastructure/)
dotnet ef migrations add <MigrationName> --context EfdbContext --startup-project ../InsureSys.WebApp
dotnet ef database update --context EfdbContext --startup-project ../InsureSys.WebApp
```

`EfdbContext` is not registered with `AddDbContext`. `Database/EfdbContextDesignTimeFactory.cs` is compiled for EF Core tools. It uses a placeholder connection and does not open a tenant database, and the running app does not use it. An already restored tenant is not updated by `database update` or by application startup. Apply the matching numbered script under `InsuranceSys.Infrastructure/App_Data/SPs/` on that tenant database. The latest of those are `010_AgencyCommunicationSettings.sql` (one `AgencyCommunicationSettings` row for the agency email and SMS gateway) and `011_CustomerNotificationLog.sql` (creates `dbo.CustomerNotificationLog` when it is missing, and adds `RenewalSmsEnabled` and `RenewalEmailEnabled` on `dbo.PolicyDetails` when each column is absent). `012_CustomerAndLead_UserId.sql` adds nullable `UserId` on `dbo.CustomersInfo` and `dbo.LeadManagement` when each column is absent, plus a nonclustered index on each. `013_CustomerAndLead_CreatedByUserId.sql` adds nullable `CreatedByUserId` on the same two tables when each column is absent, plus a nonclustered index on each. `CreatedByUserId` is the inserter. `014_CustomerAndLead_AssignedTo.sql` renames `CustomersInfo.UserId` to `AssignedTo` and copies `LeadManagement.UserId` onto `AssignedTo` before dropping that column. `AssignedTo` is the assignee. `015_LeadConvertedCustomerID.sql` adds nullable `ConvertedCustomerID` on `dbo.LeadManagement` when the column is absent, plus a nonclustered index. `014_CustomerAndLead_AssignedTo.sql` is unchanged. An existing tenant gets the column from `015_LeadConvertedCustomerID.sql` and then must be updated by running `Lead_GetAll.sql` again. There is no EF migration for this column. `009_PolicyDetails_PolicyTermYears.sql` adds nullable `PolicyTermYears` and `PremiumPaymentTermYears` on `dbo.PolicyDetails`. That historical script is unchanged. `016_TenantAgencyID.sql` adds nullable `AgencyID` when the column is missing. `017_DropPremiumPaymentTermYears.sql` drops `PremiumPaymentTermYears`. The application no longer reads or writes that column. A new row stores the AgencyId claim in `AgencyID` on the mapped tenant tables, and an update preserves it. Policy due date is Policy Start Date plus Policy Term (Years) in whole calendar years, minus one day, in the browser, in `CopyForSave`, and on import. A new policy row opens with term 1 and blank dates. `015_LeadConvertedCustomerID.sql` and `009` stay as they are. `008_FireAndBurglaryRiskDetails.sql` creates `FirePolicyRiskDetails` and `BurglaryPolicyRiskDetails`. Do not edit `InsureSysManagement_Default.bak`.

There are no automated tests in this project.

## Solution Structure

```
Insurance-Sys-Management/
├── InsuranceSys.Domain/           # Entities, Constants, Enums, PolicyForm catalog
│   ├── Constants.cs               # Shared message strings (Success/Error/Alert/Script/Communication)
│   ├── Entities/                  # EF entity classes (both Master DB and Tenant DB tables)
│   ├── Enums/                     # InsuranceTypeCode, InsuranceTypeCodeExtensions, Roles
│   ├── PolicyForms/               # PolicyFormCatalog + PolicyFormTemplateDefinition
│   └── Permissions/               # Permission constants, definitions, catalogue, and dependency resolver
├── InsuranceSys.Application/      # Interfaces, DTOs, PolicyForm resolver contract
│   ├── Interface/                 # 20 service interfaces
│   ├── DTO/                       # AgencyDetailsDto, OnboardAgencyDto, SubUserUpsertDto, etc.
│   ├── PolicyForms/               # PolicyFormDescriptor, PolicyFormResolver
│   └── LeadService.cs             # Only concrete application-layer service
├── InsuranceSys.Infrastructure/   # Repositories, DB contexts, Utilities
│   ├── Database/                  # EF contexts, ADO.NET, connection providers, tenant resolution
│   │   └── Interface/             # IAdoNetDBContext, IEFdbContextProvider, ISqlConnectionProvider
│   ├── Repositories/              # 14 repository implementations
│   ├── Caching/                   # Permission snapshot memory and disabled stores
│   ├── Messaging/                 # SmtpEmailSender (MailKit), HttpTextMessageSender
│   ├── Helper/                    # GetValues (ImmutableDictionary helper)
│   ├── Utility/                   # PasswordHasher, Cryptography, MappingGenericObject
│   ├── Migrations/                # EF migrations for tenant DB schema
│   └── App_Data/
│       ├── Schema/                # 000_MasterDB_Schema.sql, 001_TenentDB_Schema.sql (full baselines)
│       ├── MasterDB/              # Incremental master scripts: schema, seed, restore template
│       ├── SPs/                   # Tenant procedures and numbered alter scripts (007, 008, …)
│       └── Sequance/              # SQL sequence definitions (LeadManagement_Seq)
└── InsureSys.WebApp/              # ASP.NET Core 10 MVC + REST API app
    ├── Api/                       # REST API controllers (JWT-authenticated, versioned)
    │   ├── AuthController.cs      # Login, Logout, Me endpoints
    │   ├── ProductController.cs   # v1 product endpoint (scaffold)
    │   ├── ProductV2Controller.cs # v2 product endpoint (scaffold)
    │   └── Models/                # Auth/ (LoginRequest, LoginResponse), ProductResponses
    ├── Services/                  # JwtService (JWT token generation)
    ├── Authorization/             # Phase 11C permission policies, handler, and failure responses
    ├── TagHelpers/                # Phase 11D opt-in Razor permission tag helpers
    ├── Controllers/               # 14 MVC controllers (cookie-authenticated)
    ├── Models/                    # ViewModels, Enums/, Common/, Login/
    ├── PolicyForms/               # IPolicyFormHandler, IPolicyFormRegistry, Handlers/
    ├── Helper/                    # DataTableHelper, DropdownMapper, HtmlHelpers,
    │                              #   GridPermissionHtml, UserProfileClaims,
    │                              #   VehiclePolicyDropdowns, FireBurglaryPolicyDropdowns,
    │                              #   CommonHelper
    ├── Middleware/                 # ExceptionHandlingMiddleware
    ├── Utility/                   # ViewModelDtoMapping (AutoMapper profile)
    ├── Views/                     # Razor views (10 feature folders + Shared)
    ├── App_Data/                  # InsureSysManagement_Default.bak (tenant restore template)
    └── wwwroot/                   # Static files (JS, CSS, theme assets)
```

## Architecture

This is a layered/clean-architecture .NET 10 MVC + REST API application for insurance policy management with **database-per-tenant multi-tenancy**. It serves two frontends: a server-rendered MVC UI (cookie auth) and a future Angular SPA (JWT auth).

### Multi-Tenancy Architecture

The system uses a **database-per-tenant** model with Agency-based terminology:

- **Master Database** (`InsureSysManagement_Master`): Stores agency registry (`AgencyDetails` table) and all login users (`AgencyUsers` table). All authentication (MVC cookies and API JWT) happens against this database.
- **Tenant Databases**: Each agency/agent gets a dedicated database restored from `InsureSysManagement_Default.bak`. All business data (customers, policies, leads, companies, insurance types, etc.) lives in the agency's own database.
- **Connection Resolution**: On login, the user's `AgencyId` claim is set. All subsequent requests use `ITenantConnectionResolver` + `ITenantConnectionCache` to resolve the correct tenant database connection string from the Master DB (cached in memory).
- **SuperAdmin**: Role value `1` with `AgencyId = NULL`. Manages agencies via the onboarding UI. SuperAdmin never accesses tenant databases.
- **AgencyAdmin**: Role value `2` — primary admin for an agency. Can manage sub-users, customers, policies, leads, masters, and settings.
- **Agent**: Role value `3` — sub-user under an AgencyAdmin. Created via SubUsers management.

```
Browser → LoginController/AuthController → MasterDbContext (authenticate) → Set AgencyId Claim
       → Any Controller → EFdbContextProvider/SqlConnectionProvider → TenantConnectionResolver
                          → Cache hit? Return cached conn string
                          → Cache miss? Query Master DB → Build conn string from MasterConnection
                            + AgencyDetails (DatabaseServer, DatabaseName, credentials) → Cache → Return
```

### Dual Authentication: Cookie + JWT Bearer

The application supports **two authentication schemes** side-by-side:

1. **Cookie Authentication** (default scheme for MVC):
   - Used by all `Controllers/` actions that declare `[Authorize]` without specifying a scheme.
   - Cookie name: `CookieAuth`, 30-minute sliding expiration.
   - Login path: `/` (LoginController), Access denied: `/Account/AccessDenied`.
   - Roles checked via `Roles = "SuperAdmin,AgencyAdmin,Agent"` attribute strings.

2. **JWT Bearer Authentication** (for API controllers):
   - Used by `Api/` controllers that explicitly declare `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]`.
   - `JwtService` (Singleton) generates signed JWTs using HMAC-SHA256 from `JwtSettings:SecretKey`.
   - Claims: `sub`, `jti`, `NameIdentifier`, `Name`, `Role`, `DisplayName`, `Email`, `FirstName`, `LastName`, optional `AgencyId`.
   - Configured in `appsettings.json` → `JwtSettings` section (`SecretKey`, `Issuer`, `Audience`, `ExpiryMinutes`).

Both schemes are registered in `Program.cs`; cookie is the `DefaultScheme` / `DefaultChallengeScheme`, so MVC actions use cookies by default while API controllers opt in to JWT explicitly.

### REST API Layer

API controllers live under `InsureSys.WebApp/Api/` and follow URL-segment versioning:

- **Route pattern**: `api/v{version:apiVersion}/ControllerName`
- **Versioning**: `Asp.Versioning` with `UrlSegmentApiVersionReader`, default `1.0`, reports versions in response headers.
- **Content negotiation**: XML serializer formatters enabled (`AddXmlSerializerFormatters()`).
- **CORS**: `AngularPolicy` allows origins from `Cors:AllowedOrigins` config array (default: `http://localhost:4200`, `https://localhost:4200`). Policy applied globally via `app.UseCors("AngularPolicy")`.

Current API endpoints:

| Endpoint | Version | Auth | Description |
|---|---|---|---|
| `POST api/v1/Auth/login` | 1.0 | Anonymous | Validates credentials, returns JWT + user profile |
| `POST api/v1/Auth/logout` | 1.0 | JWT | Stateless logout (client discards token) |
| `GET api/v1/Auth/me` | 1.0 | JWT | Returns authenticated user profile from claims |
| `GET api/v1/Product` | 1.0 | — | Scaffold product endpoint (v1) |
| `GET api/v2/Product` | 2.0 | — | Scaffold product endpoint (v2) |

**When adding new API controllers**: place them in `Api/`, apply `[ApiVersion]` + versioned `[Route]`, and use `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]` for protected endpoints. API request/response models go in `Api/Models/`.

### Layer Responsibilities

**Domain** (`InsuranceSys.Domain`)
- Entity classes mapped to DB tables:
  - **Master DB entities**: `AgencyDetailsEntity` (agencies), `AgencyUsersEntity` (all login users — SuperAdmin, AgencyAdmin, Agent)
  - **Tenant DB entities**: `CustomerEntity`, `PolicyDetailsEntity`, `PolicyPaymentDetailsEntity`, `PolicyVehicleDetailsEntity`, `FirePolicyRiskDetailsEntity`, `BurglaryPolicyRiskDetailsEntity`, `PolicyWorkmenCompDetailsEntity`, `CustomerNotificationLogEntity`, `AgencyCommunicationSettingsEntity` (one email and SMS gateway row per tenant database), `AgencyRoleEntity` (agency-defined business role; not the platform `Roles` enum), `AgencyRolePermissionEntity` (one granted permission for an agency role), `AgencyPermissionAuditLogEntity` (append-only permission change history), `AgencyUserRoleEntity` (one current agency role assignment per Master employee), `LeadEntity`, `LeadStatusEntity`, `CompanyEntity`, `InsuranceTypeEntity`, `Mapping_Company_InsuranceType`, `CountryEntity`, `StateEntity`, `UsersEntity` (legacy tenant-side user table)
- `Constants.cs` — shared message strings organized in nested static classes: `SuccessMessages`, `ErrorMessages`, `AlertMessages`, `ScriptMessages`, `Common`, `CommunicationSettings`, `CommunicationMessages`
- `Enums/` — `Roles` (SuperAdmin=1, AgencyAdmin=2, Agent=3), `InsuranceTypeCode` (legacy aliases), `InsuranceTypeCodeExtensions`
- `PolicyForms/` — `PolicyFormCatalog.cs` (template registry) + `PolicyFormTemplateDefinition` (metadata per template)
- `Permissions/` — `Permissions.cs` (stable codes), `PermissionDefinition`, `PermissionModuleDefinition`, `PermissionAction`, `PermissionCategory`, `PermissionCatalog` (immutable shared catalogue), `PermissionDependencyResolver`

**Application** (`InsuranceSys.Application`)
- Service interfaces in `Interface/` (22 interfaces):
  - Master DB: `IMasterLoginService`, `IAgencyOnboardingService`, `ISubUsersService`, `ITenantConnectionResolver`, `ITenantConnectionCache`
  - Tenant DB: `ICustomerService`, `ILeadService`, `ILeadRepository`, `ILeadStatusService`, `IInsuranceTypeService`, `ICompanyService`, `ICountryService`, `IStateService`, `IDropDownBinderService`, `ILoginService`, `IPolicyFormResolver`, `IAgencyCommunicationSettingsService`, `IEmailSender`, `ITextMessageSender`, `IDashboardReminderReviewService`, `IDashboardReviewGridService`, `IAgencyRoleService`, `IAgencyRolePermissionService`, `IAgencyUserRoleService`, `IAgencyUserRoleAssignmentService`, `IEmployeePermissionResolver`, `IEmployeePermissionOverrideService`, `IEmployeePermissionOverrideStore`
  - Permission cache: `IPermissionCacheStore`, `IPermissionCacheCoordinator`
  - Current-user authorization: `IAuthenticatedCallerAccessor`, `ICurrentUserPermissionService`
  - Object storage: `IFileStorageService`, `IUploadContentValidator`
- DTOs in `DTO/`: `AgencyDetailsDto`, `OnboardAgencyDto`, `SubUserUpsertDto`, `DropdownItemDto`, `AgencyCommunicationSettingsDto`, `AgencyEmailSettingsDto`, `AgencySmsSettingsDto`, `MessageSendResult`, `StoredObjectInfo`, `AgencyRolePermissionDto`, `SaveAgencyRolePermissionsDto`, `RolePermissionSaveResult`, `AgencyUserRoleDto`, `AgencyUserRoleAssignmentDto`, `AgencyRoleLookupDto`, `AgencyUserRoleAssignmentResult`, `AssignableEmployeeDto`
- `PolicyForms/` — `PolicyFormDescriptor`, `PolicyFormResolver` (maps InsuranceTypeCode to slug/icon/partial/prefix)
- `LeadService.cs` — only concrete application-layer service; wraps `ILeadRepository`. All other services are implemented directly by Infrastructure repositories.
- `AgencyUserRoleAssignmentService.cs` — coordinates Master employee checks with tenant role assignment.
- `EmployeePermissionResolver.cs` — request-scoped employee permission calculation. When Memory reuse is enabled, matching grant and override snapshots may be reused after membership, tenant routing, and assignment versions are verified.
- `CurrentUserPermissionService.cs` — request-scoped decisions for the signed-in caller. It never accepts a browser-selected employee id.
- `PermissionCache/` — typed snapshot contracts and lookup outcomes. Cross-request reuse stays off unless Memory reuse is explicitly enabled.
- `Interface/IPermissionCacheStore.cs` and `Interface/IPermissionCacheCoordinator.cs` — provider-independent cache contracts.

**Infrastructure** (`InsuranceSys.Infrastructure`)
- `Repositories/` — 16 repository implementations:
  - Master DB repos: `MasterLoginRepository`, `AgencyOnboardingRepository`, `SubUsersRepository`
  - Tenant DB repos: `CustomerRepository`, `LeadRepository`, `LeadStatusRepository`, `InsuranceTypeRepository`, `CompanyRepository`, `CountryRepository`, `StateRepository`, `DropDownBinderRepository`, `LoginRepository`, `AgencyCommunicationSettingsRepository`, `DashboardReminderReviewRepository`, `DashboardReviewGridRepository`, `AgencyRoleRepository`, `AgencyRolePermissionRepository`, `AgencyUserRoleRepository`
- `Messaging/` — `SmtpEmailSender` (MailKit) implements `IEmailSender`; `ProviderTextMessageSender` implements `ITextMessageSender`; `ProviderWhatsAppMessageSender` implements `IWhatsAppMessageSender`; adapters `GenericJsonGatewayProvider`, `Msg91Provider`, and `Fast2SmsProvider` implement `IMessagingProvider`
- `Storage/` — `R2FileStorageService` implements `IFileStorageService`; `UploadContentValidator` implements `IUploadContentValidator`
- `Caching/` — `MemoryPermissionCacheStore` and `DisabledPermissionCacheStore` implement `IPermissionCacheStore`. `PermissionCacheKeyFactory` builds keys. `PermissionCacheCoordinator` validates snapshots. The memory store owns a dedicated bounded `MemoryCache` and does not use the shared application cache.
- `Database/` — dual DB access:
  - EF Core: `EfdbContext` (tenant; DbSets include `EFFirePolicyRiskDetails`, `EFBurglaryPolicyRiskDetails`, `EFPolicyWorkmenCompDetails`, `EFAgencyCommunicationSettings`, `EFCustomerNotificationLogs`, `EFAgencyRoles`, `EFAgencyRolePermissions`, `EFAgencyPermissionAuditLogs`, and `EFAgencyUserRoles`), `MasterDbContext` (master), `EFdbContextProvider`. `EfdbContextDesignTimeFactory.cs` is compiled for EF Core tools. It uses a placeholder connection and does not open a tenant database.
  - ADO.NET: `AdoNetDBContext`, `SqlConnectionProvider`
  - Base class: `SharedEFdbContextRepositoryBase`
  - Tenant resolution: `TenantConnectionResolver`, `TenantConnectionCache`
  - Interfaces: `IAdoNetDBContext`, `IEFdbContextProvider`, `ISqlConnectionProvider`
- `Helper/GetValuesByKey.cs` — `GetValues.GetValueOrDefault<T>()` for safe `ImmutableDictionary` access
- `Utility/` — `PasswordHasher.cs` (PBKDF2-SHA256), `Cryptography.cs` (AES-256-CBC), `MappingGenericObject.cs` (SqlDataReader → List/Object reflection mapper)

**WebApp** (`InsureSys.WebApp`)
- **MVC Controllers** in `Controllers/` (14 controllers):
  - Auth/Account: `LoginController`, `AccountController` (ChangePassword, AccessDenied)
  - SuperAdmin: `AgencyOnboardingController`
  - Agency-level: `CustomerController`, `LeadController`, `SubUsersController`, `SettingController`, `AgencyRoleController`
  - Masters: `CompanyController`, `CountryController`, `StateController`, `InsuranceTypeController`, `LeadStatusController`
  - Other: `HomeController`, `DemoController`
- **API Controllers** in `Api/` (3 controllers): `AuthController`, `ProductController`, `ProductV2Controller`
- **Services**: `JwtService` (JWT token generation from `AgencyUsersEntity`)
- **ViewModels** in `Models/` — named `*ViewModel.cs`:
  - Core: `CustomerViewModel`, `PolicyDetailsViewModel`, `LeadViewModel`
  - Policy types: `MotorPolicyViewModel`, `HealthPolicyViewModel`, `LifePolicyViewModel`, `PersonalAccidentPolicyViewModel`, `FirePolicyViewModel`, `BurglaryPolicyViewModel`, `StandardPolicyViewModel`
  - Policy support: `PolicyBasicDetailsViewModel`, `PolicyPaymentDetailsViewModel`, `PolicyVehicleDetailsViewModel`, `FirePolicyRiskDetailsViewModel`, `BurglaryPolicyRiskDetailsViewModel`, `InsuranceTypePolicyGridItemViewModel`, `ICommonPolicyForm`
  - Agency/User: `AgencyOnboardingViewModel`, `SubUserViewModel`, `ChangePasswordViewModel`
  - Masters: `CompanyViewModel`, `CountryViewModel`, `StateViewModel`, `InsuranceTypeViewModel`, `LeadStatusViewModel`
  - Settings: `SettingsViewModel`, `EmailSettingsViewModel` (email gateway on the page; secret input stays blank). `SmsSettingsViewModel` remains for a later screen and is not rendered.
  - Common: `Models/Common/` (`DataTableResponse`, `SubmitButtonViewModel`)
  - Login: `Models/Login/` (`SignInViewModel`, `UsersViewModel`)
  - Enums: `Models/Enums/PolicyVehicleDropdownCodes.cs`, `Models/Enums/FireBurglaryPolicyDropdownCodes.cs`
  - Validation: `PolicyVehicleCodeValidationAttributes.cs`, `FireBurglaryPolicyCodeValidationAttributes.cs`
  - Other: `ErrorViewModel`
- **PolicyForms**: `IPolicyFormHandler`, `IPolicyFormRegistry`, `PolicyFormLoadContext`, `PolicyFormPersistence`, `PolicyFormRegistry`, and `Handlers/` (Motor, Health, Life, PersonalAccident, Fire, Burglary, Standard + `PolicyFormHandlerBase`)
- **Helper**: `DataTableHelper`, `DropdownMapper`, `HtmlHelpers`, `GridPermissionHtml`, `UserProfileClaims`, `VehiclePolicyDropdowns`, `FireBurglaryPolicyDropdowns`, `CommonHelper`
- **Middleware**: `ExceptionHandlingMiddleware`
- **Utility**: `ViewModelDtoMapping` (AutoMapper profile)
- **Views** (10 feature folders + Shared):
  - `Account/` — AccessDenied, ChangePassword
  - `AgencyOnboarding/` — AgencyList, AddEditAgency
  - `Customer/` — ListOfCustomers, AddEditCustomer, CustomerPolicies, ListOfLeads, AddEditLeads, + policy partials
  - `SubUsers/` — SubUsersList, AddEditSubUser
  - `AgencyRole/` — ListOfRoles, AddEditRole, ManagePermissions, CloneRole, _PermissionMatrix, _RolePermissionSubheader
  - `Masters/` — Company/, Country/, InsuranceType/, LeadStatus/, State/ (each has list + add/edit views)
  - `Setting/` — Index (agency email and SMS gateway)
  - `Home/`, `Login/`, `Demo/`
  - `Shared/` — `_Layout.cshtml` (tenant), `_SuperAdminLayout.cshtml`, `_LoginLayout.cshtml`, `_CustomPaging.cshtml`, partials
- **Frontend JS** in `wwwroot/js/`:
  - Shared: `_genericDTBinder.js`, `_deleteRow.js`, `_gridPermissionBridge.js`, `_ajaxdropdownbinder.js`, `_layout.js`, `_datatablefunctions.js`, `bs4-data-api-compat.js`
  - Per-page in `wwwroot/js/pages/`: `account/`, `agencymaster/`, `agencyrole/`, `companymaster/`, `countrymaster/`, `customer/`, `customerimport/`, `dashboard/`, `insurancetypemaster/`, `lead/`, `leadstatusmaster/`, `setting/`, `statemaster/`, `subusersmaster/`
  - Every first-party script under `wwwroot/js` is loaded as its `.min.js`. `bundleconfig.json` with BuildBundlerMinifier generates each `.min` on build (one source per output, no bundling). A script change must be made in the `.js` source and rebuilt, never in the `.min` file.

### Dual Database Access Pattern

Repositories use **both** EF Core and ADO.NET depending on the operation type:

- **EF Core** (via `SharedEFdbContextRepositoryBase`): Used for writes (INSERT/UPDATE/DELETE) and simple entity reads. Methods: `ExecuteReadAsync<T>()`, `ExecuteWriteAsync<T>()`.
- **ADO.NET** (via `IAdoNetDBContext`): Used for stored procedure calls, especially paginated grid queries returning `DataSet`. Methods: `GetDataSetAsync()`, `GetListAsync<T>()`, `ExecuteNonQueryAsync()`, etc.
- **MappingGenericObject**: Reflection-based mapper for `SqlDataReader` → `List<T>` / `T` used by ADO.NET read operations.

Both connection providers (`IEFdbContextProvider`, `ISqlConnectionProvider`) are registered as **Scoped** — one shared connection per HTTP request. They automatically resolve the correct tenant database by reading the `AgencyId` claim from the authenticated user's `HttpContext.User`.

Stored procedures always receive parameters as `ImmutableDictionary<string, object>`. Use `GetValues.GetValueOrDefault<T>()` for safe parameter extraction.

### Authentication Flow

#### MVC (Cookie) Login
1. `LoginController.Login(POST)` calls `IMasterLoginService.AuthenticateAsync()`
2. `MasterLoginRepository` queries `AgencyUsers` by username, verifies password hash via `PasswordHasher`
3. On success, builds claims: `ClaimTypes.Name`, `ClaimTypes.Role`, `ClaimTypes.NameIdentifier`, `ClaimTypes.Email`, custom `AgencyId`, `DisplayName`, `FirstName`, `LastName`
4. Cookie authentication signs the user in
5. Role-based routing: `SuperAdmin` → `AgencyOnboarding/AgencyList`, others → `Home/Index`
6. `SuperAdmin` uses `_SuperAdminLayout.cshtml`, tenant users use `_Layout.cshtml`

The sign-in page uses the Metronic login-3 split: purple `bg-4.jpg` panel with the product logo centered and no welcome text, and the existing POST form on the white side. There is no Sign Up link. The footer is © {current year} InsureGenex with no Privacy, Legal, or Contact links.

#### API (JWT) Login
1. `AuthController.Login(POST)` calls `IMasterLoginService.AuthenticateAsync()`
2. Validates `IsActive` on both user and agency
3. Calls `IMasterLoginService.UpdateLastLoginAsync()` to track last login timestamp
4. `JwtService.GenerateToken()` creates a signed JWT with the same claim set
5. Returns `LoginResponse` (token, username, displayName, role, agencyId, expiresInSeconds)
6. `AuthController.Me()` endpoint returns the authenticated profile from JWT claims (used by Angular on refresh)

### User & Claims Helpers

`UserProfileClaims` (`Helper/UserProfileClaims.cs`) provides extension methods on `ClaimsPrincipal`:
- `GetEmail()`, `GetFirstName()`, `GetLastName()`, `GetDisplayName()`, `GetRoleName()`, `GetAvatarLetter()`, `GetCreatorAgencyUserId()`, `GetAgencyId()`
- `GetAgencyId()` reads the `AgencyId` claim as a positive int. A missing claim, a non-positive value, and SuperAdmin return null. A new row stores that claim in `AgencyID` on the mapped tenant tables (`CompanyMaster`, `CustomersInfo`, `InsuranceTypeMaster`, `LeadManagement`, `LeadStatus`, `Mapping_Company_InsuranceType`, `PolicyDetails`, `PolicyPayment`, and `VehicleDetails`). An update preserves the stored value. `AssignedTo` and `CreatedByUserId` are unchanged. `016_TenantAgencyID.sql` adds the nullable column when it is missing. `CustomerDocuments` and `NomineeMaster` are not mapped. Document metadata lives in `DocumentFiles`.
- `GetDisplayName()` cascading: DisplayName claim → FirstName+LastName → Identity.Name
- Used by layouts and controllers for profile display (header, avatar, sidebar)

### Role Hierarchy

```csharp
public enum Roles { SuperAdmin = 1, AgencyAdmin = 2, Agent = 3 }
```

| Role | AgencyId | Scope | Layout |
|---|---|---|---|
| SuperAdmin | `NULL` | Manage agencies, never accesses tenant DBs | `_SuperAdminLayout.cshtml` |
| AgencyAdmin | Set | Full access to own agency's tenant DB | `_Layout.cshtml` |
| Agent | Set, `IsSubUser=true` | Sub-user under AgencyAdmin, same tenant DB | `_Layout.cshtml` |

### Agency Onboarding (formerly Tenant Onboarding)

SuperAdmin uses `AgencyOnboardingController` to register new agencies:

1. Fills the onboarding form (agency name, code, admin credentials, first/middle/last name)
2. `AgencyOnboardingRepository.OnboardAgencyAsync()`:
   - Restores a new database from `InsureSysManagement_Default.bak`
   - Records the agency in `AgencyDetails` table (DatabaseServer, DatabaseName, encrypted credentials)
   - Inserts the initial `AgencyUsers` record (role=AgencyAdmin)
3. Remote validation checks for duplicate agency codes (`IsAgencyCodeAvailable`), agency names (`IsAgencyNameAvailable`), admin usernames (`IsAdminUsernameAvailable`), and database names (`IsDatabaseNameAvailable`)
4. Edit mode: `GetAgencyByIdAsync()` → `UpdateAgencyDetailsAsync()` (detail fields) + optional `UpdateAgencyAdminUsernameAsync()` (admin username change)
5. `DeactivateAgencyAsync()` for soft-deactivation (invalidates tenant connection cache)

### Sub-User Management

AgencyAdmin manages sub-users via `SubUsersController`:
- Grid: `SubUsers_GetAll_By_AgencyId` stored procedure
- CRUD: `ISubUsersService.CreateSubUserAsync()`, `UpdateSubUserAsync()`, `SoftDeleteSubUserAsync()`, `SetSubUserActiveAsync()`
- Sub-users have `IsSubUser = true` on `AgencyUsersEntity` and `Role = Agent (3)` minimum
- Remote validation: `IsUserNameAvailable` (excludes current user on edit)
- DTO: `SubUserUpsertDto` → `SubUsersRepository`

### Change Password

All roles can change their password via `AccountController.ChangePassword`:
- Uses `IMasterLoginService.ChangePasswordAsync(userId, currentPassword, newPassword)`
- `ChangePasswordViewModel` validates: required fields, min-length 8, complexity regex, no-same-as-old (`IValidatableObject`)
- Updates hash and salt in `AgencyUsers` table

### Settings

`SettingController` configures the agency email gateway, SMS provider, WhatsApp provider, and message templates. Customer reminders are sent by a person from the dashboard. The dashboard GET does not send.

An AgencyAdmin GET loads the single tenant row `AgencyCommunicationSettings` (`AgencyCommunicationSettingsEntity` on `EfdbContext` only). SMTP password, SMS API key, and provider secrets are stored only as ciphertext from the existing `Cryptography` helper. `GetAsync` replaces secrets with empty strings, and the form never displays them. A later save that posts a blank secret keeps the stored ciphertext. A new value is encrypted before it is written. Secrets are not stored on `AgencyDetails`, in appsettings, or in a log.

- `IAgencyCommunicationSettingsService` (`AgencyCommunicationSettingsRepository`) reads and saves that row in the current tenant database.
- `IEmailSender` (`SmtpEmailSender`, MailKit) sends through the saved SMTP host, port, credentials, domain, SSL flag, timeout, and from-address. The password is decrypted only inside the sender, immediately before the network call.
- `IMessagingProviderRegistry` resolves `generic`, `msg91`, or `fast2sms`. Adding a provider is one `IMessagingProvider` class plus one DI registration. The settings page builds fields from `ConfigFields`.
- `ITextMessageSender` (`ProviderTextMessageSender`) reads `SmsProviderKey` and sends through the registry. A `generic` agency still posts `{sender,to,text}` with `X-Api-Key` to the saved HTTPS URL. Existing agencies with a saved gateway URL and API key keep working.
- `IWhatsAppMessageSender` sends through a WhatsApp-capable provider. WhatsApp never falls back to free text.
- AgencyAdmin `POST` actions are anti-forgery protected. SuperAdmin save, test, and template posts return Forbid and do not resolve a tenant connection.
- Existing tenant databases get the original table from `010_AgencyCommunicationSettings.sql` and the provider columns from `021_MessagingProviders.sql`. Startup does not run those scripts.

### Messaging providers

`IMessagingProvider` exposes `ProviderKey`, `DisplayName`, `SupportedChannels`, `ConfigFields`, and `SendAsync`. `ProviderSendRequest` carries the channel, recipient, sender, template id, rendered text, ordered variables, and decrypted config for one call. `ProviderSendResult` carries success, provider message id, a short error code, a safe message, and whether a later automatic run may retry. Provider response bodies and credentials are never copied into the result.

Adapters live in `InsuranceSys.Infrastructure/Messaging/Providers`:

- `generic` — SMS only. Same JSON fields, `X-Api-Key` header, HTTPS-only public-address checks, no-redirect client, and 30 second timeout as the previous sender.
- `msg91` — SMS via `POST https://control.msg91.com/api/v5/flow` with the `authkey` header, `template_id`, and `recipients[].mobiles` plus `VAR1`…; WhatsApp via `POST https://control.msg91.com/api/v5/whatsapp/whatsapp-outbound-message/bulk/` with `integrated_number` and template `body_1`….
- `fast2sms` — SMS DLT route `POST https://www.fast2sms.com/dev/bulkV2` with the `authorization` header, `route=dlt`, `sender_id`, Message ID in `message`, pipe-separated `variables_values`, and 10-digit `numbers`.

Every adapter uses the shared named HttpClient and `OutboundGatewayGuard`. Fixed-host providers also check a hard-coded allow-list. Logs keep the provider key, channel, error code, and agency id only.

Templates live in `dbo.AgencyMessageTemplates`. Tokens are `{{FirstName}}`, `{{PolicyNumber}}`, and `{{DueDate}}`. SMS with no active template falls back to `CustomerReminderTemplates`. WhatsApp with no active template is skipped with "No approved WhatsApp template is set for this occasion."

`ReminderDeliveryService` qualifies, plans, sends, and logs email, SMS, and WhatsApp for the dashboard. WhatsApp requires `CustomersInfo.WhatsAppReminderEnabled`, and for a due reminder also `PolicyDetails.RenewalWhatsAppEnabled`. A Sent log row is never sent again. There is no clock or automatic send.

### Dashboard reminder review

The executive dashboard has two review grids for the signed-in agency. The renewals card is unchanged: "Upcoming Renewals & Due Premium" lists policies due in the next 30 days. Birthdays and anniversaries are one full-width card, "Upcoming Birthdays & Anniversaries", with a filter of All, Birthdays, or Anniversaries, covering the next 7 days. The page posts to `Dashboard/Occasions` and reads `Dashboard_Occasions_GetAll`. The filter does not change the renewals card.

"Today's Lead Follow-ups" sits directly after the sales charts and before the review lists. The page posts to `Dashboard/LeadFollowUps` and reads `Dashboard_LeadFollowUps_GetAll`. The grid uses the same paging, search, sort, and spinner pattern as the occasions grid. The lead list is agency-wide, so this grid is not filtered by `AssignedTo` or `CreatedByUserId`. The Send Reminder button on a lead row is a placeholder and does not send.

Both grids use the customer-list DataTables pattern (`LoadGridData`, the same pager, and horizontal plus vertical scrolling). `Dashboard_PolicyRenewals_GetAll` and `Dashboard_Occasions_GetAll` use the company master shape: a total-count result, then a dynamic page query, with the sort limited to the known columns. They still take the Kolkata `@AsOfDate` and `@WindowDays` from C#. The procedures do not take `AgencyId` and do not read the master database. `Dashboard/Index` renders the empty tables. AgencyAdmin and Agent post to one action per grid. SuperAdmin has no tenant database, so each post returns an empty grid before a tenant connection is opened, and `Dashboard/SendReminder` rejects that role. SuperAdmin cannot send.

Each sales chart card shows the listing spinner until that chart's ApexCharts render finishes. A chart that cannot be drawn clears its own spinner. The stat tiles have no spinner.

`Dashboard/Index` loads the stat tiles and both sales charts from `Dashboard_Overview_Get` for AgencyAdmin and Agent. SuperAdmin still gets zeros and empty charts, and Index does not open a tenant database. `018_DashboardOverview.sql` is applied by hand on an existing tenant, and `001_TenentDB_Schema.sql` creates the procedure for a new tenant. Startup does not run it.

`DashboardChartPeriod` owns the sales-chart period codes Last15Days, CurrentMonth, LastMonth, and Last6Months. Last 6 months is the default and keeps the existing six-month window. The other three periods bucket by day. The dropdown sends only the period code. `Dashboard/SalesCharts` reads `Dashboard_SalesChart_Get` and returns both charts. SuperAdmin receives empty series and does not open a tenant database. The first page render still uses `Dashboard_Overview_Get`.

An existing tenant must have `Dashboard_PolicyRenewals_GetAll.sql` and `019_DashboardOccasions_GetAll.sql` applied by hand. `001_TenentDB_Schema.sql` creates `Dashboard_Occasions_GetAll` for a new tenant. Startup does not run either script. `Dashboard_Birthdays_GetAll` and `Dashboard_Anniversaries_GetAll` remain in the schema and are no longer called.

An existing tenant must have `022_DashboardChartPeriodAndLeadFollowUps.sql` applied by hand. That script creates `Dashboard_SalesChart_Get`, `Dashboard_LeadFollowUps_GetAll`, and `IX_LeadManagement_NextFollowUpDate`. `001_TenentDB_Schema.sql` creates those objects for a new tenant. Startup does not run the script.

A person sends the reminder from the row. The dashboard GET does not send. Renewal uses the customer channel switch (`Customer.SmsReminderEnabled`, `Customer.EmailReminderEnabled`, or `Customer.WhatsAppReminderEnabled`) and the matching policy switch (`PolicyDetails.RenewalSmsEnabled`, `PolicyDetails.RenewalEmailEnabled`, or `PolicyDetails.RenewalWhatsAppEnabled`). Birthday and anniversary use the customer channel switch only. WhatsApp stays off until the customer opts in. There is no clock, hosted service, or automatic send.

Each attempt writes one `CustomerNotificationLog` row per customer, policy, channel, occasion, and date. Birthday and anniversary store policy id 0. A row already marked Sent is not sent again. Dates use Asia/Kolkata. A 29 February birthday or anniversary is shown on 28 February when that year is not a leap year. Plain-text copy is `CustomerReminderTemplates`; the page does not post the message body. Apply `011_CustomerNotificationLog.sql` on each existing tenant. Startup does not run it, and the EF migration `AddCustomerNotificationLog` is not a substitute for that script on a database restored from the `.bak`.

### Caching

Startup selects one singleton `ITenantConnectionCache` and one scoped resolver. Missing `Caching:Provider` means Memory. Selecting Redis requires a restart and shared deployment prerequisites. See [Configuration-driven caching](Developer%20Guide/Configuration_Driven_Caching_Guide.txt) for setup, costs, rollback and 65 pending checks.

- Memory keeps `TenantConnectionCache`, high-priority `tenant_conn_{agencyId}`, 15-minute sliding and 60-minute absolute expiry, and local distributed session. Existing Memory hits do not query Master for ordinary resolution.
- Redis uses a separate scoped resolver. Read the agency pointer and protected candidate, then verify active, non-deleted Master routing with the same SQL builder. Never use Redis to establish authority. Permission binding rejects a mismatch. Normal resolution may return the authoritative replacement. Even a warm hit costs one Master read.
- A random pointer observed before SQL must still match at publication. Only an atomic pointer swap exposes the new expiring value. Invalidation unlinks one pointer. Stale in-flight candidates expire out of reach. A failed unlink or restored pointer cannot bypass Master. Drain existing requests before remapping databases.
- Global Redis shares session through the default distributed cache. Explicit permission-only Redis keeps sessions local. Configure the optional external key directory and matching discriminator together or keep existing Data Protection defaults.
- Permission reuse remains off by default. The dedicated Memory store retains its 2,000-entry bound. Explicit Redis protects the same versioned snapshots with the existing five-minute absolute policy. Neither provider replaces current membership, verified routing, live version reads or post-read consistency checks. Keep reuse off until regression verification.

### Encryption & Security

- **Tenant DB passwords**: AES-256-CBC encryption via `Cryptography.cs` with PBKDF2 key derivation. Master key loaded from `appsettings.json` (`Encryption:MasterKey`) on startup via `Cryptography.Initialize()`.
- **Agency gateway secrets**: the SMTP password, SMS API key, and provider config JSON use the same `Cryptography.EncryptUtf16` / `DecryptUtf16` helper. Ciphertext is stored only on `AgencyCommunicationSettings`. Secrets are decrypted only inside the send call. Phone numbers in logs keep the last four digits.
- **User passwords**: PBKDF2-SHA256 with 100K iterations and 16-byte random salt via `PasswordHasher.cs`. Hash and salt stored separately in `AgencyUsers`.
- **Customer IDs**: AES-encrypted URL-safe tokens via `Cryptography.EncryptUtf16UrlSafe()` / `DecryptUtf16()`. Stored as `EncryptedCustomerId` on the customer row and used in query strings (`/Customer/Policies?cid=`), edit URLs (`/Customer/Edit/{id}`), and `HttpDelete Customer/Delete`. Never put raw numeric `CustomerID` in public links.

### Grid (DataTable) Pattern

List pages use jQuery DataTables backed by server-side stored procedures. The stored proc must return a 2-table `DataSet`:
- `Tables[0]` — single row with `TotalRecords` column
- `Tables[1]` — the actual data rows

`DataTableHelper.BuildGridResponseAsync()` in `Helper/` handles parsing DataTables request params and building the response.

Available stored procedures:
- `Customer_GetAll` — customer list grid
- `Lead_GetAll` — lead list grid
- `CompanyMaster_GetAll` — company master grid
- `AgencyRole_GetAll` — agency-defined role listing grid (tenant)
- `CountryMaster_GetAll` — country master grid
- `StateMaster_GetAll` — state master grid
- `AgencyDetails_GetAll` — agency list grid (Master DB)
- `SubUsers_GetAll_By_AgencyId` — sub-users grid (Master DB, filtered by AgencyId)
- `Dashboard_PolicyRenewals_GetAll` — policies due in the next 30 days (tenant)
- `Dashboard_Occasions_GetAll` — birthdays and anniversaries in the next 7 days (tenant). The page uses this procedure.
- `Dashboard_Anniversaries_GetAll` — unused by the page (tenant)
- `Dashboard_Birthdays_GetAll` — unused by the page (tenant)
- `Dashboard_Overview_Get` — tile counts and six-month sales charts (tenant)
- `Dashboard_SalesChart_Get` — sales charts for one period (tenant)
- `Dashboard_LeadFollowUps_GetAll` — leads whose next follow-up is today (tenant)
- `DocumentFile_Insert`, `DocumentFile_GetByCustomer`, `DocumentFile_GetByPolicy`, `DocumentFile_GetById`, `DocumentFile_SoftDelete` — customer and policy document metadata (tenant)

Customer list (`wwwroot/js/pages/customer/_customer.js`) uses `EncryptedCustomerId` for Edit, Delete, and the Policies count link.

### Insurance Types (master + form-template registry)

`InsuranceTypeId` is never a form key. `InsuranceTypeMaster.InsuranceTypeCode` stores a **template key** resolved by `PolicyFormCatalog` (`PolicyFormTemplateDefinition`).

Templates: `MotorVehicle`, `Health`, `Life`, `PersonalAccident`, `Fire`, `Burglary`, `Standard` (Travel / Home / Marine / Commercial / Liability / TermLife are aliases of Standard).

`IPolicyFormResolver` maps a master row to slug, icon, partial, and prefix. Empty keys fall back to legacy identities 1–4 until `007_InsuranceTypeMaster_FormTemplate.sql` is applied.

**Web handlers** (`IPolicyFormHandler` / `IPolicyFormRegistry` in `InsureSys.WebApp/PolicyForms/`):
- Each template has a handler (Motor, Health, Life, PersonalAccident, Fire, Burglary, Standard) extending `PolicyFormHandlerBase`, registered in `Program.cs`.
- `CustomerController` load / save / validate / `GetPolicyPartial` dispatch through the registry — no template switch.
- `CustomerPolicies.cshtml` renders existing rows via `PolicyFormRegistry.Get(key).RenderExisting(...)`.
- `PolicyFormPersistence` saves `PolicyDetails` and `PolicyPayment`, then the handler's `AfterSaveAsync` saves the product child (`VehicleDetails`, `FirePolicyRiskDetails`, or `BurglaryPolicyRiskDetails`). Load uses `AppendLoadedPolicyAsync`. A missing child row becomes an empty view model. Fire never writes a Burglary row, and the reverse.

To add a **new form layout**: add a `PolicyFormTemplateDefinition` to `PolicyFormCatalog.All`, implement `IPolicyFormHandler` extending `PolicyFormHandlerBase`, and `AddScoped<IPolicyFormHandler, …>` in `RegisterDependency()`. To add a **new product name** only: use Manage Insurance Type (usually Standard).

Master add/edit requires a form template and icon. At most one **active** row may use a specialized template (`IsSpecialized`).

Customer policies load types via `BuildInsuranceTypesForGridAsync()` → `InsuranceTypesForGrid`. Inactive types still appear (greyed). New policies of inactive types are rejected; existing policies (`PolicyId > 0`) can still be saved.

### Customer Policies UI

`CustomerPolicies.cshtml` + `wwwroot/js/pages/customer/customer-policies.js` implement a dynamic multi-policy form.

**Grid / JS**
- `#policy-type-grid-config` JSON drives `PolicyManager.gridConfig` (slug, form collection prefix, standard bucket flag, active flag).
- Add policy: GET `Customer/GetPolicyPartial?insuranceTypeId=&index=&policyNumber=` (legacy `GetMotorPolicyPartial` etc. resolve the active master row for that **template**, not a hardcoded id).
- Dedicated partials: `_MotorPolicyPartial` (includes `_VehicleDetails`), `_HealthPolicyPartial`, `_LifePolicyPartial`, `_PersonalAccidentPolicyPartial`, `_FirePolicyPartial` (includes `_FireRiskDetails`), `_BurglaryPolicyPartial` (includes `_BurglaryRiskDetails`), `_WorkmenCompPolicyPartial` (includes `_WorkmenCompDetails`). Other types: `_StandardPolicyPartial` bound to `StandardPolicies[i]`.
- Shared fields: `_CommonPolicyDetails` (prefix `{PolicyType}Policies[{index}].BasicDetails`) is the only editor for the shared `PolicyDetails` column `PolicyTermYears`. The row order is Policy Number / Insurer, then Policy Start Date / Policy Term (Years), then Policy Due Date, then the premiums. Policy due date is Policy Start Date plus Policy Term (Years) in whole calendar years, minus one day, in the browser, in `CopyForSave`, and on import. A new policy row opens with blank dates and term 1. `PremiumPaymentTermYears` is removed from the form. Existing databases drop that column with `017_DropPremiumPaymentTermYears.sql`. `_PolicyPaymentDetails` is the shared payment partial.
- After AJAX insert, `initializePolicyComponents` re-inits bootstrap-select, datetimepicker, **bootstrap-maxlength** on `.maximum-length-setup`, decimal inputs, then `$.validator.unobtrusive.parse()`.
- **Remove existing policy**: immediate POST `Customer/DeletePolicy` (anti-forgery) then DOM remove. Do not rely on a deferred `RemovedPolicyIds` hidden list.

**Insurer (Company) dropdown**
- Not a static list. Same data as Leads: `IDropDownBinderService.GetCompanyMappedWithInsuranceType(insuranceTypeId)` + `DropdownMapper.ToSelectListItems(source, selectedCompanyId)`.
- `PolicyBasicDetailsViewModel.CompanySelectList` is `[BindNever]` (view-only). Populated in `BuildPolicyDetailsViewModelAsync`, `GetPolicyPartial`, and `RepopulatePolicyDropdownsAsync` (required on invalid `SavePolicies` so dropdowns survive round-trip).
- `_CommonPolicyDetails.cshtml` uses `TwoColsHorizontalDropdown` with `Model.CompanySelectList`. Hidden fields: `InsuranceTypeID`, `PolicyId`, `CustomerID`.
- Leads cascading: `LeadController.GetCompaniesByPolicyType` + `#drpPolicyTypeID` change in `_lead.js`.

**Vehicle Fuel / Plan Type**
- Enums: `InsureSys.WebApp/Models/Enums/PolicyVehicleDropdownCodes.cs` (`PolicyVehicleFuelCode`: PT, DS, PT_CNG; `PolicyVehiclePlanTypeCode`: FULL, TP, OF, COMP). Stored as the enum **name** string.
- `VehiclePolicyDropdowns` builds `SelectListItem` lists from those enums (`Display` for labels).
- `_VehicleDetails.cshtml` binds Fuel and Plan Type from those lists. **Vehicle IDV** remains a decimal text field (`VehicleIDV`).
- Validation: `[VehicleFuelCode]` / `[VehiclePlanTypeCode]` on `PolicyVehicleDetailsViewModel`.

**Fire and Burglary risk**
- Product fields are not columns on `PolicyDetails` and are not a JSON blob. Each product has its own child table, one row per `PolicyId`, the same way Motor stores `VehicleDetails`. There is no `TenantId` column: the tenant database is the isolation boundary.
- `FirePolicyRiskDetails` (`FirePolicyRiskDetailsEntity`) is edited by `_FireRiskDetails.cshtml` at `FirePolicies[i].RiskDetails`. `BurglaryPolicyRiskDetails` (`BurglaryPolicyRiskDetailsEntity`) is edited by `_BurglaryRiskDetails.cshtml` at `BurglaryPolicies[i].RiskDetails`. Partials sit between `_CommonPolicyDetails` and `_PolicyPaymentDetails`.
- Premises columns that the workbook marks as shared (address, city, PIN, occupancy, construction, age, floor, hypothecation bank, prior loss, deductible) are stored on both child rows. A Fire save writes only `FirePolicyRiskDetails`. A Burglary save writes only `BurglaryPolicyRiskDetails`.
- `FirePolicyFormHandler` and `BurglaryPolicyFormHandler` override `AppendLoadedPolicyAsync` and `AfterSaveAsync`. `PolicyFormPersistence.LoadFireRiskAsync` / `SaveFireRiskAsync` (and the Burglary pair) go through `ICustomerService` on `CustomerRepository`. Update finds the row by `PolicyId` and keeps `CreatedOn`. A policy saved before these tables existed opens with an empty risk section until it is saved.
- Coded fields store the enum name. Lists come from `FireBurglaryPolicyDropdowns` (`FireBurglaryPolicyDropdownCodes.cs`). Labels are the workbook wording. Membership is checked by `FireBurglaryPolicyCodeValidationAttributes`. On an invalid `SavePolicies` post, those lists are rebuilt from the posted code in the partial. `RepopulateDropdownsAsync` still refills the insurer list.
- Workbook conditionals, not extra required flags: previous-loss detail when history is set; hazardous-goods detail when that flag is set; at least one Fire sum insured greater than 0; at least one of stock-in-trade or cash-in-safe greater than 0; first-loss percentage when coverage is `FirstLoss`; safe make and model when cash in safe is greater than 0. Hypothecation bank stays optional because the sheet has no financed flag.
- Existing tenant: run `InsuranceSys.Infrastructure/App_Data/SPs/008_FireAndBurglaryRiskDetails.sql` on that tenant database. The app does not run it. The same tables are in the full baseline `App_Data/Schema/001_TenentDB_Schema.sql`. EF migration `AddFireAndBurglaryRiskDetails` creates only these two tables. Its `Up` was trimmed so it does not recreate tables that already exist on a restored tenant. Do not run it in place of the script on a live tenant, and do not edit the `.bak`.

**Workmen's Compensation**
- Product fields are not columns on `PolicyDetails`. `PolicyWorkmenCompDetails` (`PolicyWorkmenCompDetailsEntity`) is one child row per `PolicyId`. There is no `TenantId` column: the tenant database is the isolation boundary.
- `_WorkmenCompDetails.cshtml` edits the row at `WorkmenCompPolicies[i].RiskDetails`. The partial sits between `_CommonPolicyDetails` and `_PolicyPaymentDetails`.
- `ContractorName` is required only when `IncludesContractWorkers` is true, and it is cleared when that flag is false. `PolicyBasis` stores the enum name (`NamedBasis` or `UnnamedBasis`).
- `WorkmenCompPolicyFormHandler` overrides `AppendLoadedPolicyAsync` and `AfterSaveAsync`. `PolicyFormPersistence.LoadWorkmenCompAsync` / `SaveWorkmenCompAsync` go through `ICustomerService` on `CustomerRepository`. Update finds the row by `PolicyId` and keeps `CreatedOn`. A policy saved before this table existed opens with an empty WC section until it is saved.
- Existing tenant: run `InsuranceSys.Infrastructure/App_Data/SPs/023_PolicyWorkmenCompDetails.sql` by hand. Startup does not run it. The EF migration is not a substitute on a database restored from the `.bak`.

**Customer CRUD**
- `CustomerController` uses tenant cookie roles `AgencyAdmin,Agent` (SuperAdmin excluded) and enforces the ten `Permissions.Customers.*` codes through `RequirePermission`, `PermissionOperationAuthorizer`, and DataProtection form/assignment tickets (see Phase 14 below). All eight policy endpoints on `CustomerController` remain explicitly `AgencyAdmin`-only.
- Soft-delete: `HttpDelete Delete(string id)` requires `Customers.Delete` and antiforgery, decrypts the single token, and calls agency-scoped `ICustomerService.DeleteAsync(customerId, agencyId)`.
- After save "with policies" (AgencyAdmin only), redirect uses stored `EncryptedCustomerId`.
- Customer assignment uses `CustomerAssignmentHelper` (leaving legacy `MappedAgencyUser` unchanged). Blank on insert uses the creator; blank on edit preserves stored assignment.
- My Leads conversion uses the Phase 13 workflow with dynamic `Customers.Edit` destination gating (Phase 14). The default Lead_GetAll mode displays leads whose ConvertedCustomerID is null. Mode 1 displays leads with a stored link. Existing tenant schema and Lead_GetAll still require the previously documented 015 deployment.

### Customer bulk import

- The customer list has no import button and no import panel. `Customer/ImportCustomers` no longer exists.
- The workbook download remains GET `Customer/DownloadImportTemplate`, because the Upload Customers & Policies page still calls it.
- The upload itself is only POST `CustomerImport/Upload` through `ICustomerImportService`.
- The downloaded workbook lists that tenant's active companies, countries, and states in dropdowns. Country and state cells use `CODE - Name`, and the state list follows the selected country. The Lists sheet is not imported.
- Deduplication uses Mobile + First Name. A matched customer is not updated. A row with no policy cells inserts only the customer, and a matched customer on that row is skipped.
- Each sheet maps to one policy template key. The Excel customer and policy import has no Workmen's Compensation sheet, so WC policies cannot be bulk imported yet.
- ClosedXML is used for workbook generation and reading, in `InsureSys.WebApp` only.
- `CustomerImportController` (tenant cookie roles `AgencyAdmin,Agent`, `RequirePermission(Permissions.Customers.Import)`) serves the Upload Customers and Policies page at `/CustomerImport`. Upload requires `Customers.ViewContactDetails` before parsing because deduplication matches on Mobile + First Name, and policy-bearing rows enforce `Policies.Create`, `Policies.EditPremium`, and `Policies.EditPayment` before duplicate checks or writes. Template download requires `Customers.DownloadImportTemplate`.
- File checks and the call into `CustomerWorkbookImporter` go through `ICustomerImportService` / `CustomerImportService` (Scoped, web app). Only `CustomerImport/Upload` uses it. The JSON shape is `{ success, imported, skipped, errors }`.
- The page uses the bundled Metronic Dropzone single-file widget and posts to `/CustomerImport/Upload` with the antiforgery token.

### Html helpers and maxlength

`HtmlHelpers` add class `maximum-length-setup` (and `maxlength` when `maxlength > 0`) on text inputs. Global init is `wwwroot/assets/js/pages/crud/forms/widgets/bootstrap-maxlength.js` (runs once on document ready). **AJAX-added policy rows must call `initializeBootstrapMaxlength($policy)`** with the same warning/limit CSS classes; the plugin in `plugins.bundle` has no `maxlength('destroy')`.

### Dependency Registration

All service registrations are in `Program.cs → RegisterDependency()`. When adding a new feature:
1. Define the interface in `InsuranceSys.Application/Interface/`
2. Implement it in `InsuranceSys.Infrastructure/Repositories/`
3. Register in `RegisterDependency()` as `AddScoped<IXxxService, XxxRepository>()`
4. Add AutoMapper mappings to `Utility/ViewModelDtoMapping.cs` if new ViewModel-Entity pairs are needed

Key registrations:
- `JwtService` — **Singleton** (stateless, uses IConfiguration)
- `ITenantConnectionCache` — **Singleton** (Memory by default or protected Redis)
- `ITenantConnectionResolver` — **Scoped** (uses MasterDbContext which is scoped)
- `IEFdbContextProvider`, `ISqlConnectionProvider`, `IAdoNetDBContext` — **Scoped** (one per request, tenant-aware)
- `MasterDbContext` — **Scoped** via `AddDbContext` (Master DB operations, EF retry on failure enabled)
- `IMasterLoginService`, `IAgencyOnboardingService`, `ISubUsersService` — **Scoped** (Master DB services)
- `ICustomerService`, `ILeadService`, `IInsuranceTypeService`, `ICompanyService`, `ICountryService`, `IStateService`, `ILeadStatusService` — **Scoped** (tenant-scoped services)
- `CustomerWorkbookImporter` — **Scoped** (`InsureSys.WebApp` only; ClosedXML template download and import)
- `ICustomerImportService` → `CustomerImportService` — **Scoped** (`InsureSys.WebApp`; file checks, then `CustomerWorkbookImporter`. Used by `CustomerImport/Upload` only)
- `IPolicyFormResolver`, `PolicyFormPersistence` — **Scoped**
- `IPolicyFormHandler` — **Scoped** (7 handlers: Motor, Health, Life, PersonalAccident, Fire, Burglary, Standard)
- `IPolicyFormRegistry` — **Scoped**
- `IDropDownBinderService` → `DropDownBinderRepository` — **Scoped** (companies by insurance type, states by country, etc.)
- `ILoginService` → `LoginRepository` — **Scoped** (legacy tenant-side login)
- `IAmazonS3` (`AmazonS3Client`) — **Singleton** (Cloudflare R2 S3-compatible client)
- `IFileStorageService` → `R2FileStorageService` — **Scoped**
- `IUploadContentValidator` → `UploadContentValidator` — **Scoped**
- `IValidateOptions<ObjectStorageOptions>` → `ObjectStorageOptionsValidator` — **Singleton**
- `IEmployeePermissionResolver` → `EmployeePermissionResolver` — **Scoped**
- `IAuthenticatedCallerAccessor` → `AuthenticatedCallerAccessor` — **Scoped**
- `ICurrentUserPermissionService` → `CurrentUserPermissionService` — **Scoped**
- `IPermissionCacheStore` → `MemoryPermissionCacheStore` or `DisabledPermissionCacheStore` — **Singleton**
- `IPermissionCacheCoordinator` → `PermissionCacheCoordinator` — **Scoped**
- `PermissionCacheOptions` — **Singleton**, bound from `PermissionCache`

### Master DB Seeding

On application startup, `Program.cs` calls `masterDb.Database.EnsureCreatedAsync()` and `masterDb.SeedSuperAdminAsync()`:
- If no `superadmin` user exists → creates one with default password (`SuperAdmin@2026#`), hashed via `PasswordHasher`
- If `superadmin` exists with `PasswordHash = "PENDING_APP_SEED"` → re-hashes the default password (supports SQL script pre-seeding)

### Logging

Serilog is configured to write to a SQL Server table (`AppLogs`, auto-created in Master DB):
- Minimum level: `Information`
- Microsoft and System namespaces overridden to `Fatal` (effectively suppressed)
- `ILogger<T>` is injected in controllers and middleware; repositories rely on the global exception handler to log unhandled exceptions.

### Middleware Pipeline (Order)

```
UseSession()
UseHttpsRedirection()
UseStaticFiles()
UseRouting()
UseCors("AngularPolicy")
UseMiddleware<ExceptionHandlingMiddleware>()
UseAuthentication()
UseAuthorization()
MapControllers()                    ← attribute-routed API controllers
MapControllerRoute(default)        ← MVC: {controller=Login}/{action=Login}/{id?}
```

### Frontend Libraries

- Bootstrap + custom Keenthemes theme assets under `wwwroot/assets/`
- Bootstrap-Select (`selectpicker`) — must be re-initialized on dynamically added DOM: call `$select.selectpicker('destroy')` then `selectpicker()` again
- Datetimepicker: class `kt_datetimepicker_6`, format `yyyy/mm/dd`
- bootstrap-maxlength: class `maximum-length-setup`; re-apply on AJAX policy partials (see Customer Policies UI)
- Toastr for notifications
- SweetAlert2 (`Swal`) for delete/remove confirmations
- jQuery Unobtrusive Validation for server-side model attribute mirroring
- `bs4-data-api-compat.js` — Bootstrap 4 data-API compatibility shim

### Configuration

**Connection string**: `appsettings.json` → `ConnectionStrings:MasterConnection` points to the Master DB (`InsureSysManagement_Master`). Tenant DB connection strings are stored encrypted in the `AgencyDetails` table and resolved at runtime.

**Development master override**: `ConnectionStrings:LocalMasterConnection` (optional). When `ASPNETCORE_ENVIRONMENT` is `Development` and `LocalMasterConnection` is non-empty, `InsureSys.WebApp/Program.cs` adds an in-memory configuration layer that sets `ConnectionStrings:MasterConnection` to that value so Serilog (`AppLogs` sink), `MasterDbContext`, and all Infrastructure `GetConnectionString("MasterConnection")` calls use the local server without code changes. If `LocalMasterConnection` is empty or missing, `MasterConnection` from appsettings / user-secrets / environment is used unchanged. Set via `appsettings.Development.json`, user secret `ConnectionStrings:LocalMasterConnection`, or env `ConnectionStrings__LocalMasterConnection`. Non-Development hosts never apply this merge (e.g. Docker continues to use `ConnectionStrings__MasterConnection` only).

**Encryption key**: `appsettings.json` → `Encryption:MasterKey`. Override via User Secrets (secrets ID: `e1d078a8-fcfc-4efc-8e61-949e04a0f5f7`) or environment variables in production.

**Tenant provisioning**: `appsettings.json` → `TenantProvisioning` section configures backup file path, SQL Server backup path (for non-dev), and fallback-to-migrations flag. In Development, restores from `InsureSys.WebApp/App_Data/{BackupFileName}`.

**Cache**: `appsettings.json` → `TenantCache` section configures sliding and absolute expiration for tenant connection string cache.

**JWT**: `appsettings.json` → `JwtSettings` section (`SecretKey`, `Issuer`, `Audience`, `ExpiryMinutes`). Override `SecretKey` via User Secrets or environment variables in production.

**CORS**: `appsettings.json` → `Cors:AllowedOrigins` string array. Default allows Angular dev server on `localhost:4200`.

**Master user seed**: `appsettings.json` → `MasterUesrsCredentials` section (username, password) — reference credentials for documentation; actual seeding is done in `MasterDbContext.SeedSuperAdminAsync()`.

**Documents**: `appsettings.json` → `Documents` section holds file-count limits, display-name length, `DeleteObjectOnRemove`, and the customer and policy document type lists. Size and extension limits stay on `ObjectStorage`.

### Object storage

Cloudflare R2 is reached through AWSSDK.S3 behind `IFileStorageService`. The implementation lives in `InsuranceSys.Infrastructure/Storage`. Each environment uses one private bucket. Credentials come only from user secrets or environment variables. Object keys are server-generated under `agency/{agencyId}/...`. Access is by a pre-signed URL of at most 15 minutes after an application permission check. `CustomerDocuments` stays unmapped and unused. `StorageDiagnosticsController` was removed when document management was added.

Registrations: `AmazonS3Client` as Singleton, `IFileStorageService` as Scoped, `IUploadContentValidator` as Scoped, `ObjectStorageOptions` validated on startup, `DocumentOptions` validated on startup, `IDocumentRepository` as Scoped, and `IDocumentService` as Scoped.

### Document management

AgencyAdmin users attach, list, view, download, and remove documents on a saved customer (`AddEditCustomer`) and on each saved policy (`CustomerPolicies`). A new customer or policy can select documents on the same form. Those files stay in the browser until Save succeeds. The save request does not include the files. After the save returns the new customer or policy id, the browser uploads the selected documents to `Documents/Upload`. A failed save uploads nothing. A save with no selected documents still uses the normal form post. SuperAdmin has no tenant database and receives Forbid on every `Documents` action. Agent and SuperAdmin receive Forbid. Customer pages still authorize AgencyAdmin.

Metadata is stored in tenant table `dbo.DocumentFiles`. `PolicyID` null means a customer-level document. Reads and writes filter by `AgencyID` and exclude `IsDeleted` rows. Soft-deleted customers or policies do not expose their documents. `020_DocumentFiles.sql` creates the table and procedures on an existing tenant. `001_TenentDB_Schema.sql` creates them for a new tenant. Startup does not run either script. `CustomerDocuments` is unchanged.

`Documents` in `appsettings.json` holds `MaxFilesPerRequest`, `MaxFilesPerCustomer`, `MaxFilesPerPolicy`, `MaxDisplayNameLength`, `DeleteObjectOnRemove`, `CustomerDocumentTypes`, and `PolicyDocumentTypes`. Size and extension limits stay on `ObjectStorage:MaxUploadBytes` and `ObjectStorage:AllowedExtensions`. The upload validator signature table is the only place a new extension needs a leading-byte rule. Startup fails when `AllowedExtensions` contains an extension with no signature. The request body limit is `MaxFilesPerRequest × MaxUploadBytes` plus a small overhead.

Upload flow in `IDocumentService`: validate the configured type, validate size/extension/signature, check the per-customer or per-policy count, build the key with `StorageKeyBuilder.BuildPolicyDocumentKey`, upload through `IFileStorageService`, then insert metadata. If the insert fails after the upload, the object is deleted. A multi-file request reports a result per file. The original file name is metadata only.

`DocumentsController` routes: GET `Documents/List`, POST `Documents/Upload`, GET `Documents/Download` (inline view redirects to a pre-signed URL; attachment download returns the file from the app), POST `Documents/Delete`. Customer, policy, and document ids in URLs and form posts are encrypted tokens. Download and delete authorize the caller for the document's customer. Delete is a soft delete. When `DeleteObjectOnRemove` is true, the object is also removed from R2.

The reusable UI is `Views/Customer/_DocumentsSection.cshtml` plus `wwwroot/js/pages/customer/documents.js`. `_CommonPolicyDetails` includes that partial once for every policy card. The browser reads limits from data attributes rendered from server options. When selected documents are present, `SaveCustomer` and `SavePolicies` accept `X-Requested-With: XMLHttpRequest` and return JSON with the saved ids and redirect URL. The page then uploads the documents and follows that redirect. If a document upload fails after the save, the customer or policy stays saved and the page remains open so the upload can be retried.

### Agency role listing (Phase 01)

Platform roles (`SuperAdmin`, `AgencyAdmin`, `Agent`) stay on the `Roles` enum and on `AgencyUsers`. They are unchanged. Agency-defined business roles such as Sales Executive live in tenant table `dbo.AgencyRoles` (`AgencyRoleEntity`). The same role name may exist in two tenant databases. There is no `AgencyID` column: the tenant database is the isolation boundary. `CreatedByUserId` and `ModifiedByUserId` store master `AgencyUsers.UserId` and are not foreign keys. The table does not reference the legacy tenant `UsersInfo` table.

Phase 01 introduced listing infrastructure. `AgencyRoleController` is authorized for `AgencyAdmin` only. GET `Roles` (`AgencyRole/ListOfRoles`) renders `Views/AgencyRole/ListOfRoles.cshtml`. POST `AgencyRole/GetData` uses `DataTableHelper.BuildGridResponseAsync` and `IAgencyRoleService` / `AgencyRoleRepository`, which call `AgencyRole_GetAll` through `IAdoNetDBContext`. The listing shows serial number, role name, description, and active or inactive status. Soft-deleted rows are excluded. Inactive rows stay visible. Search covers role name and description. Sort is limited to `RoleName`, `Description`, and `IsActive`, with `RoleId` as the secondary order. Phase 02 adds the Add Role button and an Edit action; listing pagination, search, sort, serial numbers, status badges, and tenant isolation stay the same. Phase 03 extends `AgencyRole_GetAll` so each listing row also returns `RowVersion`. The controller converts that SQL Server rowversion to a Base64 string in the JSON grid payload and does not show it as a column. The page script is `wwwroot/js/pages/agencyrole/_agencyrole.js`, loaded as the sibling `.min.js`. The tenant sidebar shows Access Management → Roles only for AgencyAdmin. `_SuperAdminLayout.cshtml` is unchanged. Sub Users stays in the user panel.

`RegisterDependency()` registers `IAgencyRoleService` as Scoped to `AgencyRoleRepository` and `IAgencyRolePermissionService` as Scoped to `AgencyRolePermissionRepository`. `EfdbContext` maps `EFAgencyRoles`, `EFAgencyRolePermissions`, and `EFAgencyPermissionAuditLogs`. Phase 08 adds employee role assignment. Phase 09 calculates inherited employee permissions. Phase 11C adds the server authorization framework. Phase 11D adds opt-in Razor permission tag helpers. Phase 11E adds the opt-in JavaScript and DataTables permission bridge. Business screens stay on their current role attributes until a later phase opts a module in.

Existing tenant: run `InsuranceSys.Infrastructure/App_Data/SPs/024_AgencyRoles.sql` by hand. Startup does not run it. `001_TenentDB_Schema.sql` creates the table and procedure for a new tenant. The EF migration is not a substitute on a database restored from the `.bak`. Do not edit the `.bak`. Phase 02 needs no new SQL script. Phase 03 needs `025_AgencyRole_GetAll_RowVersion.sql` on an existing tenant so the listing procedure returns `RowVersion`.

### Agency role add and edit (Phase 02)

AgencyAdmin can create and edit agency-defined roles. GET `Roles/Add` and GET `Roles/Edit/{id}` render the shared `Views/AgencyRole/AddEditRole.cshtml`. POST `AgencyRole/SaveRole` creates or updates. GET or POST `AgencyRole/IsRoleNameAvailable` is the remote uniqueness check. Every action stays AgencyAdmin-only. Agent, SuperAdmin, and anonymous callers cannot open these endpoints. Save requires an anti-forgery token. The caller agency and `AgencyUsers.UserId` come from claims, never from the form.

The form edits Role Name and Description only. Role Name is required after trim, at most 100 characters, and unique among non-deleted roles in the current tenant, ignoring case. Description is optional, at most 500 characters, trimmed, and stored as null when blank. Internal spaces stay. Hidden `RoleId` and `RowVersion` are untrusted. Status, delete flag, and audit fields are not on the form and are ignored if posted.

`IAgencyRoleService` adds `GetByIdAsync`, `IsRoleNameAvailableAsync`, `CreateAsync`, and `UpdateAsync`. The repository still lists through ADO.NET. Lookup, uniqueness, insert, and update use EF Core on `EFAgencyRoles`. Create sets `IsActive = true`, `IsDeleted = false`, `CreatedByUserId` from the signed-in user, `CreatedOn` in UTC, and leaves modification audit null. Update loads the non-deleted row, compares the submitted `RowVersion`, and changes only Role Name, Description, `ModifiedByUserId`, and `ModifiedOn`. A stale token raises a concurrency conflict and does not overwrite the newer row. The filtered unique index `UX_AgencyRoles_RoleName_NotDeleted` remains the last duplicate guard, including two saves at the same time. Soft-deleted names can be reused. The same name in another tenant database is allowed.

`AgencyRoleViewModel` carries RoleId, RoleName, Description, RowVersion, and IsEditMode. AutoMapper maps to and from `AgencyRoleEntity` and ignores status and audit members. After a successful save the browser returns to the Roles listing and shows "Role created successfully." or "Role updated successfully." A missing or soft-deleted id returns to the listing with "No such record exists". A concurrency conflict keeps the posted values and offers a reload link.

Employee role assignment remains a later phase. Phase 05 stores role permission grants and still does not assign roles to employees. The Phase 02 testing guide is `Developer Guide/Phase02_Add_Edit_Roles_Guide.txt`. Editing an inactive role still does not change `IsActive`. Inactive role names stay reserved. Soft-deleted names can still be reused.

### Agency role activation, deactivation, and soft delete (Phase 03)

AgencyAdmin can finish the role lifecycle from the Roles listing. An active role shows Edit, Manage Permissions, Clone Role, Deactivate, and Delete. An inactive role shows Edit, Manage Permissions, Clone Role, Activate, and Delete. Only one status action is shown. There is no separate status page or modal form. Employee Assignment is not on this listing.

POST `AgencyRole/SetActive` accepts `RoleId`, `IsActive`, and `RowVersion`. POST `AgencyRole/Delete` accepts `RoleId` and `RowVersion`. Both require an anti-forgery token and stay AgencyAdmin-only. Agent, SuperAdmin, and anonymous callers are rejected before tenant data is read. A missing target status is rejected; it is not treated as inactive. Agency id, audit user ids, and tenant connection details are not accepted from the browser.

`IAgencyRoleService` adds `SetActiveAsync` and `SoftDeleteAsync`. Activation and deactivation share that one status operation. The repository loads the role by id from the current tenant, including a deleted row so a deleted role can be distinguished from a missing role. A missing role returns not found. A deleted role cannot be edited, activated, or deactivated. If the submitted `RowVersion` does not match the stored token, the write is rejected with "This role has been modified by another user. Please review the latest details and try again." and the newer row stays. If the role is already in the requested active state, the repository does not write. Otherwise it updates only `IsActive`, `ModifiedByUserId`, and `ModifiedOn`. Soft delete sets `IsDeleted = true` and `IsActive = false` and keeps the historical row, including creation audit. It does not call `Remove` or run a physical `DELETE`. Role name and description are not overwritten.

The listing script asks for confirmation with SweetAlert2 before every activate, deactivate, and delete. The role name is shown as text. Cancel sends no request. Confirm sends one AJAX POST and ignores further clicks until the request finishes. Success and failure use Toastr. After success, or after a concurrency conflict, the existing DataTable reloads through its AJAX path and keeps search, sort, page size, and the current page where possible. Deleting the last row on a page moves to the previous page. The browser page is not reloaded.

An inactive role stays on the listing and can be edited or activated again. A deleted role leaves the listing, stays in `dbo.AgencyRoles`, cannot be opened at its old Edit URL, and no longer reserves its name. Phase 03 does not assign roles to employees and does not enforce employee business permissions. Employee-role assignment is not in this repository, so Phase 03 does not create a mapping table or a placeholder assignment check.

Phase 08 now prevents role deletion while employee assignments exist, with transactional protection. Deactivating a role still keeps those assignments and does not revoke employee business permissions.

Existing tenant: after `024_AgencyRoles.sql`, run `InsuranceSys.Infrastructure/App_Data/SPs/025_AgencyRole_GetAll_RowVersion.sql` by hand, or run `AgencyRole_GetAll.sql` if that canonical procedure file is the one being applied. Startup does not run either script. `001_TenentDB_Schema.sql` already creates the updated procedure for a new tenant. There is no new table, column, or EF migration. Do not edit historical numbered scripts or the `.bak`. The Phase 03 testing guide is `Developer Guide/Phase03_Role_Lifecycle_Guide.txt`.

### Agency role permission catalogue and matrix (Phase 04)

Phase 04 adds a centralized permission catalogue and a Manage Permissions preview page. Permission definitions live in application code under `InsuranceSys.Domain/Permissions`. They are shared by every agency. The catalogue does not store agency grants, employee assignments, or checkbox state.

`Permissions` holds stable `Module.Operation` codes such as `Customers.View`. Display names can change later without changing those codes. `PermissionDefinition` carries Code, DisplayName, Description, ModuleKey, Action, Category, DisplayOrder, and RequiredPermissions. `PermissionModuleDefinition` carries ModuleKey, DisplayName, Description, IconClass, DisplayOrder, group labels, and the module permissions. `PermissionAction` is View, Create, Edit, Delete, Import, Export, or Advanced. The matrix labels Create as Add. `PermissionCategory` is Standard or Advanced.

`PermissionCatalog` builds the modules once, validates them, and exposes ordered modules, ordered permissions, lookup by code, lookup by module key, existence checks, and standard or advanced permissions for a module. Lookups use `FrozenDictionary` with ordinal ignore-case comparison. Initialization rejects an empty code, a missing display name, a duplicate module key, a duplicate permission code including a case-only duplicate, a code longer than 120 characters, an unknown module reference, and two standard permissions in the same module and action cell. Invalid definitions throw; they are not skipped. There is no database query, memory cache, Redis, assembly scan, or external permission file.

The implemented catalogue has 11 modules and 58 permissions: 37 standard and 21 advanced. Modules are Dashboard, Customers, Leads, Policies, Documents, Communications, Company Master, Insurance Type Master, Country Master, State Master, and Lead Status Master. Customers.Export and Leads.Export are omitted because export is not implemented. Reminder history is omitted because there is no employee history screen. Role administration, Sub Users, agency settings, SuperAdmin onboarding, login, and Demo pages stay outside the employee catalogue.

GET `Roles/ManagePermissions/{id}` (`AgencyRole/ManagePermissions`) is AgencyAdmin-only. Agent and SuperAdmin are rejected by the controller authorize filter. The action reads the caller from claims, loads the non-deleted role, including an inactive role, and builds `RolePermissionViewModel` from the catalogue. A missing or deleted id returns to the Roles listing. AgencyId is not accepted from the browser. Phase 05 loads stored grants and adds POST `AgencyRole/SavePermissions`.

`Views/AgencyRole/ManagePermissions.cshtml` renders the role name, description, status, module count, permission count, and a live selected count. Phase 05 replaces the preview alert with a notice that saved permissions are assigned to the role and that employee enforcement comes later. An inactive role shows an extra inactive notice and is not activated. The matrix is generated from the ViewModel. Unsupported cells show a muted dash. Advanced sections expand in the page. `wwwroot/js/pages/agencyrole/role-permissions.js` handles checkbox counts, advanced expand or collapse, unsaved-change tracking, and the permission save. It does not use localStorage, sessionStorage, or cookies. The listing script `_agencyrole.js` adds the Manage Permissions action. Both scripts load as `.min.js`.

Phase 04 introduced the catalogue and matrix. Phase 05 stores role permission grants. Phase 06 adds dependencies and bulk selection. To add a permission, add a constant in `Permissions.cs`, register it in `PermissionCatalog` with any prerequisite codes, and rebuild. Registering a permission does not authorize the matching controller action. Phase 04 needs no SQL script. The Phase 04 testing guide is `Developer Guide/Phase04_Permission_Catalogue_Matrix_Guide.txt`.

### Agency role permission persistence (Phase 05)

Phase 05 stores granted permissions for an agency role in the current tenant database. Permission definitions stay in `PermissionCatalog`. A missing grant row means the role does not have that permission. There is no `IsAllowed` column and no permission-definition table.

`dbo.AgencyRolePermissions` stores `RoleId`, canonical `PermissionCode`, `GrantedByUserId`, and `GrantedOn`. The primary key is `(RoleId, PermissionCode)`, with a case-insensitive `PermissionCode` collation that matches the catalogue. `RoleId` references `dbo.AgencyRoles` with NO ACTION. `GrantedByUserId` is master `AgencyUsers.UserId` and is not a foreign key. `dbo.AgencyPermissionAuditLog` records `PermissionGranted` and `PermissionRevoked` rows. One successful save that changes grants writes one `ChangeSetId` for every audit row in that save. `TargetUserId` stays null for role-level changes. Audit rows are append-only. Index `IX_AgencyPermissionAuditLog_RoleId_ChangedOn` supports later history reads. Phase 05 does not add an audit listing screen.

`AgencyRolePermissionEntity` and `AgencyPermissionAuditLogEntity` map those tables. They are registered only on `EfdbContext`. `IAgencyRolePermissionService.GetRolePermissionsAsync` loads a non-deleted role, including an inactive role, its granted codes, and its `RowVersion`. `SaveRolePermissionsAsync` validates the catalogue, compares the submitted `RowVersion`, calculates grant and revoke differences with hash sets, and writes only those differences. Unchanged grants keep their original `GrantedByUserId` and `GrantedOn`. Obsolete stored codes stay in the table, are not shown as selectable permissions, and are not deleted by an unrelated save.

POST `AgencyRole/SavePermissions` accepts `SaveRolePermissionsRequest`: `roleId`, Base64 `rowVersion`, `selectedPermissionCodes`, `confirmRemoveAll`, and `catalogVersion`. It does not accept agency, administrator, or audit fields. The action requires an anti-forgery token and stays AgencyAdmin-only. A missing permission collection is rejected and does not clear grants. An empty collection is accepted only when the administrator confirmed removal of every current grant. Invalid or unknown codes reject the whole request. Duplicate submitted codes reject the whole request. `PermissionCatalog.Version` is a SHA-256 fingerprint of the ordered catalogue codes. A page opened against an older catalogue must reload.

The save runs in one tenant transaction through the EF retry execution strategy. Actual changes update `AgencyRoles.ModifiedByUserId` and `ModifiedOn`, which advances `RowVersion`. A stale token, a later role edit, activation, deactivation, or delete rejects the save and writes no audit rows. A no-change save does not write grants, audit rows, or a new `RowVersion`. Phase 06 validates prerequisites before this persistence path. Employee permission resolution, employee overrides, permission caching, and application-wide enforcement are not implemented. Existing employee access is unchanged.

Existing tenant: after `024_AgencyRoles.sql` and `025_AgencyRole_GetAll_RowVersion.sql`, run `InsuranceSys.Infrastructure/App_Data/SPs/026_AgencyRolePermissions.sql` by hand. Startup does not run it. `001_TenentDB_Schema.sql` creates both tables for a new tenant. The EF migration is not a substitute on a database restored from the `.bak`. Do not edit historical numbered scripts or the `.bak`. The Phase 05 testing guide is `Developer Guide/Phase05_Role_Permission_Persistence_Guide.txt`.

### Agency role permission dependencies and selection (Phase 06)

Phase 06 adds prerequisite rules and selection tools to Manage Permissions. It does not assign roles to employees and does not enforce these permissions on application screens.

`PermissionDefinition.RequiredPermissions` holds prerequisite catalogue codes. Definitions stay in `PermissionCatalog`. There is no dependency table, no new stored procedure, and no EF migration. `PermissionCatalog.Version` hashes ordered codes and each permission's prerequisite list, so a page opened before a dependency change must reload.

`PermissionDependencyResolver` builds forward and reverse lookups once from the catalogue. It returns direct and transitive prerequisites, direct and transitive dependents, a required-permission map for the browser, and a validation result that names each missing prerequisite. Catalogue initialization rejects an empty prerequisite, a self-reference, a duplicate prerequisite, an unregistered code, and a circular path. Invalid definitions throw; they are not skipped.

Implemented prerequisites follow the current screens. Customer create, edit, delete, import, assign, contact view, and status change require `Customers.View`. Contact edit requires `Customers.Edit` and `Customers.ViewContactDetails`. Import-template download requires `Customers.Import`. Lead create, edit, delete, assign, and convert require `Leads.View`. `Leads.Convert` does not require `Customers.Create` or `Customers.View`, because conversion creates the customer from the lead list and must not grant general customer creation or customer listing. Policy view requires `Customers.View`, because policies open from the customer listing. Other policy operations require `Policies.View`. Premium edit requires `Policies.ViewPremium` and `Policies.Edit`. Payment edit requires `Policies.ViewPayment` and `Policies.Edit`. Renewal preferences require `Policies.Edit`. Document view requires `Customers.View` and does not require `Policies.View`. Document upload, download, and delete require `Documents.View`. Dashboard widgets require `Dashboard.View` only. Reminder channels each require `Customers.View` and `Dashboard.View`, stay independent of each other, and do not require `Leads.View`. Master create, edit, and delete require that master's view permission. Activate and deactivate on a master stay part of edit. `Customers.Export` and `Leads.Export` are still absent, so those proposed rules are not implemented.

GET `Roles/ManagePermissions/{id}` still loads stored grants as they were saved. If those grants miss a current prerequisite, the page shows a warning and highlights the dependent permissions. It does not write grants and does not auto-select the missing prerequisites. Resolve Missing Dependencies adds those prerequisites to the temporary selection only. The administrator can instead clear the dependent permission.

The matrix script reads server-generated dependency metadata. Selecting a permission selects its transitive prerequisites. Clearing a prerequisite clears its transitive dependents. Clearing a dependent permission leaves its prerequisites selected. Select All, module checkboxes, and standard column checkboxes support checked, unchecked, and indeterminate states. Search matches module name, permission name, description, and code without changing selections. While a search is active, bulk selection applies to matching permissions and still selects hidden prerequisites. Clearing matching permissions that would also clear hidden dependents asks for confirmation. Expand All and Collapse All change only advanced-section visibility. Save still posts the complete selected set, including permissions hidden by search.

POST `AgencyRole/SavePermissions` still uses the Phase 05 differential save, transaction, rowversion, catalogue version, empty-selection confirmation, and audit `ChangeSetId`. After catalogue-code validation, `PermissionDependencyResolver.Validate` rejects a selection that misses a direct or transitive prerequisite. The rejection writes no grants, revokes, audit rows, or new `RowVersion`. The server does not add missing prerequisites. An explicitly confirmed empty selection remains valid. Automatically selected or cleared permissions are audited only when the administrator saves.

To add a future dependency, put the prerequisite codes on that permission in `PermissionCatalog`, rebuild, and update the Phase 06 testing guide. Do not copy the dependency list into JavaScript. Phase 06 needs no SQL script. GET does not repair stored grants. The server does not auto-add missing prerequisites. Employee permission resolution is not implemented. Employee access is unchanged. Permission caching is not introduced. The Phase 06 testing guide is `Developer Guide/Phase06_Permission_Dependencies_Selection_Guide.txt`.

### Agency role clone (Phase 07)

Phase 07 lets AgencyAdmin create a new agency role from an existing role. Cloning is a one-time configuration copy. The new role does not inherit later changes from the source role, and later changes to the clone do not change the source. There is no parent-role column, no inheritance table, and no synchronization.

An active or inactive non-deleted role can be cloned, including a role with no permissions. A missing, invalid, or soft-deleted RoleId cannot be cloned. Cloning an inactive role does not activate the source. The new role is always created as Active, with `IsDeleted = false`, a new identity `RoleId`, fresh creation audit from the signed-in AgencyAdmin, null modification audit, and an independent SQL Server `RowVersion`. The source description is copied and can be edited or cleared. The new role name starts blank and must be unique among non-deleted roles in the current tenant, including the source role name.

The listing action order is Edit, Manage Permissions, Clone Role, Activate or Deactivate, and Delete. GET `Roles/Clone/{id}` (`AgencyRole/CloneRole`) is AgencyAdmin-only. Agent, SuperAdmin, and anonymous callers are rejected by the controller authorize filter. The action reads the caller from claims, loads the non-deleted source role and its grants through `IAgencyRolePermissionService.GetRoleForCloneAsync`, and renders `Views/AgencyRole/CloneRole.cshtml`. Opening the page does not insert a role, reserve a RoleId, or update the source role. A missing or deleted id returns to the Roles listing.

`CloneAgencyRoleViewModel` keeps source display values separate from the posted new name and description. `RolePermissionViewModel` still drives the matrix. The matrix markup lives in the shared partial `Views/AgencyRole/_PermissionMatrix.cshtml` and is reused by Manage Permissions and Clone Role. Both pages also share `Views/AgencyRole/_RolePermissionSubheader.cshtml`. `role-permissions.js` remains the shared selection, dependency, search, and bulk-selection script. `clone-role.js` handles the new role form, added and removed counts, empty-selection confirmation, and the create request. Both scripts load as `.min.js`. Manage Permissions keeps Save Permissions. Clone Role shows Create Role and Cancel, and does not show Save Permissions.

Recognized source grants are preselected. Obsolete stored codes are omitted, left unchanged on the source role, and reported on the page. Catalogue permissions that the source role does not have stay unchecked. If the copied grants miss a current prerequisite, the page shows the Phase 06 warning and does not auto-select the missing permissions. The administrator can resolve or clear those items before create.

POST `AgencyRole/CloneRole` accepts `CloneRoleRequest`: `sourceRoleId`, Base64 `sourceRoleRowVersion`, `newRoleName`, `description`, `selectedPermissionCodes`, `confirmCreateWithoutPermissions`, and `catalogVersion`. It does not accept agency, administrator, status, or audit fields. The action requires an anti-forgery token. A missing permission collection is rejected. An empty collection is accepted only after explicit confirmation. Every submitted code is validated against `PermissionCatalog`, then `PermissionDependencyResolver.Validate`. The new name is trimmed, required, at most 100 characters, and unique without excluding the source RoleId. Description is optional, at most 500 characters, and stored as null when blank.

`CloneRoleAsync` creates the new role, its grants, one `RoleCloned` audit row, and one `PermissionGranted` audit row per granted permission in one tenant transaction through the EF retry execution strategy. The source role is locked with `UPDLOCK, HOLDLOCK` and its submitted `RowVersion` is compared. A stale source, including a later rename, description change, permission save, activation, deactivation, or delete, rejects the clone and writes nothing. The source `RowVersion` is not advanced because the role was cloned. All clone audit rows share one `ChangeSetId`. Permissions omitted from the clone are not recorded as `PermissionRevoked`. Failed or cancelled clones write no audit rows. Phase 07 needs no SQL script: `dbo.AgencyPermissionAuditLog.ActionType` has no check constraint that would reject `RoleCloned`. A cloned role does not copy employee assignments. Employee assignment is Phase 08. Employee overrides, permission enforcement, and permission caching are not introduced. Existing employee access is unchanged. The Phase 07 testing guide is `Developer Guide/Phase07_Clone_Role_Guide.txt`.

### Employee agency role assignment (Phase 08)

Phase 08 lets AgencyAdmin assign one agency-defined role to an employee. Platform login roles stay SuperAdmin=1, AgencyAdmin=2, and Agent=3. Every employee remains Agent. Master `AgencyUsers` still owns identity, authentication, platform role, and status. The tenant database stores the current assignment in `dbo.AgencyUserRoles`. `UserId` is the Master `AgencyUsers.UserId` and is not an identity column. There is no cross-database foreign key. A missing row means Unassigned. Existing employees stay unassigned until an AgencyAdmin assigns a role. Assignment is optional. There is no default business role and no automatic assignment.

`AgencyUserRoleEntity` maps `dbo.AgencyUserRoles` only on `EfdbContext`. The primary key is `UserId`. `RoleId` references `dbo.AgencyRoles` with NO ACTION. `AssignedByUserId` and `AssignedOn` are written on the first insert. A replacement updates `RoleId`, `ModifiedByUserId`, and `ModifiedOn` and keeps the original assignment audit fields. `RowVersion` is the concurrency token. The nonclustered index `IX_AgencyUserRoles_RoleId` supports counts, existence checks, and later invalidation. The legacy tenant `Users` table is not used. Employee details are not copied into the tenant database.

`IAgencyUserRoleService` is implemented by `AgencyUserRoleRepository`. It loads active roles, one assignment, a page of assignments, assign, replace, remove, and role usage. `IAgencyUserRoleAssignmentService` is implemented by `AgencyUserRoleAssignmentService` in the Application layer. It validates Master membership, then calls the tenant assignment service. Controllers do not join Master and tenant databases. `RegisterDependency()` registers `IAgencyUserRoleService` as Scoped to `AgencyUserRoleRepository` and `IAgencyUserRoleAssignmentService` as Scoped to `AgencyUserRoleAssignmentService`.

Add Sub User can leave Assigned Role as Unassigned. A selected role is checked before Master create. After Master create returns the generated `UserId`, the tenant transaction rechecks that the role is active and not deleted, then writes the mapping and one `RoleAssigned` audit row. Username lookup and `SELECT MAX(UserId)` are not used. If assignment fails after create, the employee stays created, the page reports partial success, and Edit Sub User is the retry path. Saving Add again cannot create a second employee with the same username.

Edit Sub User loads the employee from Master and the assignment from the tenant. The administrator can assign, replace, or remove a role. An inactive retained role stays selected as `Role Name (Inactive)` and is not cleared by an unrelated edit. Missing or disabled Assigned Role controls do not remove a mapping. Keep, replace, and remove are decided by comparing the posted role with the stored mapping. Change and removal use SweetAlert2 confirmation. Cancel leaves the mapping untouched. An unchanged assignment writes no mapping, timestamp, `RowVersion`, or audit change.

The Sub Users grid keeps Master `SubUsers_GetAll_By_AgencyId` paging, search, sorting, and counts. After the page is returned, the application collects distinct `UserId` values and loads `UserId`, `RoleId`, `RoleName`, and role status in one tenant query, then merges by `UserId`. An empty page skips the tenant lookup. Assigned Role is not sortable and is not part of Master search. Future cross-database filtering is not implemented. If the tenant lookup fails, the column shows Unavailable and edit or delete actions that could change the mapping are withheld. A lookup failure is never shown as Unassigned.

Master and tenant databases can be on different servers. There is no distributed transaction. Employee create or update is committed in Master first. Mapping and audit then commit in one tenant transaction. If the later assignment write fails, the successful Master change stays, the previous committed assignment stays, and the page reports the partial outcome. Phase 11 must deny protected business permissions when an employee is unassigned or the assignment is invalid. Failure does not expand access.

Assignment writes lock the involved `AgencyRoles` rows with `UPDLOCK, HOLDLOCK` in RoleId order, then write `AgencyUserRoles` and `AgencyPermissionAuditLog` together. A new assignment requires a positive RoleId, an active non-deleted role, a valid Agent sub user of the signed-in agency, and no existing mapping. Competing inserts are rejected by the `UserId` primary key. Edit posts the original mapped or unmapped state. Replacement and removal compare the original mapping `RowVersion`. Stale replacement, stale removal, and stale recreation are rejected and are not retried automatically. Role deactivation and deletion lock the same role row before changing status or checking assignments.

The Roles listing keeps `AgencyRole_GetAll` unchanged. After the page returns, one grouped tenant query counts current mappings for those RoleIds, including mappings retained for inactive employees. Soft delete is rejected while any mapping remains, including after stale mappings for deleted employees are reconciled. The rejection returns the assigned count and leaves the role, grants, and mappings unchanged. Deactivation is allowed. The confirmation shows the assigned count and explains that mappings are kept and the inactive role cannot be newly assigned. Reactivating a role restores dropdown availability and does not change existing mappings or grants. A cloned role starts with no employee assignments.

Employee deactivation and reactivation keep the assignment, history, and grants. Reactivating an employee whose role is inactive shows a warning and does not reactivate or replace the role. Soft delete confirms the Master delete first, then removes the tenant mapping and writes `RoleUnassigned` with reason `EmployeeDeleted`. If Master delete fails, the mapping stays. If tenant cleanup fails, the employee stays deleted, the failure is logged, and POST `SubUsers/RetryAssignmentCleanup` retries after confirming the employee is deleted in this agency. A stale mapping must not grant eligibility and must not permanently block role deletion.

Assignment audit reuses `dbo.AgencyPermissionAuditLog`. `RoleAssigned` records Unassigned to the new role. `RoleReassigned` records the old role to the new role. `RoleUnassigned` records the previous role to Unassigned. Each row stores `TargetUserId`, `ChangedByUserId` from the signed-in AgencyAdmin, `ChangedOn`, a new `ChangeSetId`, role id and name snapshots, and a null `PermissionCode`. Unchanged, cancelled, invalid, unauthorized, failed, and conflicting attempts write no audit rows. There is no audit history screen.

Phase 08 does not resolve effective permissions or enforce business permissions. Phase 10 stores employee overrides and clears them on reassignment, unassignment, and employee deletion. Future cache invalidation should clear user-level entries on assign, replace, remove, and employee deletion, and role-level entries on role deactivation. Existing employee business access is unchanged. When enforcement starts in Phase 11, an unassigned employee must receive no protected business permissions.

Existing tenant deployment order: run `024_AgencyRoles.sql`, `025_AgencyRole_GetAll_RowVersion.sql`, `026_AgencyRolePermissions.sql`, then `027_AgencyUserRoles.sql` by hand. Then run `AgencyRole_GetAll.sql` if the canonical procedure file is the one being applied. Startup does not run these scripts. `001_TenentDB_Schema.sql` creates the table for a new tenant. There is no EF migration for this table. Startup does not create it. Do not edit historical numbered scripts, `AgencyRole_GetAll.sql`, the Master schema, or the `.bak`. The Phase 08 testing guide is `Developer Guide/Phase08_Employee_Role_Assignment_Guide.txt`.

### Employee effective permission preview (Phase 09)

Phase 09 calculates the permissions an employee inherits from the current agency role. It does not store employee overrides, persist calculated snapshots, enforce permissions on business screens, or cache permissions across requests. Existing employee business access is unchanged. Phase 10 introduces employee-specific overrides. Phase 11 introduces authorization enforcement and planned cross-request permission caching.

`IEmployeePermissionResolver` is implemented by `EmployeePermissionResolver` in the Application layer. `RegisterDependency()` registers it as Scoped. The resolver validates Master membership, then reads the tenant assignment and grants. It returns `EmployeeEffectivePermissions` with `FrozenSet` lookups for configured and effective codes, per-permission details, and warnings. Display names, descriptions, icons, grouping, and ordering stay in `PermissionCatalog`. The lightweight lookup result is separate from `EmployeePermissionPreviewViewModel`. The resolver does not return MVC types. Request-scoped memoization keys successful results by AgencyId and employee UserId. A failed retrieval is not stored as a successful empty grant. There is no `IMemoryCache` use in controllers, views, or the matrix. Phase 11A adds a separate permission cache boundary. Phase 11B lets the live resolver reuse shared grant and override snapshots after an authoritative freshness check. Phase 10 can add override lookup behind the same contract. Phase 11 must resolve the signed-in employee and must not accept a browser-selected identity.

Employee identity stays in Master `AgencyUsers`. The resolver loads one membership row through `ISubUsersService.GetEmployeeMembershipAsync` and does not read password fields. Assignment, role status, and stored grants stay in the tenant database. The resolver reuses `IAgencyUserRoleService.GetAssignedRoleAsync` and `IAgencyRolePermissionService.GetRolePermissionsAsync`. There is no cross-database join. Master and tenant reads run one after another on their own contexts. The Manage users listing still uses the Phase 08 batched assignment lookup and does not resolve every employee's effective permissions.

An active employee with an active assigned role inherits recognized grants whose direct and transitive prerequisites are also granted. `PermissionDependencyResolver` remains the only dependency graph. Missing prerequisites make the dependent permission configured but unavailable. The preview does not add or persist missing grants. Obsolete stored codes are excluded, left in the database, and reported as a warning. A newly registered permission without a grant appears as Not Granted.

An unassigned employee, an inactive employee, an inactive role, or a missing or deleted role produces zero effective permissions. Configured grants stay visible for administrative review when a role can still be read. Multiple eligibility issues are all listed. A soft-deleted employee, an AgencyAdmin, a SuperAdmin, or an employee from another agency is treated as not found. Database failure shows an unavailable state and is never presented as Unassigned or Not Granted. Opening the preview does not write assignments, grants, audit rows, timestamps, or `RowVersion` values.

GET `SubUsers/ViewPermissions/{id}` is AgencyAdmin-only and uses `ResponseCache` with `NoStore`. Agent, SuperAdmin, and anonymous callers are rejected by the controller authorize filter. The Manage users listing adds View Permissions for existing employees and does not add permission counts. When the assignment lookup fails, the Actions cell stays Unavailable. `Views/SubUsers/ViewPermissions.cshtml` shows employee identity, role status, summary counts, warnings, and the shared `_PermissionMatrix` partial in read-only mode. Checkboxes, Select All, Save, and dependency mutation controls are omitted. Search matches module name, permission name, description, and code. A status filter shows All, Granted, Not Granted, or Configured but Unavailable. Filtering runs in the browser. `employee-permission-preview.js` loads as `.min.js`. Manage Permissions and Clone Role keep their editable matrix behaviour.

Phase 09 needs no SQL script, EF migration, or `.bak` change. Existing tenants still need the Phase 01 through Phase 08 scripts. The Phase 09 testing guide is `Developer Guide/Phase09_Employee_Effective_Permission_Preview_Guide.txt`. Phase 10 adds employee overrides on top of this preview. The preview now shows role default, individual override, effective access, source, and reason, and it uses the same resolver as customization.

### Employee permission overrides (Phase 10)

Phase 10 lets AgencyAdmin customize permissions for one employee. Inherit follows the assigned role and stores no row. Allow stores `IsAllowed = 1`. Deny stores `IsAllowed = 0`. Explicit decisions stay stored even when they match the current role. Only a deliberate return to Inherit, a confirmed reset, or lifecycle cleanup removes them. Two employees who share a role can have different effective permissions. Role grant changes do not rewrite employee override rows. Phase 10 calculates and stores overrides. It does not enforce permissions on business screens. Existing employee business access stays unchanged until a later phase opts a module in.

`dbo.AgencyUserPermissionOverrides` uses composite key `(UserId, PermissionCode)`. `UserId` references `dbo.AgencyUserRoles(UserId)` with NO ACTION. Overrides are deleted before the assignment row. There is no AgencyId column and no cross-database foreign key. `dbo.AgencyUserRoles.OverrideRevision` starts at 0 and advances once per actual override change set, including reset, reassignment cleanup, and employee deletion cleanup. Assignment modification audit fields stay unchanged for override-only edits. Assignment `RowVersion` is SQL Server `rowversion`: every assignment `UPDATE`, including an `OverrideRevision` increment, generates a new opaque token. Compare tokens for equality. Do not assign `RowVersion` in application code.

Phase 10.1 records the verified concurrency rules from source inspection. Runtime concurrency tests remain pending.

| Token | Purpose |
| --- | --- |
| Assignment `RowVersion` | Optimistic concurrency token for the `dbo.AgencyUserRoles` row. Changes on every assignment update, including override-only revision advances and reassignment. |
| `OverrideRevision` | Application-managed version of the employee's entire explicit override collection. Starts at 0. Advances once per committed change set that changes the collection on a surviving assignment. |
| Child override `RowVersion` | Protects one existing `dbo.AgencyUserPermissionOverrides` row. Child changes alone do not advance the parent token. |
| Shared role `RowVersion` | Protects the assigned `dbo.AgencyRoles` row and its grants. Override-only edits leave this token, shared grants, and other employees unchanged. |

| Operation | Assignment `RowVersion` | `OverrideRevision` | Assignment audit fields | Shared role `RowVersion` |
| --- | --- | --- | --- | --- |
| Override-only save or nonempty reset | Changes | Advances once | Unchanged | Unchanged |
| Unchanged save or already-empty reset | Unchanged | Unchanged | Unchanged | Unchanged |
| Role-grant edit | Unchanged | Unchanged | Unchanged | Changes |
| Reassignment that removes overrides | Changes | Advances once | `ModifiedByUserId` and `ModifiedOn` change | Unchanged unless a role write also occurs |
| Reassignment that retains every override | Changes | Unchanged | `ModifiedByUserId` and `ModifiedOn` change | Unchanged unless a role write also occurs |
| Unassignment or employee deletion cleanup | Mapping deleted | Mapping deleted | Mapping deleted | Unchanged |

Save and reset lock the editor's original role with `UPDLOCK, HOLDLOCK`, then lock the assignment, matching the Phase 08 role-before-assignment order. The write compares the editor's original RoleId, assignment token, role token, override revision, and catalogue version. A missing override revision is rejected and is not treated as zero. A current identical save writes nothing. A stale editor must reload; the browser does not replace tokens and resubmit the old selection. After a successful commit, the response returns the database-generated assignment token, unchanged role token, new revision, original recognized codes, and recalculated permissions so the same tab can save again. Request-scoped resolver results are cleared after commit. Edit Sub User keep, replace, and remove decisions use the posted original role, assignment token, and override revision. An unrelated profile edit does not rewrite the assignment. A stale Edit Sub User form cannot clear newer overrides.

`AgencyUserPermissionOverrideEntity` maps the table only on `EfdbContext`. `IEmployeePermissionOverrideStore` is implemented by `EmployeePermissionOverrideRepository`. `IEmployeePermissionOverrideService` validates Master membership, then saves or resets. `EmployeePermissionCalculator` is the single calculation used by the Phase 09 preview, the customization page, and save validation. Provisional grants are `(role grants UNION explicit allows) EXCEPT explicit denies`. Unknown and protected codes are excluded. A permission is effective only when every transitive prerequisite is also provisionally granted. Prerequisites are never added silently. Invalid agency, ineligible employee, missing assignment, or inactive, deleted, or missing role produces zero effective grants. A lookup error stays distinct from an empty result.

GET `SubUsers/CustomizePermissions/{id}` and POST `SubUsers/SavePermissionOverrides` / `ResetPermissionOverrides` are AgencyAdmin-only. Agent self-service, SuperAdmin, admin targets, and cross-agency targets are rejected. The save payload is a complete snapshot: intended Allow/Deny codes, the original recognized override codes, and the codes restored to Inherit. Missing or truncated collections cannot clear overrides. Save validates assignment token, role token, override revision, and catalogue version, then writes differential inserts, updates, and deletes plus audit rows in one tenant transaction. Unchanged rows keep their original audit fields. A no-change save writes nothing.

Reassignment defaults to clearing overrides after confirmation. Selected exceptions can be retained only after review and only when they remain valid on the new role. Unassignment and employee deletion remove overrides before the mapping and keep historical audit rows. A later assignment starts with inheritance. Deactivation keeps mappings and overrides and produces zero effective grants. Role cloning still copies role grants only.

Audit reuses `dbo.AgencyPermissionAuditLog` with `EmployeePermissionAllowed`, `EmployeePermissionDenied`, `EmployeePermissionInherited`, and `EmployeePermissionOverridesReset`. Related rows share one `ChangeSetId`. Request-scoped resolver results are cleared after a committed change. Phase 11B also evicts the matching shared employee snapshots after that commit.

Existing tenant deployment order: run `024`, `025`, `026`, `027`, then `InsuranceSys.Infrastructure/App_Data/SPs/028_AgencyUserPermissionOverrides.sql` by hand, followed by Phase 14 scripts `029_Customer_GetAll_Permissions.sql` and `030_Dashboard_Occasions_GetAll_Permissions.sql`. Startup does not run these scripts. `001_TenentDB_Schema.sql` creates the table, `OverrideRevision`, and updated `Customer_GetAll` / `Dashboard_Occasions_GetAll` procedures for a new tenant. There is no EF migration for this table. Do not edit historical numbered scripts, the Master schema, or the `.bak`. The Phase 10 testing guide is `Developer Guide/Phase10_Employee_Permission_Overrides_Guide.txt`.

### Permission caching architecture (Phase 11A)

Phase 11A adds a bounded, provider-independent permission cache for the current single-server installation. It does not enforce business permissions and does not change preview, editor, or employee business screens. Phase 11A left cross-request reuse off. Phase 11B adds invalidation and freshness checks. Phase 10.1 concurrency rules remain as recorded above. Runtime concurrency tests are still pending.

Phase 11A left the live read path unchanged. `EmployeePermissionResolver` loaded Master membership through `ISubUsersService.GetEmployeeMembershipAsync`, then tenant assignment through `IAgencyUserRoleService.GetAssignedRoleAsync`, then role grants through `IAgencyRolePermissionService.GetRolePermissionsAsync`, then overrides through `IEmployeePermissionOverrideStore.GetOverridesAsync`. Phase 11B keeps those authoritative reads and adds cache reuse only after the current versions are known. `GetEmployeeOverridesAsync` still performs its own membership, assignment, and override reads for the editor tokens. Those editor reads stay independent of cache availability.

Three compact snapshots are defined:

- Assignment by agency and employee: RoleId, assignment RowVersion, OverrideRevision, and role status flags. This snapshot is only a lookup hint. `GetAssignedRoleAsync` already returns the whole mapping in the request, so Phase 11A does not publish a duplicate cross-request assignment entry.
- Shared role grants by agency and role: RoleId, role RowVersion, role active state, and stored grant codes for one role version. Individual Allows and Denies stay out of this snapshot.
- Employee overrides by agency and employee: Allows and Denies bound to assignment RowVersion and OverrideRevision. An empty collection may be stored only after a verified current assignment. A missing mapping is not an empty grant. A retrieval error is neither.

Effective access is still computed in the request by `EmployeePermissionCalculator`. The shared cache never stores a principal, `HttpContext`, scoped service, EF entity, connection, personal DTO, rendered HTML, preview view model, catalogue copy, or per-user effective result.

`IPermissionCacheStore` is the async store contract. `MemoryPermissionCacheStore` uses a dedicated `MemoryCache` with `SizeLimit` equal to `PermissionCache:Capacity` and absolute expiry only. `DisabledPermissionCacheStore` is the default. `PermissionCacheKeyFactory` and `PermissionCacheCoordinator` live in Infrastructure. The coordinator validates metadata. Reuse is active only when `PermissionCacheConstants.AllowCrossRequestReuse` is true, `PermissionCache:Enabled` is true, `Provider` is Memory or Redis, and the current tenant routing identity is verified.

Key composition is environment, application namespace `InsureSysManagement`, format version `2`, `PermissionCatalog.Version`, trusted agency id, tenant id, tenant generation, tenant routing identity, snapshot kind, employee or role id, assignment RowVersion hex, role RowVersion hex, and OverrideRevision. RowVersion bytes are encoded with `Convert.ToHexString`. The routing identity is a SHA-256 fingerprint of the current Master database server and database name. Connection strings are never included. A payload with the wrong agency, catalogue version, format version, routing identity, kind, or token is ignored.

Lookup outcomes are Hit, Miss, Disabled, Unavailable, and InvalidPayload. A cache failure may fall back to a fresh authorized read. A failed fresh read stays unavailable and never becomes a stale grant. Faults are not cached. Editors and assignment writers continue to use authoritative tokens.

Sizing example: 20 agencies, 5 hot roles, and 30 hot employees per agency produce up to `20 × (5 + 30 + 30) = 1,300` logical entries for one live generation. That count is entries, not bytes. Older generations, keys, and collection overhead add more. Measure managed memory with a process dump or `GC.GetTotalMemory` around a controlled load, and measure queries with SQL Server or EF logging. Evictions count as misses. Store counters are hit, miss, and set totals only.

No SQL script, EF migration, or `.bak` change is required. Existing tenants still need scripts through `028`. The Phase 11A testing guide is `Developer Guide/Phase11A_Permission_Caching_Architecture_Guide.txt`. Outstanding checks are the numbered 11A cases. Compilation is not a runtime pass.

### Permission cache invalidation and versioning (Phase 11B)

Phase 11B connects `EmployeePermissionResolver` to the Phase 11A cache. It does not enforce business permissions and does not change preview, editor, or employee business screens. The safe default remains `PermissionCache:Enabled = false` and `Provider = Disabled`. Memory reuse is opt-in after local verification. Deployment files are not changed to enable caching.

Every resolve still loads Master membership first. A deleted, non-sub-user, non-Agent, or cross-agency id stays not found. The resolver then calls `ITenantConnectionResolver.GetVerifiedTenantRoutingIdentityAsync`. That check reads the current Master agency registration, requires the agency to be active, and compares any cached tenant connection with the current server and database. A mismatch invalidates `ITenantConnectionCache` and fails closed. The verified fingerprint is stored on the request-scoped `IPermissionCacheTenantBinding` and written into cache keys.

The authoritative tenant projection is `GetAssignedRoleAsync`: RoleId, assignment RowVersion, OverrideRevision, role RowVersion, and active, deleted, or missing role flags. Current versions are never taken from a cached permission entry. `EmployeeAssignmentSnapshot` remains a lookup hint and is not published by the live path, because `GetAssignedRoleAsync` already returns the mapping. After grants and overrides load on the Memory path, the assignment is read again. If the projection changed, the mixed result is discarded and the read retries up to three times. If consistency cannot be established, resolution fails and preview shows unavailable. Old in-flight fills may publish only under the versions they loaded. Those older keys are unused after a committed version change, even when physical eviction fails.

When Memory reuse is on, a warm request still performs the Master membership read, tenant-binding check, and assignment projection. Cache hits skip the role-grant and override reads. A miss, disabled provider, invalid payload, or cache fault falls back to authoritative storage. A failed storage read stays unavailable and never becomes a stale grant. When reuse is off, the resolver keeps the current authoritative reads and request-scoped memoization and does not serve shared snapshots.

`IPermissionCacheInvalidator` runs only after a committed write. Role grant save, role metadata update, activation, deactivation, and deletion evict the previous role-grant key. Clone creates a new role identity and does not evict the source role. Assign, replace, unassign, deletion cleanup, and stale-mapping cleanup evict that employee's assignment and override keys and clear the request memo. Override save or reset that changes the collection does the same and leaves the shared role cache valid. Unchanged saves, rejected requests, conflicts, and rolled-back writes publish nothing. Employee activation, deactivation, and Master deletion clear the employee request memo immediately. A deleted employee is already ineligible on the next Master membership read, even if tenant cleanup fails. Agency deactivation still invalidates the tenant connection cache. Eviction failures are logged with hit and miss counters only and do not reverse the committed write.

| Writer | Transaction owner | Old and new identity | Commit boundary | Invalidated scope | Fallback |
| --- | --- | --- | --- | --- | --- |
| Role grant save | Tenant EF transaction in `AgencyRolePermissionRepository` | Same RoleId, new role RowVersion | After successful commit | Previous role-grant key | New role version misses |
| Role metadata, activation, deactivation, deletion | Tenant EF write in `AgencyRoleRepository` | Same RoleId, new role RowVersion | After successful commit | Previous role-grant key | New role version or inactive role on next projection |
| Clone role | Tenant EF transaction in `AgencyRolePermissionRepository` | New RoleId | After successful commit | None for the source role | Source keys stay valid |
| Assign, replace, unassign, cleanup | Tenant EF transaction in `AgencyUserRoleRepository` | Same employee, new assignment token or deleted mapping | After successful commit | Employee assignment, overrides, request memo | Next projection sees the new mapping |
| Override save or reset | Tenant EF transaction in `EmployeePermissionOverrideRepository` | Same assignment, new RowVersion and OverrideRevision | After successful commit | Employee assignment, overrides, request memo | Shared role grants stay valid |
| Employee activate, deactivate, delete | Master write in `SubUsersRepository` | Same UserId, new eligibility | After Master commit | Employee request memo | Next membership read denies a deleted or inactive employee |
| Agency deactivation | Master write in `AgencyOnboardingRepository` | Same AgencyId, inactive registration | After Master commit and connection-cache eviction | Next resolve fails tenant-binding verification | Fail closed |
| Agency details active-state change | Master write in `UpdateAgencyDetailsAsync` | Same AgencyId, toggled `IsActive` | After Master commit, tenant connection cache is invalidated | Next resolve re-verifies Master routing | Fail closed if the agency is inactive |

Requests already in flight may finish with the membership and versions they already loaded. The next request must observe the committed state. This design does not claim cross-database or cross-process atomicity. Memory mode is process-local. After an operational tenant restore or remapping, rotate `PermissionCache:TenantGeneration` and recycle the process. Out-of-band permission writes must follow the same RowVersion and OverrideRevision protocol.

`PermissionCache:TenantGeneration` is now present in `appsettings.json` with the default `"1"`. Safe local activation: set `PermissionCache:Enabled` to true and `Provider` to Memory in a local configuration source, then restart the process. Leave Enabled false and Provider Disabled for deployment. Recycle the process to drop the dedicated cache. Disabled mode remains the supported path for Phase 11C until Memory reuse is verified.

No SQL script, EF migration, or `.bak` change is required. Existing tenants still need scripts through `028`. The Phase 11B testing guide is `Developer Guide/Phase11B_Cache_Invalidation_and_Versioning_Guide.txt`. Outstanding checks are the numbered 11B cases. Compilation is not a runtime pass. Shared reuse stays a blocker for activation until those freshness cases are executed.

### ASP.NET Core permission authorization (Phase 11C)

Phase 11C adds the reusable server authorization framework. It does not opt in Company Master or any other business module. Existing controller role attributes, routes, menus, and employee business access stayed unchanged through Phase 11E. Phase 11F is the Company Master pilot. Role, employee, and override administration stay AgencyAdmin-only.

`IAuthenticatedCallerAccessor` is implemented by `AuthenticatedCallerAccessor`. It reads `ClaimTypes.NameIdentifier`, `AgencyId`, `ClaimTypes.Role`, and the authentication scheme from the current principal. Query, form, header, and route employee ids are ignored. Duplicate or contradictory identity claims fail closed.

`ICurrentUserPermissionService` is implemented by `CurrentUserPermissionService` and registered Scoped. One request stores one snapshot for the current subject, agency, and scheme. A later principal does not reuse the previous snapshot. The service verifies Master membership through `ISubUsersService.GetEmployeeMembershipAsync` and tenant routing through `ITenantConnectionResolver.GetVerifiedTenantRoutingIdentityAsync`. SuperAdmin never enters a tenant and does not open a tenant permission lookup. A verified active AgencyAdmin of the current agency receives every registered catalogue business code without an employee assignment. That allowance does not cover unknown codes, role or employee administration, object ownership, anti-forgery, or validation. An Agent uses `IEmployeePermissionResolver`. Unassigned, inactive, deleted, or dependency-blocked states produce no protected access. A failed lookup is `Unavailable` and is not treated as an empty grant.

Startup registers one policy named `Permission:` plus the catalogue code for every `PermissionCatalog` entry, plus `Permission:Invalid` for missing or unregistered metadata. `RequirePermissionAttribute` selects that policy. Multiple attributes require every listed permission. `PermissionAuthorizationHandler` calls `ICurrentUserPermissionService`. `PermissionEndpointValidator` fails startup when a mapped endpoint names an empty or unknown permission, or when `/Account/AccessDenied` is missing. No fallback policy is added. Existing cookie and JWT schemes stay in place.

`PermissionOperationAuthorizer` is the imperative path for a combined create or edit action. The caller supplies validated server semantics, not a browser permission code. `HasAnyForPresentationAsync` is a presentation helper and cannot authorize a write.

Failure responses apply only to opted-in permission endpoints. Ordinary MVC navigation still challenges to `/` or redirects to `/Account/AccessDenied`. AJAX, DataTables, and bearer callers receive 401 when unauthenticated and 403 when denied, with a safe JSON body. A verified lookup outage returns 503. The protected action does not run. Validation and anti-forgery failures stay separate. Cookie events keep the previous redirects for every endpoint that has not opted in. JWT challenges stay unchanged.

No business controller used `RequirePermission` in Phase 11C. No SQL script, EF migration, or `.bak` change is required. Existing tenants still need scripts through `028`. The Phase 11C testing guide is `Developer Guide/Phase11C_Server_Authorization_Guide.txt`. Outstanding checks are the numbered 11C cases. Compilation is not a runtime pass. Phase 11D and Phase 11E consume this framework. Phase 11F applies it to Company Master.

### Razor permission tag helpers (Phase 11D)

Phase 11D adds reusable, opt-in Razor tag helpers. It did not apply those helpers to Company Master, the tenant sidebar, SuperAdmin navigation, login routing, or any other production view. Existing menus, pages, grids, direct URLs, and forms kept their then-current role attributes through Phase 11E. Phase 11F applies the helpers to Company Master. This phase added no new business surface.

`Views/_ViewImports.cshtml` registers `*, Insurancesys.web` so the helpers resolve for views that use `_Layout`, `_SuperAdminLayout`, and `_LoginLayout`. `InsureSys.WebApp/TagHelpers/PermissionTagHelper.cs` activates only when an element has `ins-permission`, `ins-permission-all`, or `ins-permission-any`. Unannotated markup is unchanged. The helper is constructed with the scoped `ICurrentUserPermissionService` and never receives a repository, cache provider, `IEmployeePermissionResolver`, `ISubUsersService`, or tenant resolver. Views must not inject those types either. `InsuranceSys.Application` still has no ASP.NET Core package. The attribute-name constants live in `InsuranceSys.Application/Constants/PermissionPresentationConstants.cs`.

`ins-permission` takes one catalogue code, typically a `Permissions` constant. The helper validates the code against `PermissionCatalog` before any AgencyAdmin allowance. It then uses `CheckAsync`. `ins-permission-all` takes a typed sequence of catalogue codes and uses `CheckAllAsync`. An empty collection suppresses the element. `ins-permission-any` takes a typed sequence and uses `HasAnyForPresentationAsync`. That group result can hide a parent. It cannot authorize a child action. Any two of those attributes on the same element are a conflict and suppress the element.

An explicitly supplied empty, unknown, blank, or conflicting specification suppresses the element and its contents. Any blank or unknown entry in an all-of or any-of list fails the whole list. Denied, Unauthenticated, InvalidIdentity, UnknownPermission, Unavailable, and AmbiguousOperation all suppress protected output. A lookup failure, invalid session, SuperAdmin tenant-less identity, unassigned Agent, or inactive membership also suppresses protected output. Allowed output keeps `asp-controller`, `asp-action`, route values, anti-forgery fields, validation markup, labels, classes, and focus order. The helper does not wrap the element. Bound control attributes are removed from the rendered HTML.

Denial removes the element from the response. It does not hide content with CSS, HTML comments, a disabled control, or `aria-hidden`. Razor still evaluates attribute expressions and, in the usual tag-helper pipeline, child content before the parent helper runs. Sensitive lookups and side effects must not sit in those expressions. A full partial should be guarded before it is invoked:

```cshtml
@inject InsuranceSys.Application.Interface.ICurrentUserPermissionService CurrentUserPermissions
@if ((await CurrentUserPermissions.CheckAsync(InsuranceSys.Domain.Permissions.Permissions.Companies.View)).IsAllowed)
{
    @await Html.PartialAsync("_SubmitButtons", submitButtons)
}
```

Repeated controls reuse the same request snapshot as the 11C policies. There is no per-element database call and no global view cache. Disabled and Memory cache modes both go through the same current-user service. Disabled cache mode remains the supported path until the Phase 11B freshness cases are executed. `/Account/AccessDenied` still uses `_Layout` and still accepts only a local return URL. `Views/Shared/Error.cshtml` also renders through `_ViewStart`. Those pages, `_Layout`, and `_LoginLayout` have no permission tag helpers in this phase, so a failed permission lookup cannot recurse through denial rendering. A later layout change must not make Access Denied depend on a lookup that can fail.

The UI remains a convenience. A hidden control does not protect its URL, payload, or database result. Phase 11E adds the JavaScript and DataTables permission bridge. Phase 11F applies these helpers to the Company Master list menu item, the Add Company link, and the submit buttons, and pairs them with `RequirePermission`. `SaveCompany` remains one action; the pilot derives Create or Edit from the stored CompanyID. Phase 11G records the authorization verification assessment. No SQL script, EF migration, or `.bak` change is required. Existing tenants still need scripts through `028`. The Phase 11D testing guide is `Developer Guide/Phase11D_Razor_Permission_Tag_Helpers_Guide.txt`. Outstanding checks are the numbered 11D cases. Compilation is not a runtime pass. Phase 10.1 runtime concurrency checks, Phase 11B freshness checks, and Phase 11C authorization cases remain pending.

### JavaScript and DataTables permission controls (Phase 11E)

Phase 11E adds a reusable opt-in bridge for JavaScript and DataTables actions. It did not apply that bridge to Company Master or any other production grid. Existing menus, pages, grids, direct URLs, and forms kept their then-current role attributes. Phase 11F opts Company Master in. This phase added no new business surface.

`IPageGridCapabilityProjector` is implemented by `PageGridCapabilityProjector` and registered Scoped in `RegisterDependency()`. A later opted-in page calls `ProjectAsync` with developer-selected catalogue constants, typically `Permissions.Companies.Edit` and `Permissions.Companies.Delete`. The projector uses one `ICurrentUserPermissionService.ProjectAsync` batch for the current caller. It never accepts a posted employee id, agency id, or client permission list. Unknown, blank, denied, unauthenticated, invalid, or unavailable decisions fail closed. The typed result is `PageGridCapabilityProjection` with `CanEdit` and `CanDelete` only.

`GridPermissionHtml.Attributes` writes `data-ins-grid-protected="true"`, `data-ins-can-edit`, and `data-ins-can-delete` with the exact text `true` or `false`. `Views/Shared/_GridPermissionProjection.cshtml` can also emit a non-executable JSON block that contains only `optedIn`, `canEdit`, and `canDelete` as real booleans. The attribute parser enables an action only when the attribute text is exactly `true`. The JSON parser enables an action only when `optedIn` and the operation flag are real boolean `true`. Missing, malformed, null, or non-boolean values hide the action. A table without `data-ins-grid-protected="true"` stays on the legacy path.

`wwwroot/js/_gridPermissionBridge.js` is loaded as `_gridPermissionBridge.min.js` only by a later opted-in page, after `_DataTableEssentials.cshtml`. `_DataTableEssentials.cshtml` is unchanged and does not load the adapter. `InsGridPermissions.renderActions` renders Edit and Delete independently and can apply a stricter per-row condition. Denied links, handlers, and URLs are omitted. When no actions remain, the cell stays empty and noninteractive. `LoadGridData` accepts optional `permissionGrid: true`. Existing callers omit that option and keep the previous defaults, including the legacy empty-callback error path. An opted-in request handles 401, 403, and 503 distinctly, clears processing indicators, and does not treat login HTML or a failed response as a successful empty dataset. `InsGridPermissions.deleteRow` does not remove a row or show success when Delete fails. Capability flags are never posted back as proof of authority. The bridge does not use `localStorage` or `sessionStorage`.

The UI remains a convenience. Phase 11F projects Company Master Edit and Delete onto `#dt_company`, passes `permissionGrid: true` from `_company.js`, and pairs GetData and Delete with `RequirePermission`. SaveCompany uses `PermissionOperationAuthorizer`. Phase 11G records the authorization verification assessment. No SQL script, EF migration, or `.bak` change is required. Existing tenants still need scripts through `028`. The Phase 11E testing guide is `Developer Guide/Phase11E_JavaScript_DataTables_Permissions_Guide.txt`. Outstanding checks are the numbered 11E cases. Compilation is not a runtime pass. Phase 10.1 runtime concurrency checks, Phase 11B freshness checks, Phase 11C authorization cases, and Phase 11D rendering cases remain pending.

### Company Master enforcement pilot (Phase 11F)

Phase 11F is the first live business-module implementation. It opts in Company Master only. Customers, leads, policies, documents, reminders, dashboard, and the other masters keep their previous role attributes. AgencyAdmin of the current agency keeps every Company Master action. SuperAdmin is excluded from `CompanyController`. An eligible Agent may enter only with the matching catalogue permission. Memory cache activation stays optional. Disabled cache mode remains the supported path until the Phase 11B freshness cases are executed.

`CompanyController` now allows cookie-authenticated `AgencyAdmin` and `Agent` and no longer allows `SuperAdmin`. `CompanyList` and `GetData` require `Permissions.Companies.View`. `Delete` requires `Permissions.Companies.Delete` and a valid anti-forgery token. `AddEditCompany`, `SaveCompany`, and `IsCompanyExist` use `PermissionOperationAuthorizer`. Create or Edit is selected from the route or stored `CompanyID`. A posted `IsEditMode` flag cannot grant authority. A missing or conflicting identifier does not fall back from edit to create. `SaveCompany` also requires anti-forgery. Personalized Company Master responses use no-store caching.

The listing page `Views/Masters/Company/CompanyList.cshtml` projects Edit and Delete through `IPageGridCapabilityProjector`, writes the protected-grid attributes, emits `_GridPermissionProjection`, loads `_gridPermissionBridge.min.js`, and calls `LoadGridData` with `permissionGrid: true`. `_company.js` renders row actions through `InsGridPermissions.renderActions` and deletes through `InsGridPermissions.deleteRow`. The Add Company link requires `Companies.Create`. Submit buttons on `AddEditCompany.cshtml` require Create or Edit. `_Layout.cshtml` shows Manage Company to an eligible Agent with `Companies.View` and keeps Country, State, Insurance Type, Lead Status, Settings, File Upload, and Access Management on their previous Agent restriction.

Lead, policy, insurance-type, import, and dashboard company lookups stay on their existing controllers and data shapes. They do not require Company Master administration rights. `ICompanyService.UpdateStatusAsync` still has no live controller action. Company–insurance-type mappings remain Insurance Type administration. There is no separate grid status toggle.

No SQL script, EF migration, or `.bak` change is required. Existing tenants still need scripts through `028`. The Phase 11F testing guide is `Developer Guide/Phase11F_Company_Master_Pilot_Guide.txt`. Outstanding checks are the numbered 11F cases. Compilation is not a runtime pass. Phase 10.1 runtime concurrency checks, Phase 11B freshness checks, and Phase 11C through 11E cases remain pending. Phase 11G records the authorization verification and regression assessment.

### Authorization verification and regression (Phase 11G)

Phase 11G is the verification and regression assessment for the integrated Phase 11A through Phase 11F implementation and the pending Phase 10.1 source rules. It does not opt in another business module, enable Memory cache, install Redis, or add an administration screen. Company Master remains the only live module under the new access framework. Customers, leads, policies, documents, reminders, dashboard, and the other masters keep their previous role attributes. PermissionCache stays `Enabled = false` and `Provider = Disabled`. Disabled cache mode remains the supported path until the Phase 11B freshness cases are executed.

The assessment reads the current source. It does not treat earlier phase summaries as proof. `CompanyController` still allows cookie-authenticated `AgencyAdmin` and `Agent` and excludes `SuperAdmin`. `CompanyList` and `GetData` require `Permissions.Companies.View`. `Delete` requires `Permissions.Companies.Delete` and a valid anti-forgery token. `AddEditCompany`, `SaveCompany`, and `IsCompanyExist` use `PermissionOperationAuthorizer`. Conventional aliases `/Company/CompanyList`, `/Company/AddEditCompany`, `/Company/GetData`, `/Company/SaveCompany`, `/Company/Delete`, and `/Company/IsCompanyExist` reach the same actions as the attribute routes. `_Layout.cshtml` shows Manage Company to an eligible Agent with `Companies.View` and keeps the sibling masters hidden from Agent. Access Denied still renders through `_Layout`. `CurrentUserPermissionService` returns no tenant access for SuperAdmin and does not open a tenant permission lookup for that identity. A denied or unavailable tag-helper decision suppresses the Company menu item and does not throw.

Source inspection found no proven in-scope defect that required a production code change. Runtime, browser, cache, concurrency, and cross-agency cases remain outstanding. Compilation and source review are not a runtime pass. The Phase 11G testing guide is `Developer Guide/Phase11G_Authorization_Verification_Guide.txt`. That guide records the reconciled Company Master matrix, the read-only tenant queries, the numbered 11G cases, the future-module checklist, and separate recommendations for the Company Master pilot, shared permission caching, and any later module. Phase 10.1 cases 10.1-01 through 10.1-15 and the numbered 11A through 11F cases remain `NOT EXECUTED`.

A later module rollout is proposed work only. It is not part of Phase 11G. No SQL script, EF migration, or `.bak` change is required. Existing tenants still need scripts through `028`.

### SQL Script Organization

Scripts are applied by hand. Startup does not execute them, and it does not migrate tenant databases.

- **Full baselines** (`Infrastructure/App_Data/Schema/`): `000_MasterDB_Schema.sql` and `001_TenentDB_Schema.sql`. Use these when scripting a new database. `001` includes `FirePolicyRiskDetails`, `BurglaryPolicyRiskDetails`, `PolicyWorkmenCompDetails`, and nullable `PolicyTermYears` on `PolicyDetails`. It does not create `PremiumPaymentTermYears`. It is not the update for a tenant restored from the `.bak`.
- **Master DB scripts** (`Infrastructure/App_Data/MasterDB/`): Schema creation, SuperAdmin seeding, tenant restore templates, agency grid SP, sub-user migration scripts (columns, indexes). Fire and Burglary risk tables are not master tables.
- **Tenant DB scripts** (`Infrastructure/App_Data/SPs/`): Grid procedures for Customer, Lead, Company, Country, State, InsuranceType, SubUsers, and the two dashboard review grids, plus numbered updates. `007_InsuranceTypeMaster_FormTemplate.sql` adds template key and icon columns. `008_FireAndBurglaryRiskDetails.sql` creates the two risk tables when they are missing (primary key and a unique `PolicyId`). Run `008` on each existing tenant database. `009_PolicyDetails_PolicyTermYears.sql` adds nullable `PolicyTermYears` and `PremiumPaymentTermYears` on `dbo.PolicyDetails` only when each column is absent. Run `009` on each existing tenant database. `009_PolicyDetails_PolicyTermYears.sql` is unchanged. `015_LeadConvertedCustomerID.sql` stays as it is. `016_TenantAgencyID.sql` adds nullable `AgencyID` on the mapped tenant tables only when `COL_LENGTH` says the column is absent. No index and no foreign key. `017_DropPremiumPaymentTermYears.sql` drops `dbo.PolicyDetails.PremiumPaymentTermYears` only when that column exists. `PremiumPaymentTermYears` is removed from the application and from `001`. `_CommonPolicyDetails` no longer edits that column. There is no EF migration for `016` or `017`. Do not add those columns to product tables. EF migration `AddPolicyTermYears` adds the same two columns. Its `Up` was trimmed so it does not recreate tables that already exist on a restored tenant. Do not run it in place of `009` on a live tenant. `010_AgencyCommunicationSettings.sql` creates `dbo.AgencyCommunicationSettings` when it is missing (one email and SMS gateway table per tenant). Run `010` on each existing tenant database. `011_CustomerNotificationLog.sql` creates `dbo.CustomerNotificationLog` when it is missing (unique key on customer, policy, channel, occasion, and occasion date) and adds `RenewalSmsEnabled` and `RenewalEmailEnabled` on `dbo.PolicyDetails` only when each column is absent. Run `011` on each existing tenant database. EF migration `AddCustomerNotificationLog` adds the same reminder objects. Do not run it in place of `011` on a live tenant, and do not edit the `.bak`. `012_CustomerAndLead_UserId.sql` adds nullable `UserId` on `dbo.CustomersInfo` and `dbo.LeadManagement` only when each column is absent, plus a nonclustered index on each new column. Run `012` before `014` on a tenant that does not already have those columns. EF migration `AddUserIdToCustomerAndLead` adds the same columns. Do not run it in place of `012` on a live tenant, and do not edit the `.bak`. `013_CustomerAndLead_CreatedByUserId.sql` adds nullable `CreatedByUserId` on `dbo.CustomersInfo` and `dbo.LeadManagement` only when each column is absent, plus a nonclustered index on each new column. `CreatedByUserId` is the inserter's `AgencyUsers.UserId` and never changes. Run `013` on each existing tenant database, and do not edit the `.bak`. `014_CustomerAndLead_AssignedTo.sql` renames `CustomersInfo.UserId` to `AssignedTo` and copies `LeadManagement.UserId` onto `AssignedTo` before dropping `LeadManagement.UserId`. `AssignedTo` is the assignee. A blank Assigned To choice stores the signed-in user on insert and keeps the stored value on update. Run `014` on each existing tenant, then run `Customer_GetAll.sql` and `Lead_GetAll.sql` again so those procedures select `AssignedTo`. There is no EF migration for `014`. `015_LeadConvertedCustomerID.sql` adds nullable `ConvertedCustomerID` on `dbo.LeadManagement` when the column is absent, plus nonclustered index `IX_LeadManagement_ConvertedCustomerID`. Phase 13 conversion links `CustomersInfo.LeadID` and `LeadManagement.ConvertedCustomerID`. The lead retains its activity and deletion flags. The customer records the converter in `CreatedByUserId` and copies the lead's `AssignedTo`. Run `015_LeadConvertedCustomerID.sql` on each existing tenant, then run `Lead_GetAll.sql` again. `014_CustomerAndLead_AssignedTo.sql` is unchanged, and there is no EF migration for the conversion column. `Dashboard_PolicyRenewals_GetAll.sql` and `019_DashboardOccasions_GetAll.sql` are the dashboard listing grids the page calls. Both use the company master shape, with the sort limited to the known columns, and still take the Kolkata date parameters from C#. Run them on each existing tenant. `Dashboard_Birthdays_GetAll` and `Dashboard_Anniversaries_GetAll` remain in the schema and are no longer called. `018_DashboardOverview.sql` creates `Dashboard_Overview_Get` when it is missing and is applied by hand on an existing tenant. `022_DashboardChartPeriodAndLeadFollowUps.sql` creates `Dashboard_SalesChart_Get`, `Dashboard_LeadFollowUps_GetAll`, and `IX_LeadManagement_NextFollowUpDate`. Run `022` on each existing tenant database. Startup does not run it. `023_PolicyWorkmenCompDetails.sql` creates `dbo.PolicyWorkmenCompDetails` when it is missing (one row per policy, unique `PolicyId`). An existing tenant must run `023` by hand. Startup does not run it. The EF migration is not a substitute on a database restored from the `.bak`. `024_AgencyRoles.sql` creates `dbo.AgencyRoles` and `dbo.AgencyRole_GetAll` when they are missing. An existing tenant must run `024` by hand, then `AgencyRole_GetAll.sql` if the procedure needs to be refreshed. Startup does not run either script. Phase 02 uses that same table and needs no extra tenant script. `025_AgencyRole_GetAll_RowVersion.sql` alters `dbo.AgencyRole_GetAll` so the listing returns `RowVersion`. An existing tenant must run `025` by hand after `024`. Startup does not run it. `026_AgencyRolePermissions.sql` creates `dbo.AgencyRolePermissions` and `dbo.AgencyPermissionAuditLog` when they are missing. An existing tenant must run `026` by hand after `024` and `025`. Startup does not run it. `027_AgencyUserRoles.sql` creates `dbo.AgencyUserRoles` when it is missing. An existing tenant must run `027` by hand after `024`, `025`, and `026`. Startup does not run it. `028_AgencyUserPermissionOverrides.sql` creates `dbo.AgencyUserPermissionOverrides` and adds `AgencyUserRoles.OverrideRevision` when they are missing. An existing tenant must run `028` by hand after `027`. Startup does not run it. The Roles listing keeps `AgencyRole_GetAll` unchanged and adds Assigned Employees from one grouped tenant query after the page returns. `020_DocumentFiles.sql` creates `dbo.DocumentFiles` and the DocumentFile procedures when they are missing. Run `020` on each existing tenant database. Startup does not run it. `001_TenentDB_Schema.sql` creates `Dashboard_Occasions_GetAll` for a new tenant and still creates the two older occasion procedures. Startup does not run them.
- **Sequences** (`Infrastructure/App_Data/Sequance/`): `LeadManagement_Seq`

### Docker

A `Dockerfile` exists at `InsureSys.WebApp/Dockerfile` (currently targets .NET 8 preview images — **needs updating to .NET 10** when deploying). Multi-stage build: restore → build → publish → runtime.

### Tenant master enforcement and sidebar (Phase 12)

Country, State, Insurance Type and Lead Status now use the same tenant cookie roles and current-user authorization framework as the Phase 11F Company pilot. Their GET listings and POST grids require their own View. Their GET Add and Edit routes and their conventional Save and GET/POST duplicate-validation routes require View plus the exact Create or Edit operation selected by PermissionOperationAuthorizer. Attribute routes define the form intent. Save accepts an explicit zero record ID for Create and a positive Int32 for Edit, with a consistent form mode. Invalid or conflicting IDs are denied before tenant data access. Validators send the actual record ID and exclude only a validated edit row. State also validates the active Country parent and scopes its duplicate checks to that country. Server-side Save repeats validation. IsActive changes use Edit and there are no separate status endpoints for these controllers.

Save and HTTP DELETE validate the cookie antiforgery token. The controllers copy editable fields onto the validated record. Country and State use tenant-local rows. Lead Status and Insurance Type also check the stored agency where populated. The repositories preserve server-owned fields on updates. The Insurance Type form checks posted Company IDs against one eligible dropdown result and preserves the existing template catalog, fallback and inactive policy behavior. Its update continues to save the master row and related mapping changes together. State's active Country lookup does not require Countries.View. Existing Customer, Lead, Policy, import and dashboard lookups retain their existing authorization and data contracts. No new shared lookup endpoint exposes full master records.

The tenant layout projects the five View codes through the scoped permission service. It renders the section only when one child is available and gates each child independently in Company, Country, State, Insurance Type and Lead Status order. The responsive sidebar uses the same markup. Tag helpers gate Add and form submit controls. The four listings project Edit and Delete once through IPageGridCapabilityProjector and load the existing grid bridge via bundleconfig.json. DataTables separately authorizes each listing request, removes inaccessible data on 401/403 and keeps failure responses distinct from empty results. A forbidden Delete on the new grids causes a View recheck, and a failed mutation receives no success notice. Remote-validation failures finish client validation with an error.

Normal navigation uses the existing local sign-in and denial handling. AJAX receives 401, 403 or 503 for unauthenticated, denied or unavailable permission decisions. Permission-dependent controls reuse the current-user request snapshot. Phase 11 cache and invalidation contracts remain in place and Disabled remains the supported configuration. No new permission codes, scripts, migrations, tables or deployment changes are needed. Existing tenants still require the supported schema through script 028.

The physical route matrix, procedures, rollback and runtime records are in Developer Guide/Phase12_Remaining_Masters_and_Sidebar_Enforcement_Guide.txt. Phase 11F and 11G remain historical records. Phase 10.1 runtime concurrency and Phase 11 cache, browser, tenant isolation and authorization checks are still pending. Compilation and static verification do not establish runtime release readiness.

### My Leads enforcement (Phase 13)

| Effective permission | Controller surface | Additional prerequisite |
| --- | --- | --- |
| Leads.View | GET /Leads, POST /Lead/GetData | Eligible tenant actor |
| Leads.Create | GET /Leads/Add, POST /Lead/SaveLead for new rows | Leads.View |
| Leads.Edit | GET /Leads/Edit/{id}, POST /Lead/SaveLead for existing rows | Leads.View |
| Leads.Delete | DELETE /Lead/Delete | Leads.View |
| Leads.Assign | GET /Lead/AssignmentOptions, POST /Lead/Assign, optional assignment in SaveLead | Leads.View |
| Leads.Convert | POST /Lead/ConvertToCustomer | Leads.View |

LeadController uses the tenant cookie boundary, RequirePermission, and the scoped operation authorizer. AgencyAdmin uses verified current-agency membership and routing. Agents use effective role and individual decisions through the existing dependency graph. View independently gates the list and grid. The My Leads menu and Add and form controls use Razor permissions. The protected DataTables bridge projects Edit and Delete. The Lead view adds exact Assign and Convert flags from the same request snapshot.

The agency-wide list retains Lead_GetAll, search, bounded paging and both converted modes. Sort expressions use known columns and a server-selected direction. JSON projects seven displayed fields and exposes LeadID and a conversion flag only for eligible action rows. A bounded query checks eligibility for the returned page when actions are possible. Both modes omit customer references, employee directories and unused lead fields.

Save checks the explicit record identifier and matches it to an ASP.NET Core protected form ticket bound to the verified actor and agency. It rechecks the selected permission before business reads. POST /Lead/GetCompaniesByPolicyType needs Create or Edit and validates the tenant policy-type/mapping/company relationship. Lead form dropdowns and Save validation use tenant-local selectable references. Master management permissions remain independent.

A blank assignee uses the creator on insert and preserves the stored assignment on edit. The Lead-specific picker and assignment endpoints use eligible active Master sub-users for the current agency. The assignment-only endpoint updates AssignedTo with a comparison against the original nullable value. An ordinary edit omits AssignedTo unless the caller intentionally changes it. Edit updates only supported fields, preserving the stored creator, inquiry date, activity and conversion link. A legacy null AgencyID is stamped during edit. Converted or inconsistently linked rows are read-only for Lead mutations.

ILeadService is registered to LeadRepository. Conversion uses the tenant EF execution strategy and one transaction. An update lock on the Lead key serializes converters. The repository checks both link directions, inserts the customer, writes its encrypted identifier and writes the Lead link before commit. It preserves the Lead and copies the current assignee. A repeated or uncertain commit request checks both links again. A verified AgencyAdmin can receive the existing Customer/Edit destination when the customer link is valid. Agents remain in My Leads after conversion.

Dashboard/LeadFollowUps keeps its independent legacy widget route and current tenant-role checks. Its grid still returns follow-up contact data, source, dates, status and notes, and has no Lead management links. The reminder remains a placeholder. Dashboard.ViewFollowUps still depends on Dashboard.View in the catalogue. Applying those permissions to the Dashboard widget and POST remains a separate rollout.

Phase 13 adds no schema, configuration, cache provider or permission versions. Requests reuse the current-user snapshot across authorization and presentation. A separate AJAX request authorizes afresh. Lead changes require no permission audit or cache invalidation. The physical route inventory, 28 runtime cases, evidence queries and rollback are in Developer Guide/Phase13_Lead_Management_Enforcement_Guide.txt. Browser, role override, SQL Server concurrency, rollback and tenant fixture checks remain pending. Prior Phase 10.1, 11 and 12 evidence stays in the respective guides.

### My Customers enforcement (Phase 14)

Phase 14 extends the Phase 11–13 permission framework to My Customers, Customer Import, template download, and the `Dashboard/Occasions` customer contact projection. Company, Country, State, Insurance Type, Lead Status, My Leads, and My Customers are now enforced under the new framework. Full Policies, Documents, Communications/Reminders, and Dashboard widget rollouts remain separate.

| Effective permission | Surface / action | Prerequisite / notes |
| --- | --- | --- |
| `Customers.View` | `GET /Customers`, `POST /Customer/GetData` | Eligible tenant actor (`AgencyAdmin,Agent`; `SuperAdmin` excluded) |
| `Customers.Create` | `GET /Customer/Add`, `POST /Customer/SaveCustomer` (id=0) | `Customers.View`; allows initial contact entry without `EditContactDetails` |
| `Customers.Edit` | `GET /Customer/Edit/{id}`, `POST /Customer/SaveCustomer` (id>0) | `Customers.View`; targeted update preserves denied contacts, `IsActive`, reminder flags, `AssignedTo`, `LeadID`, `CreatedByUserId`, `CreatedOn`, `AgencyID`, `EncryptedCustomerId` |
| `Customers.Delete` | `DELETE /Customer/Delete` | `Customers.View`, antiforgery, agency-scoped soft delete |
| `Customers.Import` | `GET /CustomerImport`, `POST /CustomerImport/Upload` | `Customers.View`; upload also enforces `Customers.ViewContactDetails` before parsing (dedup guard) and per-row `Policies.Create` / `Policies.EditPremium` / `Policies.EditPayment` before policy checks/writes |
| `Customers.Assign` | `GET /Customer/AssignmentOptions`, `POST /Customer/Assign`, optional picker on `SaveCustomer` | `Customers.View`; conditional update on original nullable `AssignedTo` via DataProtection ticket |
| `Customers.ViewContactDetails` | Grid `Email`/`Phone` + search/sort, `GET /Customer/ContactDetails`, read-only Edit display, `Dashboard/Occasions` `Phone`/`Email` | `Customers.View` |
| `Customers.EditContactDetails` | Editable contact/location group on Edit + `GET /Customer/GetStatesByCountry` on Edit | `Customers.Edit` and `Customers.ViewContactDetails`; unexpected posted contact keys on Edit reject with 403 |
| `Customers.DownloadImportTemplate` | `GET /Customer/DownloadImportTemplate` | `Customers.Import` |
| `Customers.UpdateStatus` | `POST /Customer/UpdateStatus` | `Customers.View`, antiforgery, explicit bool `status`; `SaveCustomer` never updates `IsActive` on Edit |

Key implementation rules:
- **Retained legacy boundaries**: All eight policy actions on `CustomerController` (`ManagePolicies`, `SavePolicies`, `DeletePolicy`, `GetPolicyPartial`, `GetMotorPolicyPartial`, `GetHealthPolicyPartial`, `GetLifePolicyPartial`, `GetPersonalAccidentPolicyPartial`) are explicitly `[Authorize(Roles = nameof(Roles.AgencyAdmin))]`. `DocumentsController` remains `AgencyAdmin`-only, and `_DocumentsSection` / `documents.min.js` / `customerwithpolicies` submit option are omitted and rejected for non-`AgencyAdmin` callers.
- **Policy count & link**: Shown on `ListOfCustomers` and included in `Customer_GetAll` (`@IncludePolicyCount = 1`) only when `AgencyAdmin` AND `Policies.View`.
- **SQL & fail-closed behavior**: `029_Customer_GetAll_Permissions.sql` (mirrored in `Customer_GetAll.sql` and `001_TenentDB_Schema.sql`) and `030_Dashboard_Occasions_GetAll_Permissions.sql` (mirrored in `001_TenentDB_Schema.sql`) remove dynamic SQL concatenation, default `@IncludeContactDetails` and `@IncludePolicyCount` to `0`, restrict search/sort/counts by flag, and skip `PolicyDetails` aggregation when `@IncludePolicyCount = 0`. Un-upgraded tenants throw `SqlException` 8144 → `TenantSchemaMismatchException` → HTTP 503 (never falling back to unrestricted SQL).
- **Lead conversion**: `LeadController.ConvertToCustomer` checks effective `Permissions.Customers.Edit` instead of hardcoding `AgencyAdmin` for `canOpenCustomer`. Destination `/Customer/Edit/{token}` independently re-checks permissions and redacts contacts if `ViewContactDetails` is absent.
- **Reminder preferences**: Editable on `AddEditCustomer` / `SaveCustomer` only with effective `Policies.ManageRenewalPreferences`; otherwise defaults apply on Create (`Sms=true`, `Email=true`, `WhatsApp=false`) and stored values are preserved on Edit.
- **Protected tickets & transactions**: `CreateCustomerWithEncryptedIdAsync` inserts and encrypts the ID in one tenant transaction. `CustomerFormTicket` and `CustomerAssignmentTicket` use ASP.NET Core Data Protection bound to customer id, agency id, and actor id.
- **Navigation & grid**: `_Layout.cshtml` gates My Customers with `Customers.View` and File Upload (parent + child) with `Customers.Import`. `ListOfCustomers.cshtml` uses `IPageGridCapabilityProjector`, `_GridPermissionProjection`, `_gridPermissionBridge.min.js`, exact boolean attributes, and `permissionGrid: true`.
- **Deployment order**: Apply scripts through `028`, then `029_Customer_GetAll_Permissions.sql` and `030_Dashboard_Occasions_GetAll_Permissions.sql` by hand on existing tenant databases. Historical script `019_DashboardOccasions_GetAll.sql` and `.bak` remain unchanged. No new permission codes, tables, columns, or EF migrations were added.
- **Testing guide**: `Developer Guide/Phase14_Customer_Management_Enforcement_Guide.txt` (34 test cases `14-TC-01` through `14-TC-34`, currently `NOT EXECUTED`). Prior Phase 10.1 and 11–13 pending runtime checks remain carried forward.
