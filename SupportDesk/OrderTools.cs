using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace SupportDesk;

[McpServerToolType]
public class OrderTools(AppDbContext db)
{
    [McpServerTool, Description("Gets the status of an order by its order number")]
    public async Task<string> GetOrderStatus(int orderId)
    {
        const int customerId = 1; // مؤقتاً لحد ما نضيف Authentication

        var order = await db.Orders.FirstOrDefaultAsync(
            o => o.Id == orderId && o.CustomerId == customerId);

        return order?.Status ?? "Order not found";
    }
}