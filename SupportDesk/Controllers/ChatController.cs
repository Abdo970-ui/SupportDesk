using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Memory;
using System.ComponentModel;
using System.Security.Claims;

namespace SupportDesk.Controllers;

[ApiController]
[Route("chat")]
[Authorize(Roles = "Customer")]
public class ChatController(AppDbContext db, IChatClient ai, IMemoryCache cache) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ChatAnswer>> Ask(ChatQuestion req)
    {
        if (string.IsNullOrWhiteSpace(req.Question))
            return BadRequest("Question is required.");
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [Description("Gets the status of an order by its order number")]
        async Task<string> GetOrderStatus(int orderId)
        {
            var order = await db.Orders.FirstOrDefaultAsync(
                o => o.Id == orderId && o.CustomerId == customerId);

            return order?.Status ?? "Order not found";
        }
        [Description("Creates a refund request. Use only when the user explicitly asks for a refund and gives an order number")]
        async Task<string> RequestRefund(int orderId)
        {
            var owns = await db.Orders.AnyAsync(
                o => o.Id == orderId && o.CustomerId == customerId);
            if (!owns) return "Order not found";

            if (await db.Refunds.AnyAsync(r => r.OrderId == orderId))
                return "A refund request already exists for this order";

            db.Refunds.Add(new RefundRequest { OrderId = orderId, Reason = req.Question });
            await db.SaveChangesAsync();

            return "Request created. It is pending employee approval";
        }
        [Description("Gets the status of a refund request by order number. Use when the user asks whether their money was refunded")]
        async Task<string> GetRefundStatus(int orderId)
        {
            var owns = await db.Orders.AnyAsync(
                o => o.Id == orderId && o.CustomerId == customerId);
            if (!owns) return "Order not found";

            var refund = await db.Refunds.FirstOrDefaultAsync(r => r.OrderId == orderId);

            return refund?.Status switch
            {
                RefundStatus.Pending => "طلب الاسترجاع لسه مستني موافقة الموظف",
                RefundStatus.Approved => "تمت الموافقة على الاسترجاع، والمبلغ يرجع خلال 7 أيام عمل",
                RefundStatus.Rejected => "طلب الاسترجاع اترفض",
                _ => "مفيش طلب استرجاع للأوردر ده"
            };
        }
        [Description("Gets all orders of the current user. Use when no order number is given")]
        async Task<string> GetMyOrders()
        {
            var orders = await db.Orders
                .Where(o => o.CustomerId == customerId)
                .Select(o => $"Order {o.Id}: {o.Status}")
                .ToListAsync();

            return orders.Count > 0 ? string.Join("\n", orders) : "No orders found";
        }

        var conversationId = string.IsNullOrWhiteSpace(req.ConversationId)
            ? Guid.NewGuid().ToString("N")
            : req.ConversationId;

        var key = $"chat:{customerId}:{conversationId}";
        var history = cache.Get<List<ChatMessage>>(key) ?? [];

        var question = new ChatMessage(ChatRole.User, req.Question);

        List<ChatMessage> messages =
        [
            new(ChatRole.System,
                "You are a support assistant. Use the tools to check orders. Never guess a status. Reply in the user's language."),
            .. history,
            question
        ];

        var response = await ai.GetResponseAsync(messages, new ChatOptions
        {
            Temperature = 0,
            Tools =
    [
        AIFunctionFactory.Create(GetOrderStatus),
        AIFunctionFactory.Create(GetMyOrders),
        AIFunctionFactory.Create(RequestRefund),
        AIFunctionFactory.Create(GetRefundStatus)
    ]
        });

        List<ChatMessage> updated =
            [.. history, question, new(ChatRole.Assistant, response.Text)];

        cache.Set(key, updated.TakeLast(10).ToList(), TimeSpan.FromMinutes(30));

        return new ChatAnswer(conversationId, response.Text);
    }
   
}

public record ChatQuestion(string Question, string? ConversationId = null);
public record ChatAnswer(string ConversationId, string Answer);