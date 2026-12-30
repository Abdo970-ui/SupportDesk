using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Security.Claims;

namespace SupportDesk;

[McpServerToolType]
public class OrderTools(AppDbContext db)
{
    [McpServerTool, Description("Gets the status of an order by its order number")]
    public async Task<string> GetOrderStatus(int orderId, ClaimsPrincipal user)
    {
        var customerId = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var order = await db.Orders.FirstOrDefaultAsync(
            o => o.Id == orderId && o.CustomerId == customerId);

        return order?.Status ?? "Order not found";
    }
    [McpServerTool, Description("Searches the company policy: returns, replacement, refunds and shipping")]
    public async Task<string> SearchPolicy(string question , PolicyStore store)
    {
        var results = await store.SearchAsync(question);
        return string.Join("\n",results);
    }
}