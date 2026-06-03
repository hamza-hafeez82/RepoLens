using System.Collections.Generic;
using System.Threading.Tasks;
using RepoLens.Models;

namespace RepoLens.Services
{
    public interface IGitHubService
    {
        Task<GitHubRepoInfo?> GetRepoDetailsAsync(string owner, string repo);
        Task<string?> GetReadmeContentAsync(string owner, string repo);
        Task<Dictionary<string, long>?> GetLanguagesAsync(string owner, string repo);
        (string Owner, string Repo) ParseRepoUrl(string url);
    }
}
