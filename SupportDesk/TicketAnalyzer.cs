using Microsoft.Extensions.AI;

namespace SupportDesk;

public class TicketAnalyzer(IChatClient ai)
{
    public async Task<TicketAnalysis?> AnalyzeAsync(string text)
    {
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
                new ChatMessage(ChatRole.User, text)
            ],
            new ChatOptions { Temperature = 0 });

        return response.TryGetResult(out var analysis) ? analysis : null;
    }
}