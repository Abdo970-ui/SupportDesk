using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SupportDesk.Controllers;

[ApiController]
[Route("refunds")]
[Authorize(Roles = "Employee")]
public class RefundsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await db.Refunds.ToListAsync());

    [HttpPost("{id:int}/approve")]
    public Task<IActionResult> Approve(int id) => Decide(id, RefundStatus.Approved);

    [HttpPost("{id:int}/reject")]
    public Task<IActionResult> Reject(int id) => Decide(id, RefundStatus.Rejected);

    private async Task<IActionResult> Decide(int id, RefundStatus status)
    {
        var refund = await db.Refunds.FindAsync(id);
        if (refund is null) return NotFound();
        if (refund.Status != RefundStatus.Pending)
            return Conflict("Already decided.");

        refund.Status = status;
        await db.SaveChangesAsync();
        return Ok(refund);
    }
}