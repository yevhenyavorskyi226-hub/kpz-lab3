using System.Text.Json.Serialization;
using Kpz.Lab3.Api.Auth;
using Kpz.Lab3.Api.Data;
using Kpz.Lab3.Api.Errors;
using Kpz.Lab3.Api.OpenApi;
using Kpz.Lab3.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- База даних ----------
var connectionString = builder.Configuration.GetConnectionString("KpzDb")
    ?? throw new InvalidOperationException("Connection string KpzDb is missing.");
var seedRequestCount = builder.Configuration.GetValue("Seed:RequestCount", 0);

// DbContext — scoped: один контекст (і одна одиниця роботи) на HTTP-запит.
builder.Services.AddDbContext<KpzDbContext>(options => options
    .UseSqlServer(connectionString)
    .UseAsyncSeeding((context, _, ct) => seedRequestCount > 0
        ? SeedData.SeedAsync(context, seedRequestCount, ct)
        : Task.CompletedTask));

// ---------- Сервісний шар ----------
// Scoped, бо сервіси залежать від scoped DbContext і не мають власного стану між запитами.
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<ITechnicianService, TechnicianService>();
builder.Services.AddScoped<IMaterialService, MaterialService>();
builder.Services.AddScoped<IRequestService, RequestService>();

// ---------- Автентифікація (Keycloak, OpenID Connect) ----------
var oidc = builder.Configuration.GetSection(OidcOptions.Section).Get<OidcOptions>()
    ?? throw new InvalidOperationException("Section Oidc is missing.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Ключі підпису й issuer API бере з /.well-known/openid-configuration realm-у.
        options.Authority = oidc.Authority;
        options.Audience = oidc.Audience;
        options.RequireHttpsMetadata = oidc.RequireHttpsMetadata;
        // Залишаємо назви claim-ів як у JWT (sub, roles), без перейменування на довгі URI .NET.
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = KeycloakClaims.UserName;
        options.TokenValidationParameters.RoleClaimType = KeycloakClaims.Roles;
    });

// ---------- Авторизація: політики та ресурсні вимоги ----------
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Staff, p => p.RequireRole(Roles.Admin, Roles.Dispatcher, Roles.Technician))
    .AddPolicy(Policies.Dispatch, p => p.RequireRole(Roles.Admin, Roles.Dispatcher))
    .AddPolicy(Policies.AdminOnly, p => p.RequireRole(Roles.Admin))
    .AddPolicy(Policies.ViewRequest, p => p.AddRequirements(new AssignedTechnicianRequirement(AllowDispatcher: true)))
    .AddPolicy(Policies.RecordWork, p => p.AddRequirements(new AssignedTechnicianRequirement(AllowDispatcher: false)));

// Singleton: обробник не має стану й не залежить від scoped-сервісів.
builder.Services.AddSingleton<IAuthorizationHandler, AssignedTechnicianHandler>();

// ---------- MVC, помилки, документація ----------
builder.Services.AddRouting(o => o.LowercaseUrls = true);
builder.Services.AddControllers(o => o.Filters.Add<ProblemDetailsContentTypeFilter>(order: 1000))
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Генератор OpenAPI бере схеми з HttpJsonOptions, тому конвертер потрібен і тут — інакше enum-и описано як integer.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
// Обробник винятків реєструється як singleton (так працює AddExceptionHandler).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddOpenApi(options => options.AddKeycloakSecurity(oidc));

var app = builder.Build();

app.UseExceptionHandler();
// Порожні відповіді 401/403/404/405 отримують тіло ProblemDetails.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        await scope.ServiceProvider.GetRequiredService<KpzDbContext>().Database.MigrateAsync();
    }

    app.MapOpenApi();                       // /openapi/v1.json
    app.MapScalarApiReference(options => options   // /scalar
        .WithTitle("Field Service CRM API")
        .AddPreferredSecuritySchemes(OAuthSecurityTransformers.SchemeName)
        .AddAuthorizationCodeFlow(OAuthSecurityTransformers.SchemeName, flow =>
        {
            flow.ClientId = oidc.DocsClientId;
            flow.Pkce = Pkce.Sha256;
            flow.SelectedScopes = ["openid"];
        }));
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

/// <summary>Потрібен WebApplicationFactory в інтеграційних тестах.</summary>
public partial class Program;
