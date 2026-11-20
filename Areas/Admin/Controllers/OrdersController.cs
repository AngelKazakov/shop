using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using RandomShop.Areas.Admin.Models.Orders;
using RandomShop.Areas.Admin.Services.Order;

namespace RandomShop.Areas.Admin.Controllers;

[Area("Admin")]
//[Authorize(Roles = "Admin")]
public class OrdersController : Controller
{
    private readonly IAdminOrderService orderService;

    public OrdersController(IAdminOrderService orderService)
    {
        this.orderService = orderService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ICollection<AdminOrderListItemViewModel> allOrders = await this.orderService.GetAllOrdersAsync();

        return View(allOrders);
    }
}