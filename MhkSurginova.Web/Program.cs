using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Identity;
using MhkSurginova.Web.Options;
using MhkSurginova.Web.Services;

var builder = WebApplication.CreateBuilder(args);
var throwOnValidationFailure = builder.Configuration.GetValue("Validation:ThrowOnFailure", !builder.Environment.IsEnvironment("Testing"));

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection("Database"));
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "MhkSurginova.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(8);
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var provider = builder.Configuration["Database:Provider"];
    var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
    var sqlServerConnection = builder.Configuration.GetConnectionString("SqlServerConnection") ?? defaultConnection;
    var sqliteConnection = builder.Configuration.GetConnectionString("SqliteConnection") ?? defaultConnection ?? "Data Source=mhk-surginova.db";

    if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(sqlServerConnection))
    {
        options.UseSqlServer(
            sqlServerConnection,
            sqlServerOptions => sqlServerOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
        return;
    }

    options.UseSqlite(
        sqliteConnection,
        sqliteOptions => sqliteOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
});

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "MhkSurginova.Auth";
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Login";
    options.Events = new CookieAuthenticationEvents
    {
        OnRedirectToLogin = context =>
        {
            var returnUrl = Uri.EscapeDataString($"{context.Request.Path}{context.Request.QueryString}");
            var destination = $"/Account/Login?returnUrl={returnUrl}";

            context.Response.Redirect(destination);
            return Task.CompletedTask;
        },
        OnRedirectToAccessDenied = context =>
        {
            var returnUrl = Uri.EscapeDataString($"{context.Request.Path}{context.Request.QueryString}");
            var destination = $"/Account/Login?returnUrl={returnUrl}";

            context.Response.Redirect(destination);
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddScoped<INavigationService, NavigationService>();
builder.Services.AddSingleton<IFaqChatService, FaqChatService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IPaymentSettingsService, PaymentSettingsService>();
builder.Services.AddScoped<ISeoService, SeoService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IOperationsService, OperationsService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<ISiteValidationOrchestrator, SiteValidationOrchestrator>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<AppDbContext>();

    if (dbContext.Database.IsSqlServer())
    {
        await dbContext.Database.MigrateAsync();
    }
    else
    {
        await dbContext.Database.EnsureCreatedAsync();
        await EnsureSqliteProductOptionalColumnsAsync(dbContext);
        await EnsureSqliteOrderOptionalColumnsAsync(dbContext);
        await EnsureSqliteHeroAppIconsTableAsync(dbContext);
    }

    await SeedData.EnsureSeededAsync(dbContext);
    await IdentitySeedData.EnsureSeededAsync(services);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseSession();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "admin/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("MhkSurginova.Startup");
    var report = await services.GetRequiredService<ISiteValidationOrchestrator>().BuildReportAsync();
    if (report.AllPassed)
    {
        logger.LogInformation("Site validation completed successfully with {Count} agent reports.", report.Reports.Count);
    }
    else
    {
        foreach (var failedReport in report.Reports.Where(currentReport => !currentReport.Passed))
        {
            logger.LogError("Validation agent failed: {Agent} - {Summary}", failedReport.AgentName, failedReport.Summary);
            foreach (var failedCheck in failedReport.Checks.Where(check => !check.Passed))
            {
                logger.LogError("Validation check failed: {Title} - {Detail}", failedCheck.Title, failedCheck.Detail);
            }
        }

        if (throwOnValidationFailure)
        {
            throw new InvalidOperationException("Startup validation failed. Review the logged validation agent output.");
        }
    }
}

await app.RunAsync();

static async Task EnsureSqliteProductOptionalColumnsAsync(AppDbContext dbContext)
{
    await AddNullableSqliteColumnAsync(dbContext, "Products", "VideoUrl");
    await AddNullableSqliteColumnAsync(dbContext, "Products", "ExternalLink");
}

static async Task EnsureSqliteOrderOptionalColumnsAsync(AppDbContext dbContext)
{
    await AddNullableSqliteColumnAsync(dbContext, "Orders", "TaxId", "TEXT NOT NULL DEFAULT ''");
}

static async Task EnsureSqliteHeroAppIconsTableAsync(AppDbContext dbContext)
{
    if (await SqliteTableExistsAsync(dbContext, "HeroAppIcons"))
    {
        return;
    }

    await dbContext.Database.ExecuteSqlRawAsync("""
        CREATE TABLE "HeroAppIcons" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_HeroAppIcons" PRIMARY KEY AUTOINCREMENT,
            "Name" TEXT NOT NULL,
            "PlatformKey" TEXT NOT NULL,
            "IconUrl" TEXT NOT NULL,
            "LinkUrl" TEXT NOT NULL,
            "AccentColor" TEXT NOT NULL,
            "DisplayOrder" INTEGER NOT NULL,
            "IsActive" INTEGER NOT NULL
        );
        """);

    await dbContext.Database.ExecuteSqlRawAsync("""
        CREATE UNIQUE INDEX "IX_HeroAppIcons_PlatformKey" ON "HeroAppIcons" ("PlatformKey");
        """);

    await dbContext.Database.ExecuteSqlRawAsync("""
        CREATE INDEX "IX_HeroAppIcons_DisplayOrder" ON "HeroAppIcons" ("DisplayOrder");
        """);
}

static async Task AddNullableSqliteColumnAsync(
    AppDbContext dbContext,
    string tableName,
    string columnName,
    string columnDefinition = "TEXT NULL")
{
    if (await SqliteColumnExistsAsync(dbContext, tableName, columnName))
    {
        return;
    }

    try
    {
        var escapedTableName = tableName.Replace("\"", "\"\"");
        var escapedColumnName = columnName.Replace("\"", "\"\"");
        var sql = $"""ALTER TABLE "{escapedTableName}" ADD COLUMN "{escapedColumnName}" {columnDefinition};""";
        await dbContext.Database.ExecuteSqlRawAsync(sql);
    }
    catch (SqliteException exception) when (
        exception.SqliteErrorCode == 1 &&
        exception.Message.Contains("duplicate column name", StringComparison.OrdinalIgnoreCase))
    {
    }
}

static async Task<bool> SqliteColumnExistsAsync(AppDbContext dbContext, string tableName, string columnName)
{
    var connection = dbContext.Database.GetDbConnection();
    var shouldClose = connection.State != System.Data.ConnectionState.Open;
    if (shouldClose)
    {
        await connection.OpenAsync();
    }

    try
    {
        using var command = connection.CreateCommand();
        var escapedTableName = tableName.Replace("\"", "\"\"");
        command.CommandText = $"PRAGMA table_info(\"{escapedTableName}\");";

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
    finally
    {
        if (shouldClose)
        {
            await connection.CloseAsync();
        }
    }
}

static async Task<bool> SqliteTableExistsAsync(AppDbContext dbContext, string tableName)
{
    var connection = dbContext.Database.GetDbConnection();
    var shouldClose = connection.State != System.Data.ConnectionState.Open;
    if (shouldClose)
    {
        await connection.OpenAsync();
    }

    try
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(1)
            FROM sqlite_master
            WHERE type = 'table' AND name = $tableName;
            """;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "$tableName";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);

        return Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
    }
    finally
    {
        if (shouldClose)
        {
            await connection.CloseAsync();
        }
    }
}

public partial class Program;
