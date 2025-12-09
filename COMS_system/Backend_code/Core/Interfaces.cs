using Coms.Models;

namespace Coms.Core;

// Repositories
public interface IRepository<T> { Task<T?> GetByIdAsync(int id); Task AddAsync(T entity); Task UpdateAsync(T entity); }

public interface IActivityLogRepository 
{ 
    Task LogAsync(int userId, string action, string type, int entityId, string details); 
    Task<List<ActivityLog>> GetRecentLogsAsync(); 
}

public interface ICustomerRepository : IRepository<Customer> 
{ 
    Task<List<Customer>> GetAllActiveAsync(); 
    Task<bool> EmailExistsAsync(string email); 
    Task<int> CountActiveAsync(); 
}

public interface IOrderRepository : IRepository<Order> 
{ 
    Task<List<Order>> GetAllWithDetailsAsync(); 
    Task<int> CountAsync(); 
    Task<decimal> SumRevenueAsync(); 
}

public interface IUserRepository : IRepository<AppUser> 
{ 
    Task<AppUser?> GetByUsernameAsync(string username); 
}

// Services
public interface IAuthService { Task<ServiceResult> LoginAsync(string username, string password); }

public interface ICustomerService 
{ 
    Task<List<Customer>> GetAllCustomersAsync(); 
    Task<Customer> CreateCustomerAsync(CustomerDto dto, int userId); 
    Task UpdateCustomerAsync(int id, CustomerDto dto, int userId); 
    Task SoftDeleteCustomerAsync(int id, int userId); 
    Task<int> GetActiveCountAsync(); 
}

public interface IOrderService 
{ 
    Task<List<Order>> GetAllOrdersAsync(); 
    Task<Order> CreateOrderAsync(CreateOrderDto dto); 
    Task UpdateOrderStatusAsync(int orderId, string newStatus, int userId); 
    Task<int> GetTotalCountAsync(); 
    Task<decimal> GetTotalRevenueAsync(); 
}

public interface IUserService 
{ 
    Task<List<AppUser>> GetAllUsersAsync(int adminId); 
    Task<AppUser> CreateUserAsync(AppUser user, int adminId); 
    Task UpdateUserStatusAsync(int userId, string status, int adminId); 
}

public interface IReportService { Task<object> GetSalesReportAsync(DateTime start, DateTime end); }