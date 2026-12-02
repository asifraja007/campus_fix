using CampusFix.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusFix.Controllers;
public class HomeController(DeskService desk) : Controller
{
    public IActionResult Index() => User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Dashboard)) : View();
    [Authorize]
    public async Task<IActionResult> Dashboard() => View(await desk.Overview(User));
    public IActionResult Error()
    {
        Response.StatusCode = 500;
        return View();
    }
}
