using CampusFix.Data;
using CampusFix.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusFix.Controllers;
public class AccountController(UserManager<Member> users, SignInManager<Member> sign, ApplicationDbContext db) : Controller
{
    [HttpGet]
    public IActionResult Login() => View(new LoginForm());
    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (ModelState.IsValid && (await sign.PasswordSignInAsync(form.Email.Trim(), form.Password, false, true)).Succeeded)
            return RedirectToAction("Dashboard", "Home");
        ModelState.AddModelError("", "Unable to sign in. Check your credentials or try again later.");
        return View(form);
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterForm());
    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!ModelState.IsValid)
            return View(form);
        await using var tx = await db.Database.BeginTransactionAsync();
        var user = new Member
        {
            Email = form.Email.Trim(),
            UserName = form.Email.Trim(),
            FullName = form.FullName.Trim()
        };
        var result = await users.CreateAsync(user, form.Password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(user, "Student");
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError("", e.Description);
            return View(form);
        }

        await tx.CommitAsync();
        await sign.SignInAsync(user, false);
        return RedirectToAction("Dashboard", "Home");
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile()
    {
        var u = await users.GetUserAsync(User);
        return u == null ? Challenge() : View(new ProfileForm { FullName = u.FullName, Phone = u.PhoneNumber });
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Profile(ProfileForm form)
    {
        if (!ModelState.IsValid)
            return View(form);
        var u = await users.GetUserAsync(User);
        if (u == null)
            return Challenge();
        u.FullName = form.FullName.Trim();
        u.PhoneNumber = form.Phone;
        var result = await users.UpdateAsync(u);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Profile changed elsewhere. Refresh and try again.");
            return View(form);
        }

        TempData["Notice"] = "Profile saved.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await sign.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Denied()
    {
        Response.StatusCode = 403;
        return View();
    }
}
