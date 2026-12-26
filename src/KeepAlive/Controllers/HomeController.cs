using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace KeepAlive.Controllers;

[Authorize]
public class HomeController(Db db, IConfiguration config) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index() => View(await db.Projects.OrderBy(p => p.Id).ToListAsync());

    [HttpPost("/add")]
    public async Task<IActionResult> Add(string? name, string? url)
    {
        name = name?.Trim();
        url = url?.Trim();
        string? error = null;
        if (string.IsNullOrEmpty(name) || name.Length > 100)
            error = "Enter a project name of 1 to 100 characters.";
        else if (!IsWebUrl(url))
            error = "Enter a full http or https URL of at most 500 characters.";
        else if (await db.Projects.AnyAsync(p => p.Url == url))
            error = "This URL is already in the list.";

        if (error is null)
        {
            db.Projects.Add(new Project { Name = name!, Url = url! });
            await db.SaveChangesAsync();
        }
        else
            TempData["Error"] = error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous, HttpGet("/login")]
    public IActionResult Login() => View();

    [AllowAnonymous, HttpPost("/login"), EnableRateLimiting("login")]
    public async Task<IActionResult> Login(string? id, string? password)
    {
        var expectedId = config["LOGIN_ID"];
        var expectedPassword = config["LOGIN_PASSWORD"];
        if (string.IsNullOrEmpty(expectedId) || string.IsNullOrEmpty(expectedPassword))
            ViewData["Error"] = "LOGIN_ID and LOGIN_PASSWORD are not set on the server.";
        else if (Same(id, expectedId) & Same(password, expectedPassword))
        {
            var identity = new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, expectedId)], CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
            return RedirectToAction(nameof(Index));
        }
        else
            ViewData["Error"] = "Wrong ID or password.";
        return View();
    }

    [HttpPost("/logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    public static bool IsWebUrl(string? url) =>
        url is { Length: <= 500 } && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    // Hash first: equal lengths, so the comparison takes the same time for any input.
    private static bool Same(string? given, string expected) => CryptographicOperations.FixedTimeEquals(
        SHA256.HashData(Encoding.UTF8.GetBytes(given ?? "")), SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
}
