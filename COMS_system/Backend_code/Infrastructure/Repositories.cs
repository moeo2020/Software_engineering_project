using Microsoft.EntityFrameworkCore;
using Coms.Core;
using Coms.Data;
using Coms.Models;

namespace Coms.Infrastructure;

public class ActivityLogRepository : IActivityLogRepository
{
    private readonly ComsDbContext _context;
    public ActivityLogRepository(ComsDbContext context) { _context = context; }

    public async Task LogAsync(int userId, string action, string type, int entityId, string details)
    {
        _context.ActivityLogs.Add(new ActivityLog { UserId = userId, Action = action, EntityType = type, EntityId = entityId, Details = details, Timestamp = DateTime.Now, IpAddress = "127.0.0.1" });
        await _context.SaveChangesAsync();
    }
    public async Task<List<ActivityLog>> GetRecentLogsAsync() => await _context.ActivityLogs.Include(l => l.User).OrderByDescending(l => l.Timestamp).Take(50).ToListAsync();
}

public class CustomerRepository : ICustomerRepository
{
    private readonly ComsDbContext _context;
    public CustomerRepository(ComsDbContext context) { _context = context; }
    public async Task<Customer?> GetByIdAsync(int id) => await _context.Customers.FindAsync(id);
    public async Task AddAsync(Customer entity) { _context.Customers.Add(entity); await _context.SaveChangesAsync(); }
    public async Task UpdateAsync(Customer entity) { _context.Customers.Update(entity); await _context.SaveChangesAsync(); }
    public async Task<List<Customer>> GetAllActiveAsync() => await _context.Customers.Where(c => c.Status != "Deleted").OrderByDescending(c => c.CreatedDate).ToListAsync();
    public async Task<bool> EmailExistsAsync(string email) => await _context.Customers.AnyAsync(c => c.Email == email);
    public async Task<int> CountActiveAsync() => await _context.Customers.CountAsync(c => c.Status == "Active");
}

public class OrderRepository : IOrderRepository
{
    private readonly ComsDbContext _context;
    public OrderRepository(ComsDbContext context) { _context = context; }
    public async Task<Order?> GetByIdAsync(int id) => await _context.Orders.FindAsync(id);
    public async Task AddAsync(Order entity) { _context.Orders.Add(entity); await _context.SaveChangesAsync(); }
    public async Task UpdateAsync(Order entity) { _context.Orders.Update(entity); await _context.SaveChangesAsync(); }
    public async Task<List<Order>> GetAllWithDetailsAsync() => await _context.Orders.Include(o => o.Customer).Include(o => o.Items).OrderByDescending(o => o.OrderDate).ToListAsync();
    public async Task<int> CountAsync() => await _context.Orders.CountAsync();
    public async Task<decimal> SumRevenueAsync() => await _context.Orders.Where(o => o.Status != "Cancelled").SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
}

public class UserRepository : IUserRepository
{
    private readonly ComsDbContext _context;
    public UserRepository(ComsDbContext context) { _context = context; }
    public async Task<AppUser?> GetByIdAsync(int id) => await _context.AppUsers.FindAsync(id);
    public async Task<AppUser?> GetByUsernameAsync(string username) => await _context.AppUsers.FirstOrDefaultAsync(u => u.Username == username);
    public async Task AddAsync(AppUser entity) { _context.AppUsers.Add(entity); await _context.SaveChangesAsync(); }
    public async Task UpdateAsync(AppUser entity) { _context.AppUsers.Update(entity); await _context.SaveChangesAsync(); }
    public async Task<List<AppUser>> GetAllUsersForAdmin() => await _context.AppUsers.ToListAsync();
}