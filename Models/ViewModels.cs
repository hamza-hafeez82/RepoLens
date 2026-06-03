using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RepoLens.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100, ErrorMessage = "Name must be between 2 and 100 characters.", MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, ErrorMessage = "Password must be at least 6 characters.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }
    }

    public class DashboardViewModel
    {
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public List<RepositoryAnalysis> RecentAnalyses { get; set; } = new();
        public int TotalAnalyses { get; set; }
        public string MostAnalyzedLanguage { get; set; } = "N/A";
    }

    public class AnalysisRequestViewModel
    {
        [Required(ErrorMessage = "GitHub URL is required.")]
        [Url(ErrorMessage = "Please enter a valid URL.")]
        public string RepoUrl { get; set; } = string.Empty;
    }

    public class ProfileViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TotalAnalyses { get; set; }
        public string UserId { get; set; } = string.Empty;
    }
}
