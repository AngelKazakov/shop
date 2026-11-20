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
            .Select(x =>
                new AdminOrderListItemViewModel
                {
                    Id = x.Id,
                    OrderNumber = x.OrderNumber,
                    OrderDate = x.OrderDate,
                    OrderTotal = x.OrderTotal,
                    OrderStatus = x.OrderStatus.Status,
                })
            .ToListAsync();
    }
}
