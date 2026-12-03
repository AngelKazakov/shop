using Microsoft.EntityFrameworkCore;
using RandomShop.Areas.Admin.Models.Orders;
using RandomShop.Data;

namespace RandomShop.Areas.Admin.Services.Order;

public class AdminOrderService : IAdminOrderService
{
    private readonly ShopContext context;

    public AdminOrderService(ShopContext context)
    {
        this.context = context;
    }

    public async Task<ICollection<AdminOrderListItemViewModel>> GetAllOrdersAsync()
    {
        return await this.context.ShopOrders.AsNoTracking()
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.Id)
            .Select(order => new AdminOrderListItemViewModel
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerEmail = order.User.Email ?? string.Empty,
                CustomerName = ((order.User.FirstName ?? string.Empty) + " " +
                                (order.User.LastName ?? string.Empty)).Trim(),
                OrderDate = order.OrderDate,
                StatusName = order.OrderStatus.Status,
                ShippingMethodName = order.ShippingMethod.Name,
                Total = order.OrderTotal,
                ItemCount = order.OrderLines.Sum(line => line.Quantity)
            })
            .ToListAsync();
    }

    public Task<AdminOrderDetailsViewModel> GetOrderDetailsAsync(int orderId)
    {
        throw new NotImplementedException();
    }
}