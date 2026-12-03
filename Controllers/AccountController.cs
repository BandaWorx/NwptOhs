using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace NwptOhs.Controllers;

[AllowAnonymous]
public class AccountController(Db db) : Controller {
    public IActionResult Login() => User.Identity?.IsAuthenticated == true ? RedirectToAction("Dashboard", "Ohs") : View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string? email, string? password) {
        var e = (email ?? "").Trim().ToLowerInvariant();
        var u = await db.Users.FirstOrDefaultAsync(x => x.Email == e);
        if (u == null || new PasswordHasher<User>().VerifyHashedPassword(u, u.Hash, password ?? "") == PasswordVerificationResult.Failed) { ViewBag.Err = "Wrong email or password."; return View(); }
        var id = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()), new Claim(ClaimTypes.Name, u.Name), new Claim("email", u.Email),
            new Claim("unit", u.Unit), new Claim(ClaimTypes.Role, u.Role) }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(id));
        return RedirectToAction("Dashboard", "Ohs");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout() { await HttpContext.SignOutAsync(); return RedirectToAction(nameof(Login)); }
}
