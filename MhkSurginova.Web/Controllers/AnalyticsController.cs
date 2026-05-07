using Microsoft.AspNetCore.Mvc;

namespace MhkSurginova.Web.Controllers;

public sealed class AnalyticsController : Controller
{
    [HttpGet("/Analytics")]
    public IActionResult Index() => Redirect("/admin/analytics");
}
