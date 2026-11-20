namespace RandomShop.Areas.Admin.Models.Orders;

public class AdminOrderListItemViewModel
{
    public int Id { get; set; }

    public string OrderNumber { get; set; }

    public DateTime OrderDate { get; set; }

    public decimal OrderTotal { get; set; }

    public string OrderStatus { get; set; }
}