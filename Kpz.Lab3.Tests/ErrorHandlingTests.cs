using System.Net;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Services;
using Kpz.Lab3.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Kpz.Lab3.Tests;

/// <summary>Глобальний обробник: у Production деталі винятку не потрапляють у відповідь.</summary>
[Collection(ApiCollection.Name)]
public sealed class ErrorHandlingTests(ApiFactory factory)
{
    private const string Secret = "SELECT * FROM Materials -- внутрішня деталь";

    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", true)]
    public async Task UnhandledException_Returns500ProblemDetails_WithDetailOnlyInDevelopment(string environment, bool detailVisible)
    {
        var http = ApiFactory.WithUser(factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment(environment);
            b.ConfigureTestServices(s => s.AddScoped<IMaterialService, FailingMaterialService>());
        }).CreateClient(), ApiFactory.Admin);

        var response = await http.GetAsync("/api/v1/materials");
        var body = await response.Content.ReadAsStringAsync();
        var problem = await response.ReadAsync<ProblemDetails>();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("Внутрішня помилка сервера", problem.Title);
        Assert.Equal(detailVisible, body.Contains("внутрішня деталь"));
        Assert.DoesNotContain("FailingMaterialService", body); // стек викликів не передається
    }

    private sealed class FailingMaterialService : IMaterialService
    {
        public Task<PagedResult<MaterialDto>> GetPageAsync(MaterialQuery query, CancellationToken ct) => throw new InvalidOperationException(Secret);
        public Task<MaterialDto?> GetByIdAsync(int id, CancellationToken ct) => throw new InvalidOperationException(Secret);
        public Task<MaterialDto> CreateAsync(CreateMaterialDto dto, CancellationToken ct) => throw new InvalidOperationException(Secret);
        public Task<bool> UpdateAsync(int id, UpdateMaterialDto dto, CancellationToken ct) => throw new InvalidOperationException(Secret);
        public Task<bool> DeleteAsync(int id, CancellationToken ct) => throw new InvalidOperationException(Secret);
    }
}
