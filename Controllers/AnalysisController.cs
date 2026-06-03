using System;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RepoLens.Models;
using RepoLens.Services;

namespace RepoLens.Controllers
{
    [Authorize]
    public class AnalysisController : Controller
    {
        private readonly IGitHubService _githubService;
        private readonly IOpenAIService _openaiService;
        private readonly ISupabaseService _supabaseService;

        public AnalysisController(
            IGitHubService githubService, 
            IOpenAIService openaiService, 
            ISupabaseService supabaseService)
        {
            _githubService = githubService;
            _openaiService = openaiService;
            _supabaseService = supabaseService;
        }

        [HttpGet]
        public IActionResult Analyze()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartAnalysis(string repoUrl)
        {
            if (string.IsNullOrWhiteSpace(repoUrl))
            {
                return Json(new { success = false, message = "Please enter a valid GitHub repository URL." });
            }

            string owner, repo;
            try
            {
                (owner, repo) = _githubService.ParseRepoUrl(repoUrl);
            }
            catch (ArgumentException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var accessToken = User.FindFirst("AccessToken")?.Value;

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(accessToken))
            {
                return Json(new { success = false, message = "Session expired. Please log in again." });
            }

            // Step 1: Fetch GitHub Details
            var repoInfo = await _githubService.GetRepoDetailsAsync(owner, repo);
            if (repoInfo == null)
            {
                return Json(new { success = false, message = $"Could not retrieve details for the repository '{owner}/{repo}'. Please check if the repository is public." });
            }

            // Step 2: Fetch languages and README
            var languages = await _githubService.GetLanguagesAsync(owner, repo) ?? new System.Collections.Generic.Dictionary<string, long>();
            var readme = await _githubService.GetReadmeContentAsync(owner, repo) ?? string.Empty;

            // Step 3: Run OpenAI analysis
            var report = await _openaiService.AnalyzeRepositoryAsync(repoInfo, readme, languages);
            if (report == null)
            {
                return Json(new { success = false, message = "Failed to generate AI analysis report. Please try again." });
            }

            // Step 4: Save to Supabase
            var analysis = new RepositoryAnalysis
            {
                Id = Guid.NewGuid(),
                UserId = Guid.Parse(userId),
                RepoUrl = repoUrl,
                RepoName = repoInfo.Name,
                RepoOwner = owner,
                Description = repoInfo.Description,
                PrimaryLanguage = repoInfo.Language ?? (languages.Count > 0 ? System.Linq.Enumerable.First(languages).Key : "N/A"),
                Stars = repoInfo.Stars,
                Forks = repoInfo.Forks,
                ReadmeContent = readme,
                AIAnalysis = JsonSerializer.Serialize(report),
                CreatedAt = DateTime.UtcNow
            };

            var saveSuccess = await _supabaseService.SaveAnalysisAsync(analysis, accessToken);
            if (!saveSuccess)
            {
                return Json(new { success = false, message = "Analysis completed, but failed to save the results to the database." });
            }

            return Json(new { success = true, message = "Analysis completed successfully!", redirectUrl = Url.Action("Details", new { id = analysis.Id }) });
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var accessToken = User.FindFirst("AccessToken")?.Value;

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(accessToken))
            {
                return RedirectToAction("Logout", "Auth");
            }

            var analyses = await _supabaseService.GetUserAnalysesAsync(userId, accessToken);
            return View(analyses);
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var accessToken = User.FindFirst("AccessToken")?.Value;

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(accessToken))
            {
                return RedirectToAction("Logout", "Auth");
            }

            var analysis = await _supabaseService.GetAnalysisDetailsAsync(id.ToString(), accessToken);
            if (analysis == null)
            {
                return NotFound();
            }

            // Security check: Ensure the analysis belongs to the logged-in user
            if (analysis.UserId != Guid.Parse(userId))
            {
                return Forbid();
            }

            try
            {
                var report = JsonSerializer.Deserialize<AIAnalysisReport>(analysis.AIAnalysis);
                if (report == null)
                {
                    return View("Error", new { message = "Failed to parse the analysis report data." });
                }

                var viewModel = new AnalysisDetailsViewModel
                {
                    Metadata = analysis,
                    Report = report
                };

                return View(viewModel);
            }
            catch (Exception)
            {
                return View("Error", new { message = "Invalid analysis report schema." });
            }
        }
    }

    public class AnalysisDetailsViewModel
    {
        public RepositoryAnalysis Metadata { get; set; } = new();
        public AIAnalysisReport Report { get; set; } = new();
    }
}
