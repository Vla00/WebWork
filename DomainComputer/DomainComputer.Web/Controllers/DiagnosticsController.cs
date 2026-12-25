using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomainComputer.Web.Controllers
{
    [Authorize]
    public class DiagnosticsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
