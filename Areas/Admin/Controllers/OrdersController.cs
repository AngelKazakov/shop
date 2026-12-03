using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RandomShop.Areas.Admin.Models.Orders;
using RandomShop.Areas.Admin.Services.Order;

namespace RandomShop.Areas.Admin.Controllers;

[Area("Admin")]
// [Authorize(Roles = "Admin")]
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

    //TODO: Implement the details view for a specific order

    [HttpGet]
    public async Task<IActionResult> Details(int orderId)
    {
        //TODO: Implement the details view for a specific order

        AdminOrderDetailsViewModel orderDetails = await this.orderService.GetOrderDetailsAsync(orderId);

        return View(orderDetails);
    }


    //TODO: Implement the ability to update the status of an order

    //TODO: Implement the ability to delete an order

    //TODO: Implement the ability to filter orders by status, date range, or customer
}
