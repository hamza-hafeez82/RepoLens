using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RepoLens.Models;
using RepoLens.Services;

namespace RepoLens.Controllers
{
    public class AuthController : Controller
    {
        private readonly ISupabaseService _supabaseService;

        public AuthController(ISupabaseService supabaseService)
        {
            _supabaseService = supabaseService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Dashboard");
            }
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var authResponse = await _supabaseService.SignInAsync(model.Email, model.Password);
            if (authResponse == null || !string.IsNullOrEmpty(authResponse.ErrorMessage))
            {
                model.ErrorMessage = authResponse?.ErrorMessage ?? "Invalid email or password. Please try again.";
                return View(model);
            }

            await LocalSignInAsync(authResponse);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Dashboard");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Dashboard");
            }
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var authResponse = await _supabaseService.SignUpAsync(model.Email, model.Password, model.Name);
            if (authResponse == null || !string.IsNullOrEmpty(authResponse.ErrorMessage))
            {
                model.ErrorMessage = authResponse?.ErrorMessage ?? "Registration failed. The email may already be in use, or your password is too weak.";
                return View(model);
            }

            if (string.IsNullOrEmpty(authResponse.AccessToken))
            {
                TempData["SuccessMessage"] = "Registration successful! Please check your email to confirm your account.";
                return RedirectToAction("Login");
            }

            await LocalSignInAsync(authResponse);

            return RedirectToAction("Index", "Dashboard");
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            var accessToken = User.FindFirst("AccessToken")?.Value;
            if (!string.IsNullOrEmpty(accessToken))
            {
                await _supabaseService.SignOutAsync(accessToken);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private async Task LocalSignInAsync(SupabaseAuthResponse authResponse)
        {
            // Fall back to email if name is empty — prevents IndexOutOfRangeException in views
            var displayName = !string.IsNullOrWhiteSpace(authResponse.Name)
                ? authResponse.Name
                : authResponse.Email;

                            var profile = await _supabaseService.GetOrCreateProfileAsync(authResponse.UserId, displayName);
                var avatarUrl = profile?.AvatarUrl ?? string.Empty;
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, authResponse.UserId),
                    new Claim(ClaimTypes.Email, authResponse.Email),
                    new Claim(ClaimTypes.Name, displayName),
                    new Claim("AccessToken", authResponse.AccessToken),
                    new Claim("RefreshToken", authResponse.RefreshToken),
                    new Claim("avatar_url", avatarUrl)
                };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }
    }
}
