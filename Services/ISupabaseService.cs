using System.Collections.Generic;
using System.Threading.Tasks;
using RepoLens.Models;

namespace RepoLens.Services
{
    public interface ISupabaseService
    {
        Task<SupabaseAuthResponse?> SignUpAsync(string email, string password, string name);
        Task<SupabaseAuthResponse?> SignInAsync(string email, string password);
        Task<bool> SignOutAsync(string accessToken);
        Task<bool> SaveAnalysisAsync(RepositoryAnalysis analysis, string accessToken);
        Task<List<RepositoryAnalysis>> GetUserAnalysesAsync(string userId, string accessToken);
        Task<RepositoryAnalysis?> GetAnalysisDetailsAsync(string id, string accessToken);
    }
}
