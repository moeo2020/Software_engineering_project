using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Coms.Data;
using Coms.Core;
using Coms.Infrastructure;
using Coms.Services;
using Coms.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ComsDbContext>(options =>
    options.UseSqlite("Data Source=coms.db"));

builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

builder.Services.AddScoped<IActivityLogRepository, ActivityLogRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IReportService, ReportService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", b => b.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ComsDbContext>();
    await context.Database.EnsureCreatedAsync();
    await SeedData.Initialize(context);
}

app.UseCors("AllowAll");
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapEndpoints();

app.Run("http://localhost:5063");