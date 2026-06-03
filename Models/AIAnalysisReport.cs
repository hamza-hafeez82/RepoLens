using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RepoLens.Models
{
    public class AIAnalysisReport
    {
        [JsonPropertyName("projectSummary")]
        public string ProjectSummary { get; set; } = string.Empty;

        [JsonPropertyName("technologiesUsed")]
        public List<string> TechnologiesUsed { get; set; } = new();

        [JsonPropertyName("keyFeatures")]
        public List<string> KeyFeatures { get; set; } = new();

        [JsonPropertyName("intendedUsers")]
        public string IntendedUsers { get; set; } = string.Empty;

        [JsonPropertyName("architectureOverview")]
        public string ArchitectureOverview { get; set; } = string.Empty;

        [JsonPropertyName("learningDifficulty")]
        public string LearningDifficulty { get; set; } = string.Empty; // "Beginner", "Intermediate", "Advanced"

        [JsonPropertyName("beginnerFriendlyExplanation")]
        public string BeginnerFriendlyExplanation { get; set; } = string.Empty;

        [JsonPropertyName("complexityScore")]
        public int ComplexityScore { get; set; } // 1 to 10
    }
}
