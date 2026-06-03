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
    public class GitHubService : IGitHubService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string? _githubToken;
        private readonly ILogger<GitHubService> _logger;

        public GitHubService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<GitHubService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _githubToken = configuration["GITHUB_TOKEN"];
            _logger = logger;
        }

        private HttpClient CreateClient()
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Clear();
            client.DefaultRequestHeaders.Add("User-Agent", "RepoLens-App");
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github.v3+json"));

            if (!string.IsNullOrEmpty(_githubToken))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _githubToken);
            }

            return client;
        }

        public (string Owner, string Repo) ParseRepoUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("Repository URL cannot be empty.", nameof(url));
            }

            var cleanUrl = url.Trim().TrimEnd('/');
            if (cleanUrl.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                cleanUrl = cleanUrl.Substring(0, cleanUrl.Length - 4);
            }

            try
            {
                var uri = new Uri(cleanUrl);
                var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

                if (segments.Length < 2)
                {
                    throw new ArgumentException("Invalid GitHub URL format. Missing owner or repository name.");
                }

                string owner = segments[0];
                string repo = segments[1];

                return (owner, repo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse GitHub URL: {Url}", url);
                throw new ArgumentException("Failed to parse GitHub URL. Ensure it follows format: https://github.com/owner/repo", nameof(url), ex);
            }
        }

        public async Task<GitHubRepoInfo?> GetRepoDetailsAsync(string owner, string repo)
        {
            try
            {
                var client = CreateClient();
                var url = $"https://api.github.com/repos/{owner}/{repo}";

                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("GitHub details fetch failed for {Owner}/{Repo}. Status: {Status}", owner, repo, response.StatusCode);
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<GitHubRepoInfo>(json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception fetching GitHub details for {Owner}/{Repo}", owner, repo);
                return null;
            }
        }

        public async Task<string?> GetReadmeContentAsync(string owner, string repo)
        {
            try
            {
                var client = CreateClient();
                var url = $"https://api.github.com/repos/{owner}/{repo}/readme";

                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("GitHub README fetch failed (might not exist) for {Owner}/{Repo}. Status: {Status}", owner, repo, response.StatusCode);
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync();
                var readmeInfo = JsonSerializer.Deserialize<GitHubReadmeInfo>(json);

                if (readmeInfo == null || string.IsNullOrEmpty(readmeInfo.Content))
                {
                    return null;
                }

                // Decode base64 content
                var cleanBase64 = readmeInfo.Content.Replace("\n", "").Replace("\r", "");
                var bytes = Convert.FromBase64String(cleanBase64);
                return Encoding.UTF8.GetString(bytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception fetching GitHub README for {Owner}/{Repo}", owner, repo);
                return null;
            }
        }

        public async Task<Dictionary<string, long>?> GetLanguagesAsync(string owner, string repo)
        {
            try
            {
                var client = CreateClient();
                var url = $"https://api.github.com/repos/{owner}/{repo}/languages";

                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("GitHub languages fetch failed for {Owner}/{Repo}. Status: {Status}", owner, repo, response.StatusCode);
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<Dictionary<string, long>>(json);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception fetching GitHub languages for {Owner}/{Repo}", owner, repo);
                return null;
            }
        }
    }
}
