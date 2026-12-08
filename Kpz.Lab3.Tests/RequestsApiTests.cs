using System.Net;
using System.Net.Http.Json;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Data.Entities;
using Kpz.Lab3.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace Kpz.Lab3.Tests;

[Collection(ApiCollection.Name)]
public sealed class RequestsApiTests(ApiFactory factory)
{
    private HttpClient Dispatcher => factory.CreateClientFor(ApiFactory.Dispatcher);

    [Fact]
    public async Task CreateRequest_WithAddressOfAnotherClient_Returns422()
    {
        var (client, _) = await TestData.CreateClientWithAddressAsync(Dispatcher);
        var (_, foreignAddress) = await TestData.CreateClientWithAddressAsync(Dispatcher);

        var response = await Dispatcher.PostAsJsonAsync("/api/v1/requests",
            new CreateRequestDto(client.Id, foreignAddress.Id, null, "Не працює розетка",
                TestData.UniqueFutureDate(), new(10, 0), new(12, 0)), TestData.Json);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task CreateRequest_WithInvalidSlot_Returns400()
    {
        var (client, address) = await TestData.CreateClientWithAddressAsync(Dispatcher);

        var response = await Dispatcher.PostAsJsonAsync("/api/v1/requests",
            new CreateRequestDto(client.Id, address.Id, null, "Тече кран на кухні", new DateOnly(2020, 1, 1), new(12, 0), new(10, 0)),
            TestData.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("SlotEnd", problem.Errors.Keys);
        Assert.Contains("ScheduledDate", problem.Errors.Keys);
    }

    [Fact]
    public async Task AssignTechnician_WithOverlappingSlot_Returns409_AndRepeatedAssignIsIdempotent()
    {
        var date = TestData.UniqueFutureDate();
        await TestData.CreateRequestAsync(Dispatcher, 3, date, new(10, 0), new(12, 0));
        var second = await TestData.CreateRequestAsync(Dispatcher, null, date, new(11, 0), new(13, 0));

        var busy = await Dispatcher.PutAsJsonAsync($"/api/v1/requests/{second.Id}/technician", new AssignTechnicianDto(3), TestData.Json);
        var first = await Dispatcher.PutAsJsonAsync($"/api/v1/requests/{second.Id}/technician", new AssignTechnicianDto(4), TestData.Json);
        var repeat = await Dispatcher.PutAsJsonAsync($"/api/v1/requests/{second.Id}/technician", new AssignTechnicianDto(4), TestData.Json);

        Assert.Equal(HttpStatusCode.Conflict, busy.StatusCode);
        Assert.Equal("Майстер зайнятий", (await busy.ReadAsync<ProblemDetails>()).Title);
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeat.StatusCode);
    }

    [Fact]
    public async Task Technician_SeesOnlyOwnRequests_AndGets403ForForeignRequest()
    {
        var request = await TestData.CreateRequestAsync(Dispatcher, 1, TestData.UniqueFutureDate(), new(9, 0), new(10, 0));
        var tech1 = factory.CreateClientFor(ApiFactory.Tech1);
        var tech2 = factory.CreateClientFor(ApiFactory.Tech2);

        Assert.Equal(HttpStatusCode.OK, (await tech1.GetAsync($"/api/v1/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await tech2.GetAsync($"/api/v1/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await tech2.GetAsync("/api/v1/requests/999999")).StatusCode);

        var page = await tech2.GetFromJsonAsync<PagedResult<RequestListItemDto>>("/api/v1/requests?pageSize=100", TestData.Json);
        Assert.All(page!.Items, r => Assert.Equal("Ігор Мельник", r.TechnicianName));
    }

    [Fact]
    public async Task FullLifecycle_RecordsWorkAndMaterials_AndCalculatesTotal()
    {
        var request = await TestData.CreateRequestAsync(Dispatcher, 1, TestData.UniqueFutureDate(), new(14, 0), new(16, 0));
        var tech = factory.CreateClientFor(ApiFactory.Tech1);
        var url = $"/api/v1/requests/{request.Id}";

        // До початку робіт фіксувати роботи не можна; майстер не може скасувати заявку.
        Assert.Equal(HttpStatusCode.Conflict,
            (await tech.PostAsJsonAsync($"{url}/work-items", new CreateWorkItemDto("Заміна змішувача", 450), TestData.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await tech.PutAsJsonAsync($"{url}/status", new ChangeStatusDto(RequestStatus.Cancelled), TestData.Json)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent,
            (await tech.PutAsJsonAsync($"{url}/status", new ChangeStatusDto(RequestStatus.InProgress), TestData.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await tech.PutAsJsonAsync($"{url}/status", new ChangeStatusDto(RequestStatus.Completed), TestData.Json)).StatusCode);

        // Диспетчер бачить заявку, але роботи вносить лише призначений майстер.
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Dispatcher.PostAsJsonAsync($"{url}/work-items", new CreateWorkItemDto("Заміна змішувача", 450), TestData.Json)).StatusCode);
        var work = await tech.PostAsJsonAsync($"{url}/work-items", new CreateWorkItemDto("Заміна змішувача", 450), TestData.Json);
        Assert.Equal(HttpStatusCode.Created, work.StatusCode);

        var stockBefore = (await tech.GetFromJsonAsync<MaterialDto>("/api/v1/materials/6", TestData.Json))!.StockQuantity;
        Assert.Equal(HttpStatusCode.NoContent,
            (await tech.PutAsJsonAsync($"{url}/materials/6", new SetMaterialQuantityDto(2), TestData.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await tech.PutAsJsonAsync($"{url}/materials/6", new SetMaterialQuantityDto(2), TestData.Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await tech.PutAsJsonAsync($"{url}/materials/6", new SetMaterialQuantityDto(10_000), TestData.Json)).StatusCode);
        var stockAfter = (await tech.GetFromJsonAsync<MaterialDto>("/api/v1/materials/6", TestData.Json))!.StockQuantity;
        Assert.Equal(stockBefore - 2, stockAfter); // повторний PUT не списав удруге

        Assert.Equal(HttpStatusCode.NoContent,
            (await tech.PutAsJsonAsync($"{url}/status", new ChangeStatusDto(RequestStatus.Completed), TestData.Json)).StatusCode);
        var closed = await tech.GetFromJsonAsync<RequestDto>(url, TestData.Json);
        Assert.Equal(RequestStatus.Completed, closed!.Status);
        Assert.Equal(450m + 2 * 120m, closed.TotalAmount);

        Assert.Equal(HttpStatusCode.Conflict, (await Dispatcher.DeleteAsync(url)).StatusCode);
    }

    [Fact]
    public async Task InvalidStatusTransition_Returns409()
    {
        var request = await TestData.CreateRequestAsync(Dispatcher, null, TestData.UniqueFutureDate(), new(8, 0), new(9, 0));

        var response = await Dispatcher.PutAsJsonAsync($"/api/v1/requests/{request.Id}/status",
            new ChangeStatusDto(RequestStatus.Completed), TestData.Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteNewRequest_Returns204_ThenRepeatedDeleteReturns404()
    {
        var request = await TestData.CreateRequestAsync(Dispatcher, null, TestData.UniqueFutureDate(), new(8, 0), new(9, 0));

        Assert.Equal(HttpStatusCode.NoContent, (await Dispatcher.DeleteAsync($"/api/v1/requests/{request.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Dispatcher.DeleteAsync($"/api/v1/requests/{request.Id}")).StatusCode);
    }

    [Fact]
    public async Task GetRequests_FiltersAndPaginates()
    {
        var page = await Dispatcher.GetFromJsonAsync<PagedResult<RequestListItemDto>>(
            "/api/v1/requests?status=Completed&page=1&pageSize=5&sortBy=totalAmount&sortDir=desc", TestData.Json);

        Assert.True(page!.TotalCount >= ApiFactory.SeededRequests / 2);
        Assert.Equal(5, page.Items.Count);
        Assert.All(page.Items, r => Assert.Equal(RequestStatus.Completed, r.Status));
        Assert.Equal(page.Items.OrderByDescending(r => r.TotalAmount).Select(r => r.Id), page.Items.Select(r => r.Id));
    }

    [Fact]
    public async Task TechnicianSchedule_OnlyOwnerOrDispatcher()
    {
        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClientFor(ApiFactory.Tech1).GetAsync("/api/v1/technicians/1/schedule")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await factory.CreateClientFor(ApiFactory.Tech1).GetAsync("/api/v1/technicians/2/schedule")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Dispatcher.GetAsync("/api/v1/technicians/2/schedule")).StatusCode);
    }
}
