using System;
using System.Text.Json.Serialization;

namespace RepoLens.Models
{
    public class RepositoryAnalysis
    {
        [JsonPropertyName("Id")]
        public Guid? Id { get; set; }

        [JsonPropertyName("UserId")]
        public Guid UserId { get; set; }

        [JsonPropertyName("RepoUrl")]
        public string RepoUrl { get; set; } = string.Empty;

        [JsonPropertyName("RepoName")]
        public string RepoName { get; set; } = string.Empty;

        [JsonPropertyName("RepoOwner")]
        public string RepoOwner { get; set; } = string.Empty;

        [JsonPropertyName("Description")]
        public string? Description { get; set; }

        [JsonPropertyName("PrimaryLanguage")]
        public string? PrimaryLanguage { get; set; }

        [JsonPropertyName("Stars")]
        public int Stars { get; set; }

        [JsonPropertyName("Forks")]
        public int Forks { get; set; }

        [JsonPropertyName("ReadmeContent")]
        public string? ReadmeContent { get; set; }

        [JsonPropertyName("AIAnalysis")]
        public string AIAnalysis { get; set; } = string.Empty;

        [JsonPropertyName("CreatedAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
