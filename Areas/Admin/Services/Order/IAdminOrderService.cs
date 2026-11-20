using RandomShop.Areas.Admin.Models.Orders;

namespace RandomShop.Areas.Admin.Services.Order;

public interface IAdminOrderService
{
    public Task<ICollection<AdminOrderListItemViewModel>> GetAllOrdersAsync();
}