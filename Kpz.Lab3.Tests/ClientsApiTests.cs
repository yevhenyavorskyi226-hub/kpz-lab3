using System.Net;
using System.Net.Http.Json;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Kpz.Lab3.Tests;

[Collection(ApiCollection.Name)]
public sealed class ClientsApiTests(ApiFactory factory)
{
    [Fact]
    public async Task GetClients_WithoutToken_Returns401ProblemDetails()
    {
        var response = await factory.CreateClientFor(null).GetAsync("/api/v1/clients");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetClients_AsTechnician_Returns403()
    {
        var response = await factory.CreateClientFor(ApiFactory.Tech1).GetAsync("/api/v1/clients");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateClient_WithInvalidModel_Returns400WithFieldErrors()
    {
        var http = factory.CreateClientFor(ApiFactory.Dispatcher);

        var response = await http.PostAsJsonAsync("/api/v1/clients",
            new { fullName = "A", phone = "0501234567", email = "not-an-email" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("FullName", problem.Errors.Keys);
        Assert.Contains("Phone", problem.Errors.Keys);
        Assert.Contains("Email", problem.Errors.Keys);
    }

    [Fact]
    public async Task CreateClient_Returns201WithLocation_AndDuplicatePhoneReturns409()
    {
        var http = factory.CreateClientFor(ApiFactory.Dispatcher);
        var dto = new CreateClientDto("Марта Коваль", TestData.UniquePhone(), "marta@example.com");

        var created = await http.PostAsJsonAsync("/api/v1/clients", dto, TestData.Json);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var client = await created.ReadAsync<ClientDto>();
        Assert.Equal($"/api/v1/clients/{client.Id}", created.Headers.Location?.AbsolutePath);

        var fetched = await http.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);

        var duplicate = await http.PostAsJsonAsync("/api/v1/clients", dto with { FullName = "Інша Людина" }, TestData.Json);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await duplicate.ReadAsync<ProblemDetails>();
        Assert.Equal(409, problem.Status);
        Assert.Equal("Такий клієнт уже існує", problem.Title);
    }

    [Fact]
    public async Task UpdateClient_IsIdempotent_AndMissingClientReturns404()
    {
        var http = factory.CreateClientFor(ApiFactory.Dispatcher);
        var (client, _) = await TestData.CreateClientWithAddressAsync(http);
        var update = new UpdateClientDto("Нове Ім'я", client.Phone, null);

        var first = await http.PutAsJsonAsync($"/api/v1/clients/{client.Id}", update, TestData.Json);
        var second = await http.PutAsJsonAsync($"/api/v1/clients/{client.Id}", update, TestData.Json);
        var missing = await http.PutAsJsonAsync("/api/v1/clients/999999", update, TestData.Json);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Нове Ім'я", (await http.GetFromJsonAsync<ClientDto>($"/api/v1/clients/{client.Id}", TestData.Json))!.FullName);
    }

    [Fact]
    public async Task DeleteClient_RequiresAdmin_AndIsIdempotent()
    {
        var dispatcher = factory.CreateClientFor(ApiFactory.Dispatcher);
        var admin = factory.CreateClientFor(ApiFactory.Admin);
        var (client, _) = await TestData.CreateClientWithAddressAsync(dispatcher);

        Assert.Equal(HttpStatusCode.Forbidden, (await dispatcher.DeleteAsync($"/api/v1/clients/{client.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/v1/clients/{client.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/v1/clients/{client.Id}")).StatusCode);
    }

    [Fact]
    public async Task DeleteClient_WithRequests_Returns409()
    {
        var dispatcher = factory.CreateClientFor(ApiFactory.Dispatcher);
        var request = await TestData.CreateRequestAsync(dispatcher, null, TestData.UniqueFutureDate(), new(9, 0), new(10, 0));

        var response = await factory.CreateClientFor(ApiFactory.Admin).DeleteAsync($"/api/v1/clients/{request.ClientId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task GetClients_ReturnsPageMetadata_AndRejectsUnknownSortField()
    {
        var http = factory.CreateClientFor(ApiFactory.Dispatcher);

        var page = await http.GetFromJsonAsync<PagedResult<ClientListItemDto>>(
            "/api/v1/clients?page=1&pageSize=3&sortBy=fullName&sortDir=desc", TestData.Json);
        var badSort = await http.GetAsync("/api/v1/clients?sortBy=password");
        var badSize = await http.GetAsync("/api/v1/clients?pageSize=1000");

        Assert.Equal(3, page!.Items.Count);
        Assert.Equal(3, page.PageSize);
        Assert.True(page.TotalCount >= 8);
        Assert.Equal((page.TotalCount + 2) / 3, page.TotalPages);
        Assert.Equal(page.Items.OrderByDescending(c => c.FullName, StringComparer.Ordinal).Select(c => c.FullName),
            page.Items.Select(c => c.FullName));
        Assert.Equal(HttpStatusCode.BadRequest, badSort.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badSize.StatusCode);
    }
}
