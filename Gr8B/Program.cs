using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Gr8B.Models;
using Gr8B.Services;
using Gr8B.Engine;
using Gr8B.Data;
using Gr8B.Mapping;
using ISalesInvoiceService = Gr8B.Engine.ISalesInvoiceService;
using Serilog;
using Gr8B.Middleware;
using Gr8B.Middleware.Gr8B.Middleware;
using Gr8B.Models.Identity;
using Gr8B.Security;

// Komenda bootstrapu jest obsługiwana przed parserem konfiguracji i nie trafia do konfiguracji aplikacji.
const string BootstrapCommand = "--bootstrap-admin";
var bootstrapRequested = args.Contains(BootstrapCommand, StringComparer.OrdinalIgnoreCase);
var effectiveArgs = args.Where(a => !string.Equals(a, BootstrapCommand, StringComparison.OrdinalIgnoreCase)).ToArray();

if (bootstrapRequested && effectiveArgs.Any(a => a.Contains("AdminPassword", StringComparison.OrdinalIgnoreCase)))
{
    Console.Error.WriteLine("Hasło administratora nie może być przekazane jako argument. Użyj konfiguracji spoza repozytorium (np. zmienna środowiskowa Bootstrap__AdminPassword lub user-secrets).");
    return 2;
}

var builder = WebApplication.CreateBuilder(effectiveArgs);

var protectionKeyPath = builder.Configuration["DataProtection:KeyPath"];
if (!string.IsNullOrWhiteSpace(protectionKeyPath))
    builder.Services.AddDataProtection().SetApplicationName("Gr8B")
        .PersistKeysToFileSystem(new DirectoryInfo(protectionKeyPath));

var knownProxy = builder.Configuration["ReverseProxy:KnownProxy"];
if (!string.IsNullOrWhiteSpace(knownProxy))
{
    var proxyAddress = IPAddress.Parse(knownProxy);
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        options.KnownProxies.Add(proxyAddress);
    });
}

builder.Services.AddHealthChecks().AddCheck<Gr8B.Infrastructure.DatabaseReadinessCheck>("database");

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.LogoutPath = "/Account/Logout";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    options.SlidingExpiration = true;
});

// Globalna ochrona CSRF dla niebezpiecznych metod HTTP; token przesyłany w formularzu lub nagłówku.
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<Gr8B.Infrastructure.ActorRequirementExceptionFilter>();
    options.Filters.Add<Gr8B.Infrastructure.CompanyContextExceptionFilter>();
});
builder.Services.AddRazorPages();
builder.Services.AddAuthorization(AuthorizationPolicies.Configure);
builder.Services.Configure<BootstrapOptions>(builder.Configuration.GetSection("Bootstrap"));
builder.Services.AddScoped<AdminAccessGuard>();
builder.Services.AddSingleton<Gr8B.Engine.IFinanceProfileGate, Gr8B.Engine.ConfigurationFinanceProfileGate>();
builder.Services.AddScoped<Gr8B.Engine.ISalesOrderConfirmationService, Gr8B.Engine.SalesOrderConfirmationService>();
builder.Services.AddScoped<Gr8B.Engine.SalesQuotationReleaseService>();
builder.Services.AddScoped<Gr8B.Engine.SalesQuotationConversionService>();
builder.Services.AddScoped<Gr8B.Engine.SalesQuotationCopyService>();
builder.Services.AddScoped<Gr8B.Engine.IOrderExecutionReader, Gr8B.Engine.FulfillmentExecutionReader>();
builder.Services.AddScoped<Gr8B.Engine.ISalesFulfillmentService, Gr8B.Engine.SalesFulfillmentService>();
builder.Services.AddSingleton<Gr8B.Engine.IFulfillmentAllocationReader, Gr8B.Engine.NoAllocationReader>();
builder.Services.AddScoped<Gr8B.Engine.IFulfillmentReversalService, Gr8B.Engine.FulfillmentReversalService>();
builder.Services.AddScoped<Gr8B.Engine.ISettlementDraftService, Gr8B.Engine.SettlementDraftService>();
builder.Services.AddScoped<Gr8B.Engine.IProjectMeasuresService, Gr8B.Engine.ProjectMeasuresService>();
builder.Services.AddScoped<Gr8B.Engine.IProjectPhaseService, Gr8B.Engine.ProjectPhaseService>();
builder.Services.AddScoped<Gr8B.Engine.WorkCardReader>();
builder.Services.AddScoped<Gr8B.Engine.IWorkCardReader>(sp => sp.GetRequiredService<Gr8B.Engine.WorkCardReader>());
builder.Services.AddScoped<Gr8B.Engine.IWorkExecutionReader>(sp => sp.GetRequiredService<Gr8B.Engine.WorkCardReader>());
builder.Services.AddScoped<Gr8B.Engine.IWorkCardService, Gr8B.Engine.WorkCardService>();
builder.Services.AddScoped<Gr8B.Engine.IPurchaseOrderService, Gr8B.Engine.PurchaseOrderService>();
builder.Services.AddScoped<Gr8B.Engine.IPurchaseReceiptService, Gr8B.Engine.PurchaseReceiptService>();
builder.Services.AddScoped<Gr8B.Engine.IProductionService, Gr8B.Engine.ProductionService>();
builder.Services.AddScoped<Gr8B.Engine.IProductionExecutionService, Gr8B.Engine.ProductionExecutionService>();
builder.Services.AddScoped<Gr8B.Engine.IWorkOrderService, Gr8B.Engine.WorkOrderService>();
builder.Services.AddScoped<Gr8B.Engine.ISalesOrderRevisionService, Gr8B.Engine.SalesOrderRevisionService>();
builder.Services.AddScoped<Gr8B.Security.IOperationRightService, Gr8B.Security.OperationRightService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Gr8B.Companies.ICompanyContext, Gr8B.Companies.HttpCompanyContext>();
builder.Services.AddScoped<Gr8B.Companies.ICompanyCache, Gr8B.Companies.CompanyCache>();
builder.Services.AddScoped<AdminBootstrapper>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<NumberSequenceService>();
builder.Services.AddScoped<INumberSequenceService, NumberSequenceService>();

builder.Services.AddScoped<ISalesInvoiceService, SalesInvoiceService>();
builder.Services.AddScoped<ICrmOpportunityService, CrmOpportunityService>();
builder.Services.AddScoped<ICrmActivityService, CrmActivityService>();
builder.Host.UseSerilog((ctx, lc) =>
{
    lc.ReadFrom.Configuration(ctx.Configuration);
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IEmployeeLinkStore, EmployeeLinkStore>();
builder.Services.AddScoped<IUserContextService, UserContextService>();
builder.Services.AddScoped<IDropdownProvider, DropdownProvider>();
builder.Services.AddMemoryCache();



builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", "erp")));


builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AuthConnection"),
        pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", "auth")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<AuthDbContext>()
    .AddDefaultTokenProviders();
//.AddDefaultUI();
// AutoMapper 16+ wymaga klucza licencyjnego (AutoMapper:LicenseKey, konfiguracja spoza Git); bez klucza działa z ostrzeżeniem w logu.
builder.Services.AddAutoMapper(cfg =>
{
    cfg.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"];
    cfg.AddMaps(typeof(MappingProfile));
});

var app = builder.Build();

if (bootstrapRequested)
{
    // Jednorazowa komenda: nie uruchamia serwera HTTP; błąd daje niezerowy kod zakończenia.
    using var scope = app.Services.CreateScope();
    var result = await scope.ServiceProvider.GetRequiredService<AdminBootstrapper>().RunAsync();
    (result.ExitCode == 0 ? Console.Out : Console.Error).WriteLine(result.Message);
    return result.ExitCode;
}

// === Middleware pipeline ===
if (!string.IsNullOrWhiteSpace(knownProxy))
    app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}



app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseAjaxRequestMarker();

app.MapHealthChecks("/health/ready").AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.UseEndpoints(endpoints =>
{
    endpoints.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

    endpoints.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");
});

// Normalny start nie tworzy ról ani kont. Pierwszego administratora tworzy wyłącznie `--bootstrap-admin`.
app.Run();
return 0;

// Wymagane przez WebApplicationFactory w testach integracyjnych.
public partial class Program { }
