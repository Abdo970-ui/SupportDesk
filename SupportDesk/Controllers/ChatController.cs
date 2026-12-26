using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace SupportDesk.Controllers;

[ApiController]
[Route("chat")]
public class ChatController(AppDbContext db, IChatClient ai) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<string>> Ask(ChatQuestion req)
    {
        const int customerId = 1; // مؤقتاً لحد ما نضيف Authentication

        [Description("Gets the status of an order by its number")]
        async Task<string> GetOrderStatus(int orderId)
        {
            var order = await db.Orders.FirstOrDefaultAsync(
                o => o.Id == orderId && o.CustomerId == customerId);

            return order?.Status ?? "Order not found";
        }

        var response = await ai.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System,
                    "You are a support assistant. Use the tool to check orders. Never guess a status. Reply in the user's language."),
                new ChatMessage(ChatRole.User, req.Question)
            ],
            new ChatOptions
            {
                Temperature = 0,
                Tools = [AIFunctionFactory.Create(GetOrderStatus)]
            });

        return response.Text;
    }
}

public record ChatQuestion(string Question);