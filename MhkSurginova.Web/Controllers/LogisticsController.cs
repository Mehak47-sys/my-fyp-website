using Microsoft.AspNetCore.Mvc;

namespace MhkSurginova.Web.Controllers;

public sealed class LogisticsController : Controller
{
    [HttpGet("/Logistics")]
    public IActionResult Index() => Redirect("/admin/logistics");
}
