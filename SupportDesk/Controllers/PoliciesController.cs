using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;

namespace SupportDesk.Controllers;

[ApiController]
[Route("policies")]
[Authorize]
public class PoliciesController(PolicyStore store, IChatClient ai) : ControllerBase
{
    [HttpPost("ask")]
    public async Task<IActionResult> Ask(PolicyQuestion req)
    {
        if (string.IsNullOrWhiteSpace(req.Question))
            return BadRequest("Question is required.");

        var sources = await store.SearchAsync(req.Question);

        var response = await ai.GetResponseAsync(
            [
                new ChatMessage(ChatRole.System,
                $"""
                أنت موظف خدمة عملاء. أجب عن سؤال العميل من "السياسة" بالأسفل.

                - ابحث في السياسة عن الفقرة المتعلقة بالسؤال، حتى لو بكلمات مختلفة.
                  مثال: "مكسور" تعني "تالف"، و"الفلوس بترجع" تعني "رد الأموال".
                - إذا وجدت فقرة متعلقة، أجب منها باختصار.
                - فقط إذا لم توجد أي فقرة متعلقة، قل: لا أعرف، سأحولك لموظف.

                السياسة:
                {string.Join("\n", sources)}
                """),
                new ChatMessage(ChatRole.User, req.Question)
            ],
            new ChatOptions { Temperature = 0 });

        return Ok(new { Answer = response.Text, Sources = sources });
    }
}

public record PolicyQuestion(string Question);