using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RepoLens.Models;
using RepoLens.Services;

namespace RepoLens.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ISupabaseService _supabaseService;

        public DashboardController(ISupabaseService supabaseService)
        {
            _supabaseService = supabaseService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var accessToken = User.FindFirst("AccessToken")?.Value;

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(accessToken))
            {
                return RedirectToAction("Logout", "Auth");
            }

            var analyses = await _supabaseService.GetUserAnalysesAsync(userId, accessToken);

            var totalAnalyses = analyses.Count;
            var mostUsedLanguage = "N/A";

            if (totalAnalyses > 0)
            {
                var langGroup = analyses
                    .Where(a => !string.IsNullOrEmpty(a.PrimaryLanguage))
                    .GroupBy(a => a.PrimaryLanguage)
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault();

                if (langGroup != null)
                {
                    mostUsedLanguage = langGroup.Key ?? "N/A";
                }
            }

            var viewModel = new DashboardViewModel
            {
                UserName = User.Identity?.Name ?? "Developer",
                UserEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty,
                RecentAnalyses = analyses.Take(5).ToList(),
                TotalAnalyses = totalAnalyses,
                MostAnalyzedLanguage = mostUsedLanguage
            };

            return View(viewModel);
        }

        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var accessToken = User.FindFirst("AccessToken")?.Value;

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(accessToken))
            {
                return RedirectToAction("Logout", "Auth");
            }

            var analyses = await _supabaseService.GetUserAnalysesAsync(userId, accessToken);

            var viewModel = new ProfileViewModel
            {
                Name = User.Identity?.Name ?? "Developer",
                Email = User.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty,
                TotalAnalyses = analyses.Count,
                UserId = userId
            };

            return View(viewModel);
        }
    }
}
