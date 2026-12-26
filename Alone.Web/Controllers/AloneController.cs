using Microsoft.AspNetCore.Mvc;

namespace Alone.Web.Controllers;

public sealed class AloneController : Controller
{
    [HttpGet]
    public IActionResult Details(int id, string? returnUrl)
    {
        if (id <= 0)
            return NotFound();

        ViewData["Title"] = $"Личное дело № {id}";
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : Url.Action("Index", "Search", new { type = "ByName" });

        return View(id);
    }
}
