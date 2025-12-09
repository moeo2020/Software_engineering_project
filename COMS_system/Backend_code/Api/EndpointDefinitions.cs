using Coms.Models;
using Coms.Core;

namespace Coms.Api;

public static class EndpointDefinitions
{
    public static void MapEndpoints(this WebApplication app)
    {
        app.MapPost("/api/login", async (LoginDto loginDto, IAuthService authService) =>
        {
            var result = await authService.LoginAsync(loginDto.Username, loginDto.Password);
            return result.Success ? Results.Ok(result.Data) : Results.BadRequest(result.Message);
        });

        app.MapGet("/api/users", async (int adminId, IUserService service) =>
        {
            try { return Results.Ok(await service.GetAllUsersAsync(adminId)); }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
        });

        app.MapPost("/api/users", async (AppUser newUser, int adminId, IUserService service) =>
        {
            try
            {
                var user = await service.CreateUserAsync(newUser, adminId);
                return Results.Created($"/api/users/{user.UserId}", user);
            }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
        });

        app.MapPut("/api/users/{id}/status", async (int id, string status, int adminId, IUserService service) =>
        {
            try
            {
                await service.UpdateUserStatusAsync(id, status, adminId);
                return Results.Ok();
            }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
        });

        app.MapGet("/api/customers", async (ICustomerService service) =>
            await service.GetAllCustomersAsync());

        app.MapPost("/api/customers", async (CustomerDto dto, int userId, ICustomerService service) =>
        {
            try
            {
                var customer = await service.CreateCustomerAsync(dto, userId);
                return Results.Created($"/api/customers/{customer.CustomerId}", customer);
            }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
        });

        app.MapPut("/api/customers/{id}", async (int id, CustomerDto dto, int userId, ICustomerService service) =>
        {
            try
            {
                await service.UpdateCustomerAsync(id, dto, userId);
                return Results.Ok();
            }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
        });

        app.MapDelete("/api/customers/{id}", async (int id, int userId, ICustomerService service) =>
        {
            try
            {
                await service.SoftDeleteCustomerAsync(id, userId);
                return Results.Ok();
            }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
        });

        app.MapGet("/api/orders", async (IOrderService service) => await service.GetAllOrdersAsync());

        app.MapPost("/api/orders", async (CreateOrderDto dto, IOrderService service) =>
        {
            try
            {
                var order = await service.CreateOrderAsync(dto);
                return Results.Created($"/api/orders/{order.OrderId}", order);
            }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
        });

        app.MapPut("/api/orders/{id}/status", async (int id, string status, int userId, IOrderService service) =>
        {
            try
            {
                await service.UpdateOrderStatusAsync(id, status, userId);
                return Results.Ok();
            }
            catch (Exception ex) { return Results.BadRequest(ex.Message); }
        });

        app.MapGet("/api/logs", async (IActivityLogRepository repo) =>
            await repo.GetRecentLogsAsync());

        app.MapGet("/api/stats", async (IOrderService orderService, ICustomerService custService) =>
        {
            return Results.Ok(new
            {
                CustomerCount = await custService.GetActiveCountAsync(),
                OrderCount = await orderService.GetTotalCountAsync(),
                TotalRevenue = await orderService.GetTotalRevenueAsync()
            });
        });

        app.MapGet("/api/reports/sales", async (DateTime? start, DateTime? end, IReportService service) =>
            await service.GetSalesReportAsync(start ?? DateTime.Now.AddDays(-30), end ?? DateTime.Now));
    }
}