using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayrollWeb.Data;
using PayrollWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// Render gives the port in the PORT environment variable
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Database: PostgreSQL on Render (DATABASE_URL), SQLite file locally
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
builder.Services.AddDbContext<PayrollDbContext>(opt =>
{
    if (!string.IsNullOrWhiteSpace(databaseUrl))
        opt.UseNpgsql(ConvertPostgresUrl(databaseUrl));
    else
        opt.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=payroll.db");
});
builder.Services.AddScoped<PayrollService>();
builder.Services.AddScoped<PayrollRunService>();
builder.Services.AddScoped<AuditService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

// Render terminates HTTPS in front of the app
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/healthz", () => "ok");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

// Create tables on first start and ensure initial admin account exists
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PayrollDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db, app.Configuration);
}

app.Run();

static string ConvertPostgresUrl(string url)
{
    var cleaned = url.Trim().Trim('\'', '"').Trim();
    if (cleaned.StartsWith("psql ", StringComparison.OrdinalIgnoreCase))
        cleaned = cleaned[5..].Trim().Trim('\'', '"').Trim();
    if (cleaned.StartsWith("jdbc:", StringComparison.OrdinalIgnoreCase))
        cleaned = cleaned[5..];

    if (!cleaned.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !cleaned.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        // Handle a schemeless URL like user:pass@host:5432/db
        if (!cleaned.Contains('=') && !cleaned.Contains("://") && cleaned.Contains('@') && cleaned.Contains('/'))
        {
            cleaned = "postgresql://" + cleaned;
        }
        else
        {
            if (!cleaned.Contains('='))
            {
                var schemeIdx = cleaned.IndexOf("://", StringComparison.Ordinal);
                var shape = schemeIdx > 0
                    ? $"scheme='{cleaned[..Math.Min(schemeIdx, 20)]}'"
                    : $"no '://', len={cleaned.Length}, hasAt={cleaned.Contains('@')}, hasSlash={cleaned.Contains('/')}, startsWithDpg={cleaned.StartsWith("dpg-", StringComparison.OrdinalIgnoreCase)}";
                throw new InvalidOperationException(
                    $"DATABASE_URL is not a valid PostgreSQL URL ({shape}). On Render, deploy using 'New > Blueprint' (render.yaml) or set DATABASE_URL to the Postgres 'Internal Database URL' (postgresql://user:pass@host/db).");
            }
            return cleaned; // already a normal key=value connection string
        }
    }

    var uri = new Uri(cleaned);
    var userInfo = uri.UserInfo.Split(':', 2);
    var b = new Npgsql.NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "",
        Database = uri.AbsolutePath.TrimStart('/'),
        SslMode = Npgsql.SslMode.Prefer
    };

    if (!string.IsNullOrEmpty(uri.Query))
    {
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            if (kv.Length == 2 &&
                kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<Npgsql.SslMode>(kv[1].Replace("-", ""), true, out var sslMode))
            {
                b.SslMode = sslMode;
            }
        }
    }

    return b.ConnectionString;
}
