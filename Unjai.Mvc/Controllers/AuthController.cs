using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Unjai.Application;
using Unjai.Application.Services.Auth.v1;
using Unjai.Contracts.Auth.v1;

namespace Unjai.Mvc.Controllers;
public class AuthController : Controller
{
    private readonly ILogger<AuthController> logger;
    private readonly AuthService authService;
    private readonly JwtSetting jwtSetting;

    public AuthController(ILogger<AuthController> logger,
        AuthService authService,
        IOptions<JwtSetting> jwtSetting)
    {
        this.logger = logger;
        this.authService = authService;
        this.jwtSetting = jwtSetting.Value;
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> LoginAsync(LoginRequest model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var response = await authService.LoginAsync(model);
            if (response == null)
            {
                ViewBag.ErrorMessage = "Invalid credentials";
                return View(model);
            }

            var accessToken = response.AccessToken;
            var refreshToken = response.RefreshToken;
            var refreshTokenExpired = response.RefreshTokenExpired;

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = refreshTokenExpired,
            };

            Response.Cookies.Append(jwtSetting.AccessTokenCookieName, accessToken, cookieOptions);
            Response.Cookies.Append(jwtSetting.RefreshTokenCookieName, refreshToken, cookieOptions);

            return RedirectToAction("Profile", "Auth");
        }
        catch (Exception ex)
        {
            ViewBag.ErrorMessage = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult Profile()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(jwtSetting.AccessTokenCookieName);
        Response.Cookies.Delete(jwtSetting.RefreshTokenCookieName);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }
}
