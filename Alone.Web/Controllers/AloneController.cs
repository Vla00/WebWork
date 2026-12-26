using Microsoft.AspNetCore.Mvc;

namespace Alone.Web.Controllers;

public sealed class AloneController : Controller
{
    [HttpGet]
    public IActionResult Details(int id)
    {
        if (id <= 0)
            return NotFound();

        ViewData["Title"] = $"Личное дело № {id}";
        return View(id);
    }
}
