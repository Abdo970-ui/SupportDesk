using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Memory;

namespace SupportDesk.Controllers;

[ApiController]
[Route("chat")]
public class ChatController(AppDbContext db, IChatClient ai, IMemoryCache cache) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ChatAnswer>> Ask(ChatQuestion req)
    {
        if (string.IsNullOrWhiteSpace(req.Question))
            return BadRequest("Question is required.");

        const int customerId = 1; // مؤقتاً لحد ما نضيف Authentication

        [Description("Gets the status of an order by its order number")]
        async Task<string> GetOrderStatus(int orderId)
        {
            var order = await db.Orders.FirstOrDefaultAsync(
                o => o.Id == orderId && o.CustomerId == customerId);

            return order?.Status ?? "Order not found";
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
                AIFunctionFactory.Create(GetMyOrders)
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