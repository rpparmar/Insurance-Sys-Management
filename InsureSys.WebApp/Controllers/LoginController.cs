using Insurancesys.web.Models;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Insurancesys.web.Controllers
{
    public class LoginController : Controller
    {
        private readonly IMasterLoginService _masterLoginService;

        public LoginController(IMasterLoginService masterLoginService)
        {
            _masterLoginService = masterLoginService;
        }

        public IActionResult Login(string? returnUrl = null)
        {
            var model = new SignInViewModel
            {
                ReturnUrl = ResolveReturnUrl(returnUrl)
            };
            if (HttpContext.Request.Cookies.TryGetValue("username", out var username))
            {
                model.Username = username;
                model.IsRemember = true;
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Login(SignInViewModel model)
        {
            model.ReturnUrl = ResolveReturnUrl(model.ReturnUrl);
            if (!ModelState.IsValid)
                return View(model);

            var user = await _masterLoginService.AuthenticateAsync(model.Username, model.Password);
            if (user == null)
            {
                ModelState.AddModelError("LoginError", "Invalid username or password.");
                return View(model);
            }

            const string inactiveMessage = "Your account is inactive. Please contact your administrator.";

            if (!user.IsActive)
            {
                ModelState.AddModelError("LoginError", inactiveMessage);
                return View(model);
            }

            if (user.AgencyId.HasValue)
            {
                var agency = user.AgencyDetails;
                if (agency == null || !agency.IsActive || agency.IsDeleted)
                {
                    ModelState.AddModelError("LoginError", inactiveMessage);
                    return View(model);
                }
            }

            var roleName = Enum.GetName(typeof(Roles), user.Role) ?? string.Empty;
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, roleName),
                new Claim("DisplayName", user.DisplayName ?? user.Username),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim("FirstName", user.FirstName ?? string.Empty),
                new Claim("LastName", user.LastName ?? string.Empty)
            };
            if (user.AgencyId.HasValue)
                claims.Add(new Claim("AgencyId", user.AgencyId.Value.ToString()));

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.IsRemember // This enables "Remember Me"
            };
            if (model.IsRemember)
                authProperties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            await _masterLoginService.UpdateLastLoginAsync(user.UserId);

            if (model.IsRemember)
            {
                HttpContext.Response.Cookies.Append("username", model.Username, BuildUsernameCookieOptions(expiresUtc: DateTime.UtcNow.AddDays(7)));
            }
            else
            {
                HttpContext.Response.Cookies.Delete("username", BuildUsernameCookieOptions(expiresUtc: null));
            }

            return RedirectAfterLogin(model.ReturnUrl, roleName);
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Login");
        }

        /// <summary>
        /// Sends Agency Admin and Agent users to a safe local return path, or to the executive dashboard.
        /// Super Admin keeps the agency listing as the landing page and is not sent to the dashboard.
        /// </summary>
        private IActionResult RedirectAfterLogin(string? returnUrl, string roleName)
        {
            var isSuperAdmin = string.Equals(roleName, nameof(Roles.SuperAdmin), StringComparison.Ordinal);

            if (!string.IsNullOrWhiteSpace(returnUrl)
                && Url.IsLocalUrl(returnUrl)
                && !(isSuperAdmin && IsDashboardReturnUrl(returnUrl)))
            {
                return Redirect(returnUrl);
            }

            if (isSuperAdmin)
                return RedirectToAction("AgencyList", "AgencyOnboarding");

            return RedirectToAction("Index", "Dashboard");
        }

        /// <summary>
        /// True when the return path targets the executive dashboard.
        /// </summary>
        private static bool IsDashboardReturnUrl(string returnUrl)
        {
            var path = returnUrl.Split('?', '#')[0];
            if (path.StartsWith("~/", StringComparison.Ordinal))
                path = path[1..];

            path = path.TrimEnd('/');
            return path.Equals("/Dashboard", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/Dashboard/Index", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Prefers the posted value, then the cookie-auth ReturnUrl query key.
        /// </summary>
        private string? ResolveReturnUrl(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl))
                return returnUrl;

            var queryReturnUrl = Request.Query["ReturnUrl"].ToString();
            return string.IsNullOrWhiteSpace(queryReturnUrl) ? null : queryReturnUrl;
        }

        /// <summary>
        /// Username pre-fill cookie: HttpOnly + SameSite; Secure only when the request is HTTPS (localhost HTTP still works).
        /// </summary>
        private CookieOptions BuildUsernameCookieOptions(DateTime? expiresUtc)
        {
            var options = new CookieOptions
            {
                Path = "/",
                SameSite = SameSiteMode.Strict,
                HttpOnly = true,
                Secure = Request.IsHttps
            };
            if (expiresUtc.HasValue)
                options.Expires = expiresUtc.Value;
            return options;
        }
    }
}
