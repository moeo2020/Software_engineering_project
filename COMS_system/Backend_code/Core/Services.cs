using Coms.Core;
using Coms.Data;
using Coms.Models;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Coms.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IActivityLogRepository _logRepo;
    public AuthService(IUserRepository userRepo, IActivityLogRepository logRepo)
    {
        _userRepo = userRepo;
        _logRepo = logRepo;
    }

    public async Task<ServiceResult> LoginAsync(string username, string password)
    {
        var user = await _userRepo.GetByUsernameAsync(username);
        if (user == null) return new ServiceResult(false, "Invalid credentials");

        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.Now)
            return new ServiceResult(false, "Account locked. Try again later.");

        if (user.PasswordHash != Utils.HashPassword(password))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.LockoutEnd = DateTime.Now.AddMinutes(15);
                await _logRepo.LogAsync(user.UserId, "LOCKOUT", "User", user.UserId, "Account locked due to failed attempts");
            }
            await _userRepo.UpdateAsync(user);
            return new ServiceResult(false, "Invalid credentials");
        }

        if (user.Status != "Active") return new ServiceResult(false, "Account inactive");

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginDate = DateTime.Now;
        await _userRepo.UpdateAsync(user);
        await _logRepo.LogAsync(user.UserId, "LOGIN", "User", user.UserId, "User logged in");

        return new ServiceResult(true, "Success", new { user.UserId, user.Username, user.Role, user.FullName });
    }
}

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repo;
    private readonly IActivityLogRepository _logRepo;
    public CustomerService(ICustomerRepository repo, IActivityLogRepository logRepo)
    {
        _repo = repo;
        _logRepo = logRepo;
    }

    public async Task<List<Customer>> GetAllCustomersAsync() => await _repo.GetAllActiveAsync();
    public async Task<int> GetActiveCountAsync() => await _repo.CountActiveAsync();

    public async Task<Customer> CreateCustomerAsync(CustomerDto dto, int userId)
    {
        if (!Regex.IsMatch(dto.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw new Exception("Invalid Email Format");
        if (await _repo.EmailExistsAsync(dto.Email))
            throw new Exception("Email already exists");

        var customer = new Customer
        {
            Name = dto.Name,
            Email = dto.Email,
            Phone = dto.Phone,
            Address = dto.Address,
            City = dto.City,
            Country = dto.Country,
            PostalCode = dto.PostalCode,
            CreatedDate = DateTime.Now,
            Status = "Active"
        };
        await _repo.AddAsync(customer);
        await _logRepo.LogAsync(userId, "CREATE", "Customer", customer.CustomerId, $"Created customer {customer.Name}");
        return customer;
    }

    public async Task UpdateCustomerAsync(int id, CustomerDto dto, int userId)
    {
        var customer = await _repo.GetByIdAsync(id);
        if (customer == null) throw new Exception("Customer not found");

        customer.Name = dto.Name;
        customer.Email = dto.Email;
        customer.Phone = dto.Phone;
        customer.Address = dto.Address;
        customer.City = dto.City;
        customer.Country = dto.Country;
        customer.PostalCode = dto.PostalCode;

        await _repo.UpdateAsync(customer);
        await _logRepo.LogAsync(userId, "UPDATE", "Customer", id, $"Updated details for {customer.Name}");
    }

    public async Task SoftDeleteCustomerAsync(int id, int userId)
    {
        var customer = await _repo.GetByIdAsync(id);
        if (customer == null) throw new Exception("Customer not found");

        customer.Status = "Deleted";
        await _repo.UpdateAsync(customer);
        await _logRepo.LogAsync(userId, "DELETE", "Customer", id, "Soft deleted customer");
    }
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _repo;
    private readonly ICustomerRepository _custRepo;
    private readonly IActivityLogRepository _logRepo;
    public OrderService(IOrderRepository repo, ICustomerRepository custRepo, IActivityLogRepository logRepo)
    {
        _repo = repo;
        _custRepo = custRepo;
        _logRepo = logRepo;
    }

    public async Task<List<Order>> GetAllOrdersAsync() => await _repo.GetAllWithDetailsAsync();
    public async Task<int> GetTotalCountAsync() => await _repo.CountAsync();
    public async Task<decimal> GetTotalRevenueAsync() => await _repo.SumRevenueAsync();
    public async Task<Order> CreateOrderAsync(CreateOrderDto dto)
    {
        var customer = await _custRepo.GetByIdAsync(dto.CustomerId);
        if (customer == null) throw new Exception("Customer not found");

        var order = new Order
        {
            CustomerId = dto.CustomerId,
            CreatedBy = dto.UserId,
            OrderDate = DateTime.Now,
            Status = "Pending",
            OrderReference = $"ORD-{DateTime.Now:yyyyMMdd}-{new Random().Next(10000, 99999)}"
        };

        decimal total = 0;
        foreach (var itemDto in dto.Items)
        {
            if (itemDto.Quantity <= 0) throw new Exception("Quantity must be positive");
            var subtotal = itemDto.Quantity * itemDto.UnitPrice;
            total += subtotal;
            order.Items.Add(new OrderItem
            {
                ProductName = itemDto.ProductName,
                Quantity = itemDto.Quantity,
                UnitPrice = itemDto.UnitPrice,
                Subtotal = subtotal
            });
        }

        if (total < 1.0m) throw new Exception("Order must be at least $1.00");
        order.TotalAmount = total;
        await _repo.AddAsync(order);
        await _logRepo.LogAsync(dto.UserId, "CREATE", "Order", order.OrderId, $"Created Order {order.OrderReference}");
        return order;
    }

    public async Task UpdateOrderStatusAsync(int orderId, string newStatus, int userId)
    {
        var order = await _repo.GetByIdAsync(orderId);
        if (order == null) throw new Exception("Order not found");

        if (order.Status == "Completed" || order.Status == "Cancelled")
            throw new Exception("Cannot modify finalized order");

        bool isValid = (order.Status == "Pending" && (newStatus == "Processing" || newStatus == "Cancelled")) ||
                       (order.Status == "Processing" && (newStatus == "Completed" || newStatus == "Cancelled"));

        if (!isValid) throw new Exception($"Invalid transition from {order.Status} to {newStatus}");

        var oldStatus = order.Status;
        order.Status = newStatus;
        await _repo.UpdateAsync(order);
        await _logRepo.LogAsync(userId, "STATUS_CHANGE", "Order", orderId, $"Changed status from {oldStatus} to {newStatus}");
    }
}

public class UserService : IUserService
{
    private readonly IUserRepository _repo;
    private readonly IActivityLogRepository _logRepo;

    public UserService(IUserRepository repo, IActivityLogRepository logRepo)
    {
        _repo = repo;
        _logRepo = logRepo;
    }

    public async Task<List<AppUser>> GetAllUsersAsync(int adminId)
    {
        await CheckAdmin(adminId);
        return await ((UserRepository)_repo).GetAllUsersForAdmin();
    }

    public async Task<AppUser> CreateUserAsync(AppUser user, int adminId)
    {
        await CheckAdmin(adminId);

        var existing = await _repo.GetByUsernameAsync(user.Username);
        if (existing != null) throw new Exception("Username exists");

        user.PasswordHash = Utils.HashPassword(user.PasswordHash);
        user.CreatedDate = DateTime.Now;
        user.Status = "Active";

        await _repo.AddAsync(user);
        await _logRepo.LogAsync(adminId, "CREATE_USER", "User", user.UserId, $"Created user {user.Username}");
        return user;
    }

    public async Task UpdateUserStatusAsync(int userId, string status, int adminId)
    {
        await CheckAdmin(adminId);
        var user = await _repo.GetByIdAsync(userId);
        if (user == null) throw new Exception("User not found");

        user.Status = status;
        await _repo.UpdateAsync(user);
        await _logRepo.LogAsync(adminId, "UPDATE_USER", "User", userId, $"Updated status to {status}");
    }

    private async Task CheckAdmin(int id)
    {
        var admin = await _repo.GetByIdAsync(id);
        if (admin == null || admin.Role != "Admin")
            throw new Exception("Access Denied: Admin only");
    }
}

public class ReportService : IReportService
{
    private readonly ComsDbContext _context;
    public ReportService(ComsDbContext context) { _context = context; }

    public async Task<object> GetSalesReportAsync(DateTime start, DateTime end)
    {
        var orders = await _context.Orders
            .Where(o => o.OrderDate >= start && o.OrderDate <= end && o.Status != "Cancelled")
            .ToListAsync();

        return new
        {
            TotalRevenue = orders.Sum(o => o.TotalAmount),
            TotalOrders = orders.Count,
            AverageOrderValue = orders.Any() ? orders.Average(o => o.TotalAmount) : 0,
            OrdersByDate = orders.GroupBy(o => o.OrderDate.Date)
                                 .Select(g => new { Date = g.Key, Count = g.Count(), Total = g.Sum(x => x.TotalAmount) })
                                 .OrderBy(x => x.Date)
        };
    }
}