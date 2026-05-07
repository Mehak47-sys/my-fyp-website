using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.ViewComponents;

public sealed class FaqChatbotViewComponent(IFaqChatService faqChatService) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var model = await faqChatService.GetViewModelAsync(ViewContext.HttpContext.RequestAborted);
        return View(model);
    }
}
