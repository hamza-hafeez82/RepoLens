using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RepoLens.Models;

namespace RepoLens.Services
{
    public class OpenAIService : IOpenAIService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _openAiApiKey;
        private readonly string _modelName;
        private readonly ILogger<OpenAIService> _logger;

        public OpenAIService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<OpenAIService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _openAiApiKey = configuration["OPENAI_API_KEY"] 
                ?? throw new InvalidOperationException("OPENAI_API_KEY is not configured.");
            // Allow setting model name via configuration, default to gpt-4o-mini
            _modelName = configuration["OPENAI_MODEL"] ?? "gpt-4o-mini";
            _logger = logger;
        }

        public async Task<AIAnalysisReport?> AnalyzeRepositoryAsync(GitHubRepoInfo repoInfo, string readme, Dictionary<string, long> languages)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _openAiApiKey);

                var openaiUrl = "https://api.openai.com/v1/chat/completions";

                // Formulate languages list
                var languageList = languages != null && languages.Count > 0 
                    ? string.Join(", ", languages.Keys) 
                    : repoInfo.Language ?? "Not specified";

                // Truncate README content to avoid excessive token use or payload sizes
                var truncatedReadme = string.IsNullOrEmpty(readme) 
                    ? "No README content available." 
                    : (readme.Length > 20000 ? readme.Substring(0, 20000) + "... [Truncated]" : readme);

                var systemPrompt = @"You are a senior software architect.
Analyze the following GitHub repository metadata and README file content, then generate a comprehensive report.
You MUST respond with a JSON object containing the following keys:
- projectSummary: A high-level description of what the project does.
- technologiesUsed: An array of strings of languages, frameworks, libraries, databases, and major developer tools.
- keyFeatures: An array of strings highlighting the primary functionalities of the repository.
- intendedUsers: Who is the target audience or users for this software.
- architectureOverview: A description of how the system is structured, folder layout, or design patterns used.
- learningDifficulty: Must be exactly one of: 'Beginner', 'Intermediate', or 'Advanced'.
- beginnerFriendlyExplanation: A simple explanation of the codebase in plain, non-jargon language.
- complexityScore: An integer from 1 to 10 representing overall architectural complexity.

Do not output any markdown code blocks, comments, or extra text. Output ONLY the raw JSON object.";

                var userPrompt = $@"Repository Information:
Name: {repoInfo.Name}
Description: {repoInfo.Description ?? "No description provided."}
Stars: {repoInfo.Stars}
Forks: {repoInfo.Forks}
Languages: {languageList}
Primary Language: {repoInfo.Language ?? "N/A"}

README Content:
{truncatedReadme}";

                var payload = new
                {
                    model = _modelName,
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = userPrompt }
                    },
                    response_format = new { type = "json_object" },
                    temperature = 0.2
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                
                _logger.LogInformation("Sending analysis request to OpenAI for {RepoName}...", repoInfo.Name);
                var response = await client.PostAsync(openaiUrl, content);

                if (!response.IsSuccessStatusCode)
                {
                    var errBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("OpenAI API call failed. Status: {Status}, Body: {Body}", response.StatusCode, errBody);
                    return null;
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                
                using (var doc = JsonDocument.Parse(responseBody))
                {
                    var root = doc.RootElement;
                    if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                    {
                        var messageObj = choices[0].GetProperty("message");
                        if (messageObj.TryGetProperty("content", out var contentProp))
                        {
                            var chatContent = contentProp.GetString();
                            if (!string.IsNullOrEmpty(chatContent))
                            {
                                _logger.LogInformation("Successfully received and parsing OpenAI analysis output.");
                                return JsonSerializer.Deserialize<AIAnalysisReport>(chatContent);
                            }
                        }
                    }
                }

                _logger.LogWarning("OpenAI response did not contain expected choices structure.");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during OpenAI repository analysis.");
                return null;
            }
        }
    }
}
