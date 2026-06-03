using System.Collections.Generic;
using System.Threading.Tasks;
using RepoLens.Models;

namespace RepoLens.Services
{
    public interface IOpenAIService
    {
        Task<AIAnalysisReport?> AnalyzeRepositoryAsync(GitHubRepoInfo repoInfo, string readme, Dictionary<string, long> languages);
    }
}
