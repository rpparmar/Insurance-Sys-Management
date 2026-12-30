using Insurancesys.web.Authorization;
using Insurancesys.web.CustomerImport;
using Insurancesys.web.Middleware;
using Insurancesys.web.Services;
using Insurancesys.web.Utility;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.Interface;
using InsuranceSys.Application.PermissionCache;
using InsuranceSys.Application.PolicyForms;
using Insurancesys.web.PolicyForms;
using Insurancesys.web.PolicyForms.Handlers;
using InsuranceSys.Infrastructure.Caching;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using InsuranceSys.Infrastructure.Logging;
using InsuranceSys.Domain;
using InsuranceSys.Infrastructure.Messaging;
using InsuranceSys.Infrastructure.Messaging.Providers;
using InsuranceSys.Infrastructure.Repositories;
using InsuranceSys.Infrastructure.Storage;
using InsuranceSys.Infrastructure.Utility;
using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using System.Text;

namespace Insurancesys.web
{
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Development-only: optional LocalMasterConnection overrides ConnectionStrings:MasterConnection for the whole host
            // (Serilog, EF MasterDbContext, repositories) without renaming keys or touching Infrastructure.
            if (builder.Environment.IsDevelopment())
            {
                var localMaster = builder.Configuration.GetConnectionString("LocalMasterConnection");
                if (!string.IsNullOrWhiteSpace(localMaster))
                {
                    builder.Configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:MasterConnection"] = localMaster.Trim()
                        });
                }
            }

            #region Serilog — Phase 1: bootstrap logger (console only, before DI is available)
            // IServiceScopeFactory (needed by TenantAwareSqlSink) is only available after
            // builder.Build(). Use a Console sink here so startup/config errors are still
            // captured, then swap to the full tenant-aware SQL sink in Phase 2 below.
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Fatal) // Ignore all Microsoft logs
                .MinimumLevel.Override("System", LogEventLevel.Fatal)    // Ignore all System logs
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .CreateLogger();

            builder.Host.UseSerilog();
            #endregion

            builder.Services
                .AddControllersWithViews(options =>
                {
                    options.RespectBrowserAcceptHeader = true;
                    options.ReturnHttpNotAcceptable = true;
                })
                .AddXmlSerializerFormatters();
            //.AddRazorRuntimeCompilation(); // Optional - allows cshtml runtime updates (dev)

            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddMemoryCache();
            builder.Services.AddHttpContextAccessor();

            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30); // Set session timeout.
                options.Cookie.HttpOnly = true; // Make the session cookie HTTP-only for security.
                options.Cookie.IsEssential = true; // Ensure the session cookie is essential.
            });

            // Add AutoMapper
            builder.Services.AddAutoMapper(_ => { }, typeof(ViewModelDtoMapping).Assembly); // Scans for profiles in the assembly           

            #region Database Contexts
            builder.Services.AddDbContext<MasterDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("MasterConnection") ?? string.Empty,
                    sql => sql.EnableRetryOnFailure(3)));
            #endregion

            #region EF Core Shared Compiled Model (CRITICAL: prevents model cache explosion per tenant)
            // EF Core uses DbContextOptions as a cache key for the compiled IModel.
            // Without this, each tenant (unique connection string) compiles and pins its own
            // copy of the model in a static ConcurrentDictionary — with 500 tenants that
            // is 500 × 2-10 MB = 1-5 GB of Gen 2 pinned memory that is NEVER evicted.
            // Solution: build the model ONCE at startup using a placeholder connection,
            // register it as a singleton, and inject it into EFdbContextProvider so all
            // tenant contexts share the same pre-compiled metadata.
            var sharedModelOptions = new DbContextOptionsBuilder<EfdbContext>()
                .UseSqlServer("Server=placeholder;Database=placeholder;Trusted_Connection=True;")
                .Options;
            using (var tempCtx = new EfdbContext(sharedModelOptions))
            {
                // EF Core compiles OnModelCreating here and caches the result.
                var compiledModel = tempCtx.Model;
                builder.Services.AddSingleton<IModel>(compiledModel);
            }
            #endregion

            RegisterDependency(builder);

            #region Authentication — Cookie (default for MVC) + JWT Bearer (for API controllers)
            var jwtSecret = builder.Configuration["JwtSettings:SecretKey"]
                ?? throw new InvalidOperationException("JwtSettings:SecretKey is not configured.");
            var jwtIssuer = builder.Configuration["JwtSettings:Issuer"] ?? "InsureSysManagement";
            var jwtAudience = builder.Configuration["JwtSettings:Audience"] ?? "InsureSysManagement";

            builder.Services.AddAuthentication(options =>
            {
                // Cookie is the default for all MVC/Razor actions that use [Authorize] without a scheme.
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                options.Cookie.Name = "CookieAuth";
                options.LoginPath = "/";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = true;
                options.EventsType = typeof(PermissionCookieAuthenticationEvents);
            })
            .AddJwtBearer(options =>
            {
                // JWT Bearer is used only by API controllers that explicitly declare
                // [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)].
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtIssuer,
                    ValidateAudience = true,
                    ValidAudience = jwtAudience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
                    ClockSkew = TimeSpan.Zero
                };
            });
            builder.Services.AddPermissionAuthorization();
            #endregion

            #region CORS — allow Angular dev server and production origin
            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? Array.Empty<string>();

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AngularPolicy", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                });
            });
            #endregion

            #region API versioning
            builder.Services.AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);

                    options.AssumeDefaultVersionWhenUnspecified = true;

                    options.ReportApiVersions = true;

                    options.ApiVersionReader =
                        new UrlSegmentApiVersionReader();
                });

            #endregion
            #region Initialize Encryption
            var encryptionKey = builder.Configuration["Encryption:MasterKey"];
            if (!string.IsNullOrEmpty(encryptionKey))
                Cryptography.Initialize(encryptionKey);
            #endregion

            var app = builder.Build();

            #region Serilog — Phase 2: swap to tenant-aware SQL sink (DI now available)
            // Replace the bootstrap Console logger with TenantAwareSqlSink, which can
            // resolve IHttpContextAccessor and ITenantConnectionResolver at write-time.
            // When an AgencyId claim is present, logs go to the tenant DB; otherwise
            // they fall back to the master DB — both into the AppLogs table.
            var scopeFactory  = app.Services.GetRequiredService<IServiceScopeFactory>();
            var masterConnStr = app.Configuration.GetConnectionString("MasterConnection")
                                ?? throw new InvalidOperationException("MasterConnection connection string is not configured.");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Fatal)
                .MinimumLevel.Override("System", LogEventLevel.Fatal)
                .Enrich.FromLogContext()
                .WriteTo.TenantAwareMSSqlServer(
                    scopeFactory:            scopeFactory,
                    masterConnectionString:  masterConnStr,
                    restrictedToMinimumLevel: LogEventLevel.Information)
                .CreateLogger();
            #endregion

            #region Object storage startup validation
            // Resolve validated options after the SQL sink is active so a missing key fails with a named message.
            // Access keys are never logged.
            _ = app.Services.GetRequiredService<IOptions<ObjectStorageOptions>>().Value;
            _ = app.Services.GetRequiredService<IOptions<DocumentOptions>>().Value;
            #endregion

            #region Seed Master DB
            using (var scope = app.Services.CreateScope())
            {
                var masterDb = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
                await masterDb.Database.EnsureCreatedAsync();
                await masterDb.SeedSuperAdminAsync();
            }
            #endregion

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }
            app.UseSession();
            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();
            app.UseCors("AngularPolicy");
            app.UseMiddleware<ExceptionHandlingMiddleware>();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Login}/{action=Login}/{id?}");

            PermissionEndpointValidator.Validate(app);

            await app.RunAsync();
        }

        private static void RegisterDependency(WebApplicationBuilder builder)
        {
            // JWT token generation service (singleton — stateless, uses IConfiguration)
            builder.Services.AddSingleton<JwtService>();

            // Tenant infrastructure (Singleton for cache, Scoped for per-request components)
            builder.Services.AddSingleton<ITenantConnectionCache, TenantConnectionCache>();
            builder.Services.AddScoped<ITenantConnectionResolver, TenantConnectionResolver>();

            // Connection providers (Scoped - one per request, tenant-aware)
            builder.Services.AddScoped<IEFdbContextProvider, EFdbContextProvider>();
            builder.Services.AddScoped<ISqlConnectionProvider, SqlConnectionProvider>();
            builder.Services.AddScoped<IAdoNetDBContext, AdoNetDBContext>();

            // Master DB services
            builder.Services.AddScoped<IMasterLoginService, MasterLoginRepository>();
            builder.Services.AddScoped<IAgencyOnboardingService, AgencyOnboardingRepository>();
            builder.Services.AddScoped<ISubUsersService, SubUsersRepository>();

            // Existing tenant-scoped services
            builder.Services.AddScoped<ICompanyService, CompanyRepository>();
            builder.Services.AddScoped<IAgencyRoleService, AgencyRoleRepository>();
            builder.Services.AddScoped<IAgencyRolePermissionService, AgencyRolePermissionRepository>();
            builder.Services.AddScoped<IAgencyUserRoleService, AgencyUserRoleRepository>();
            builder.Services.AddScoped<IAgencyUserRoleAssignmentService, AgencyUserRoleAssignmentService>();
            builder.Services.AddScoped<IEmployeePermissionOverrideStore, EmployeePermissionOverrideRepository>();
            builder.Services.AddScoped<IEmployeePermissionOverrideService, EmployeePermissionOverrideService>();
            builder.Services.AddScoped<IEmployeePermissionResolver, EmployeePermissionResolver>();
            builder.Services.AddOptions<PermissionCacheOptions>()
                .Bind(builder.Configuration.GetSection(PermissionCacheOptions.SectionName))
                .PostConfigure(options =>
                {
                    options.EnvironmentName = builder.Environment.EnvironmentName;
                    if (string.IsNullOrWhiteSpace(options.Provider))
                        options.Provider = PermissionCacheConstants.DisabledProvider;
                    if (options.Capacity <= 0)
                        options.Capacity = PermissionCacheConstants.DefaultCapacity;
                    if (options.AbsoluteExpirationMinutes <= 0)
                        options.AbsoluteExpirationMinutes = PermissionCacheConstants.DefaultAbsoluteExpirationMinutes;
                    if (string.IsNullOrWhiteSpace(options.TenantGeneration))
                        options.TenantGeneration = PermissionCacheConstants.DefaultTenantGeneration;
                });
            builder.Services.AddSingleton(serviceProvider =>
                serviceProvider.GetRequiredService<IOptions<PermissionCacheOptions>>().Value);
            builder.Services.AddSingleton<IPermissionCacheStore>(serviceProvider =>
            {
                var options = serviceProvider.GetRequiredService<PermissionCacheOptions>();
                if (string.Equals(options.Provider, PermissionCacheConstants.MemoryProvider, StringComparison.OrdinalIgnoreCase))
                    return new MemoryPermissionCacheStore(options);

                return new DisabledPermissionCacheStore();
            });
            builder.Services.AddScoped<IPermissionCacheCoordinator, PermissionCacheCoordinator>();
            builder.Services.AddScoped<IPermissionCacheTenantBinding, PermissionCacheTenantBinding>();
            builder.Services.AddScoped<ISignedInAgencyAccessor, SignedInAgencyAccessor>();
            builder.Services.AddScoped<IAuthenticatedCallerAccessor, AuthenticatedCallerAccessor>();
            builder.Services.AddScoped<ICurrentUserPermissionService, CurrentUserPermissionService>();
            builder.Services.AddScoped<IPageGridCapabilityProjector, PageGridCapabilityProjector>();
            builder.Services.AddScoped<PermissionCookieAuthenticationEvents>();
            builder.Services.AddScoped<PermissionOperationAuthorizer>();
            builder.Services.AddScoped<IPermissionCacheInvalidator, PermissionCacheInvalidator>();
            builder.Services.AddScoped<ILeadService, LeadRepository>();
            builder.Services.AddScoped<ILoginService, LoginRepository>();
            builder.Services.AddScoped<IInsuranceTypeService, InsuranceTypeRepository>();
            builder.Services.AddScoped<IPolicyFormResolver, PolicyFormResolver>();
            builder.Services.AddScoped<PolicyFormPersistence>();
            builder.Services.AddScoped<IPolicyFormHandler, MotorPolicyFormHandler>();
            builder.Services.AddScoped<IPolicyFormHandler, HealthPolicyFormHandler>();
            builder.Services.AddScoped<IPolicyFormHandler, LifePolicyFormHandler>();
            builder.Services.AddScoped<IPolicyFormHandler, PersonalAccidentPolicyFormHandler>();
            builder.Services.AddScoped<IPolicyFormHandler, FirePolicyFormHandler>();
            builder.Services.AddScoped<IPolicyFormHandler, BurglaryPolicyFormHandler>();
            builder.Services.AddScoped<IPolicyFormHandler, WorkmenCompPolicyFormHandler>();
            builder.Services.AddScoped<IPolicyFormHandler, StandardPolicyFormHandler>();
            builder.Services.AddScoped<IPolicyFormRegistry, PolicyFormRegistry>();
            builder.Services.AddScoped<IDropDownBinderService, DropDownBinderRepository>();
            builder.Services.AddScoped<ILeadStatusService, LeadStatusRepository>();
            builder.Services.AddScoped<ICustomerService, CustomerRepository>();
            builder.Services.AddScoped<CustomerWorkbookImporter>();
            builder.Services.AddScoped<ICustomerImportService, CustomerImportService>();
            builder.Services.AddScoped<ICountryService, CountryRepository>();
            builder.Services.AddScoped<IStateService, StateRepository>();
            builder.Services.AddScoped<IDashboardOverviewService, DashboardOverviewRepository>();
            builder.Services.AddScoped<IDashboardReminderReviewService, DashboardReminderReviewRepository>();
            builder.Services.AddScoped<IDashboardReviewGridService, DashboardReviewGridRepository>();
            builder.Services.AddScoped<IAgencyCommunicationSettingsService, AgencyCommunicationSettingsRepository>();
            builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
            builder.Services.AddHttpClient(Constants.CommunicationSettings.MessagingHttpClientName, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(Constants.CommunicationSettings.SmsHttpTimeoutSeconds);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false
            });
            builder.Services.AddSingleton<IMessagingProvider, GenericJsonGatewayProvider>();
            builder.Services.AddSingleton<IMessagingProvider, Msg91Provider>();
            builder.Services.AddSingleton<IMessagingProvider, Fast2SmsProvider>();
            builder.Services.AddSingleton<IMessagingProviderRegistry, MessagingProviderRegistry>();
            builder.Services.AddScoped<ITextMessageSender, ProviderTextMessageSender>();
            builder.Services.AddScoped<IWhatsAppMessageSender, ProviderWhatsAppMessageSender>();
            builder.Services.AddSingleton<IMessageTemplateRenderer, MessageTemplateRenderer>();
            builder.Services.AddScoped<ReminderCandidateQuery>();
            builder.Services.AddScoped<ReminderDeliveryService>();
            builder.Services.AddOptions<MessagingOptions>()
                .Bind(builder.Configuration.GetSection(MessagingOptions.SectionName))
                .ValidateOnStart();
            builder.Services.AddSingleton<IValidateOptions<MessagingOptions>, MessagingOptionsValidator>();

            // Object storage: validated R2 options, shared S3 client, scoped storage and upload validator.
            builder.Services.AddOptions<ObjectStorageOptions>()
                .Bind(builder.Configuration.GetSection(ObjectStorageConstants.SectionName))
                .ValidateOnStart();
            builder.Services.AddSingleton<IValidateOptions<ObjectStorageOptions>, ObjectStorageOptionsValidator>();
            builder.Services.AddSingleton(serviceProvider =>
            {
                var storageOptions = serviceProvider.GetRequiredService<IOptions<ObjectStorageOptions>>().Value;
                var s3Config = new AmazonS3Config
                {
                    ServiceURL = storageOptions.ServiceUrl,
                    AuthenticationRegion = ObjectStorageConstants.AuthenticationRegion,
                    ForcePathStyle = true,
                    RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                    ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
                };

                return new AmazonS3Client(storageOptions.AccessKeyId, storageOptions.SecretAccessKey, s3Config);
            });
            builder.Services.AddSingleton<IAmazonS3>(serviceProvider => serviceProvider.GetRequiredService<AmazonS3Client>());
            builder.Services.AddScoped<IFileStorageService, R2FileStorageService>();
            builder.Services.AddScoped<IUploadContentValidator, UploadContentValidator>();
            builder.Services.AddOptions<DocumentOptions>()
                .Bind(builder.Configuration.GetSection(Constants.Documents.SectionName))
                .ValidateOnStart();
            builder.Services.AddSingleton<IValidateOptions<DocumentOptions>, DocumentOptionsValidator>();
            builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
            builder.Services.AddScoped<IDocumentService, DocumentService>();

            var maxUploadBytes = builder.Configuration.GetValue("ObjectStorage:MaxUploadBytes", Constants.ObjectStorage.DefaultMaxUploadBytes);
            var maxFilesPerRequest = builder.Configuration.GetValue("Documents:MaxFilesPerRequest", Constants.Documents.DefaultMaxFilesPerRequest);
            var requestBodyLimit = (maxFilesPerRequest * maxUploadBytes) + Constants.Documents.RequestBodyOverheadBytes;
            builder.Services.Configure<FormOptions>(options =>
            {
                options.MultipartBodyLengthLimit = requestBodyLimit;
                options.ValueLengthLimit = int.MaxValue;
                options.MultipartHeadersLengthLimit = int.MaxValue;
            });
            builder.WebHost.ConfigureKestrel(options =>
            {
                options.Limits.MaxRequestBodySize = requestBodyLimit;
            });
            builder.Services.AddHttpClient();
        }
    }
}