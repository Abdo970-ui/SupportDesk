using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SupportDesk.Controllers;

[ApiController]
[Route("eval")]
[Authorize(Roles = "Employee")]
public class EvalController(TicketAnalyzer analyzer) : ControllerBase
{
    [HttpPost("tickets")]
    public async Task<IActionResult> Tickets()
    {
        (string Text, TicketCategory Expected)[] cases =
        [
            ("اتخصم مني المبلغ مرتين", TicketCategory.Payment),
            ("الفيزا اترفضت مع إن فيها رصيد", TicketCategory.Payment),
            ("الشحنة اتأخرت 10 أيام", TicketCategory.Shipping),
            ("المندوب موصلش في الميعاد", TicketCategory.Shipping),
            ("السماعة صوتها بيقطع", TicketCategory.Product),
            ("المقاس طلع غلط", TicketCategory.Product),
            ("مش عارف أغير الباسورد", TicketCategory.Account),
            ("كود التفعيل مش بيوصلني", TicketCategory.Account),
            ("عندكم فرع في إسكندرية؟", TicketCategory.Other),
            ("عايز أشتغل معاكم", TicketCategory.Other)
        ];

        var results = new List<object>();
        var passed = 0;

        foreach (var (text, expected) in cases)
        {
            var actual = (await analyzer.AnalyzeAsync(text))?.Category;
            var ok = actual == expected;
            if (ok) passed++;
            results.Add(new { text, expected, actual, ok });
        }

        return Ok(new { Score = $"{passed}/{cases.Length}", results });
    }
}