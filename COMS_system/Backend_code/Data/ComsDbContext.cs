using Microsoft.EntityFrameworkCore;
using Coms.Models;
using System.Security.Cryptography;
using System.Text;

namespace Coms.Data;

public class ComsDbContext : DbContext
{
    public ComsDbContext(DbContextOptions<ComsDbContext> options) : base(options) { }
    
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
}

public static class Utils
{
    public static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(bytes);
    }
}

public static class SeedData
{
    public static async Task Initialize(ComsDbContext context)
    {
        if (!await context.AppUsers.AnyAsync())
        {
            context.AppUsers.Add(new AppUser
            {
                Username = "admin",
                PasswordHash = Utils.HashPassword("123"),
                Role = "Admin",
                FullName = "System Admin",
                Status = "Active",
                CreatedDate = DateTime.Now
            });
            await context.SaveChangesAsync();
        }
    }
}