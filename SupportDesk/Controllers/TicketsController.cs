using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace SupportDesk.Controllers;

[ApiController]
[Route("tickets")]
public class TicketsController(AppDbContext db, IChatClient ai) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Ticket>> Create(CreateTicket req)
    {
        if (string.IsNullOrWhiteSpace(req.Text))
            return BadRequest("Text is required.");

        var ticket = new Ticket { Text = req.Text };

        var response = await ai.GetResponseAsync<TicketAnalysis>(
     [
         new ChatMessage(ChatRole.System,
            """
            You analyze customer support tickets.
            The summary must be written in Arabic if the ticket is in Arabic,
            otherwise in the ticket's language.
            The summary is one short sentence written for a support agent,
            in third person. Do not just repeat or translate the ticket.

            Example:
            Ticket: الأوردر بتاعي متأخر أسبوع ومحدش بيرد
            Summary: العميل يشتكي من تأخر الأوردر أسبوعاً وعدم الرد عليه.
            """),
        new ChatMessage(ChatRole.User, req.Text)
     ],
     new ChatOptions { Temperature = 0 });

        if (!response.TryGetResult(out var analysis))
            return Problem($"Invalid AI response: {response.Text}");

        ticket.Category = analysis.Category;
        ticket.Priority = analysis.Priority;
        ticket.Summary = analysis.Summary;

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, ticket);
    }

    [HttpGet]
    public async Task<ActionResult<List<Ticket>>> GetAll() =>
        await db.Tickets.ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Ticket>> GetById(int id)
    {
        var ticket = await db.Tickets.FindAsync(id);
        return ticket is null ? NotFound() : ticket;
    }
}

public record CreateTicket(string Text);
