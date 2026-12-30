using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace SupportDesk.Controllers;

[ApiController]
[Route("tickets")]
[Authorize]
public class TicketsController(
    AppDbContext db,
    TicketAnalyzer analyzer,
    IEmbeddingGenerator<string, Embedding<float>> embedder) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Ticket>> Create(CreateTicket req)
    {
        if (string.IsNullOrWhiteSpace(req.Text))
            return BadRequest("Text is required.");

        var analysis = await analyzer.AnalyzeAsync(req.Text);
        if (analysis is null)
            return Problem("Invalid AI response.");

        var vector = await embedder.GenerateVectorAsync(req.Text);

        var ticket = new Ticket
        {
            Text = req.Text,
            Category = analysis.Category,
            Priority = analysis.Priority,
            Summary = analysis.Summary,
            Embedding = vector.ToArray()
        };

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, ticket);
    }

    [HttpGet]
    [Authorize(Roles = "Employee")]
    public async Task<ActionResult<List<Ticket>>> GetAll() =>
        await db.Tickets.ToListAsync();

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Employee")]
    public async Task<ActionResult<Ticket>> GetById(int id)
    {
        var ticket = await db.Tickets.FindAsync(id);
        return ticket is null ? NotFound() : ticket;
    }
    [HttpGet("{id:int}/similar")]
    [Authorize(Roles = "Employee")]
    public async Task<IActionResult> GetSimilar(int id)
    {
        var ticket = await db.Tickets.FindAsync(id);
        if (ticket?.Embedding is null)
            return NotFound("Ticket not found or has no embedding.");

        var others = await db.Tickets.Where(t => t.Id != id).ToListAsync();

        var similar = others
            .Where(t => t.Embedding is not null)
            .Select(t => new { t.Id, t.Text, Score = Cosine(ticket.Embedding, t.Embedding!) })
            .Where(x => x.Score >= 0.50)
            .OrderByDescending(x => x.Score)
            .Take(3);

        return Ok(similar);
    }

    private static double Cosine(float[] a, float[] b)
    {
        double dot = 0, magA = 0, magB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB));
    }
}

public record CreateTicket(string Text);
