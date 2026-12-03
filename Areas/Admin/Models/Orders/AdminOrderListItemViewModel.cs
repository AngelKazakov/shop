namespace RandomShop.Areas.Admin.Models.Orders;

public class AdminOrderListItemViewModel
{
    public int OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public DateTime OrderDate { get; set; }

    public string StatusName { get; set; } = string.Empty;

    public string ShippingMethodName { get; set; } = string.Empty;

    public decimal Total { get; set; }

    public int ItemCount { get; set; }
}