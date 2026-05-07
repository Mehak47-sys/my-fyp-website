using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

[Route("faq")]
public sealed class FaqController(IFaqChatService faqChatService) : Controller
{
    [HttpGet("chatbot/questions")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Questions([FromQuery] string language, CancellationToken cancellationToken)
    {
        var questionSet = await faqChatService.GetQuestionSetAsync(language, cancellationToken);
        return questionSet is null ? NotFound() : Ok(questionSet);
    }
}
