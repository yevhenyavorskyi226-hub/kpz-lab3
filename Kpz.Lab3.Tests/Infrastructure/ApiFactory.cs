using System.Net.Http.Headers;
using Kpz.Lab3.Api.Auth;
using Kpz.Lab3.Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kpz.Lab3.Tests.Infrastructure;

/// <summary>
/// Запускає API в пам'яті з окремою БД KpzLab3Tests (той самий SQL Server, що й для
/// розробки; рядок підключення — з user secrets API або змінної KPZ_TEST_DB).
/// БД перестворюється один раз на запуск тестів і наповнюється невеликим набором даних.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const int SeededRequests = 40;

    public static readonly TestUser Admin = new("admin-test", Roles.Admin);
    public static readonly TestUser Dispatcher = new("dispatcher-test", Roles.Dispatcher);
    public static readonly TestUser Tech1 = new(ReferenceData.KeycloakUsers.Technician1, Roles.Technician);
    public static readonly TestUser Tech2 = new(ReferenceData.KeycloakUsers.Technician2, Roles.Technician);

    private static readonly string ConnectionString = BuildConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:KpzDb", ConnectionString);
        builder.UseSetting("Seed:RequestCount", SeededRequests.ToString());

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }

    public HttpClient CreateClientFor(TestUser? user) => WithUser(CreateClient(), user);

    public static HttpClient WithUser(HttpClient client, TestUser? user)
    {
        if (user is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, user.Id);
            client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, user.Role);
        }

        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    public async Task InitializeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KpzDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync(); // викликає UseAsyncSeeding
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    private static string BuildConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("KPZ_TEST_DB");
        if (!string.IsNullOrEmpty(fromEnv))
            return fromEnv;

        var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
        var cs = config.GetConnectionString("KpzDb")
            ?? throw new InvalidOperationException("Задайте ConnectionStrings:KpzDb у user secrets API або змінну KPZ_TEST_DB.");
        return new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(cs) { InitialCatalog = "KpzLab3Tests" }.ConnectionString;
    }
}

public sealed record TestUser(string Id, string Role);

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
