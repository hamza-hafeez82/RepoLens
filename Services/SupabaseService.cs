using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RepoLens.Models;

namespace RepoLens.Services
{
    public class SupabaseService : ISupabaseService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _supabaseUrl;
        private readonly string _supabaseAnonKey;
        private readonly ILogger<SupabaseService> _logger;

        public SupabaseService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<SupabaseService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _supabaseUrl = configuration["SUPABASE_URL"]?.TrimEnd('/') 
                ?? throw new InvalidOperationException("SUPABASE_URL is not configured.");
            _supabaseAnonKey = configuration["SUPABASE_ANON_KEY"] 
                ?? throw new InvalidOperationException("SUPABASE_ANON_KEY is not configured.");
            _logger = logger;
        }

        private HttpClient CreateClient(string? accessToken = null)
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Clear();
            client.DefaultRequestHeaders.Add("apikey", _supabaseAnonKey);
            
            if (!string.IsNullOrEmpty(accessToken))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
            
            return client;
        }

        public async Task<SupabaseAuthResponse?> SignUpAsync(string email, string password, string name)
        {
            try
            {
                var client = CreateClient();
                var signupUrl = $"{_supabaseUrl}/auth/v1/signup";

                var payload = new
                {
                    email = email,
                    password = password,
                    options = new
                    {
                        data = new { name = name }
                    }
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                var response = await client.PostAsync(signupUrl, content);

                if (!response.IsSuccessStatusCode)
                {
                    var errBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Supabase SignUp failed. Status: {Status}, Body: {Body}", response.StatusCode, errBody);
                    return null;
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var tokenResponse = JsonSerializer.Deserialize<SupabaseTokenResponse>(responseBody);

                if (tokenResponse?.User == null || string.IsNullOrEmpty(tokenResponse.AccessToken))
                {
                    _logger.LogWarning("Supabase SignUp returned empty token or user metadata.");
                    return null;
                }

                return new SupabaseAuthResponse
                {
                    AccessToken = tokenResponse.AccessToken,
                    RefreshToken = tokenResponse.RefreshToken,
                    UserId = tokenResponse.User.Id,
                    Email = tokenResponse.User.Email,
                    Name = tokenResponse.User.GetName()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during Supabase SignUp.");
                return null;
            }
        }

        public async Task<SupabaseAuthResponse?> MicrosoftSignInWorkaround(string email, string password)
        {
            // Just a helper
            return await SignInAsync(email, password);
        }

        public async Task<SupabaseAuthResponse?> SignInAsync(string email, string password)
        {
            try
            {
                var client = CreateClient();
                var loginUrl = $"{_supabaseUrl}/auth/v1/token?grant_type=password";

                var payload = new
                {
                    email = email,
                    password = password
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                var response = await client.PostAsync(loginUrl, content);

                if (!response.IsSuccessStatusCode)
                {
                    var errBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Supabase SignIn failed. Status: {Status}, Body: {Body}", response.StatusCode, errBody);
                    return null;
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var tokenResponse = JsonSerializer.Deserialize<SupabaseTokenResponse>(responseBody);

                if (tokenResponse?.User == null || string.IsNullOrEmpty(tokenResponse.AccessToken))
                {
                    _logger.LogWarning("Supabase SignIn returned empty token or user metadata.");
                    return null;
                }

                return new SupabaseAuthResponse
                {
                    AccessToken = tokenResponse.AccessToken,
                    RefreshToken = tokenResponse.RefreshToken,
                    UserId = tokenResponse.User.Id,
                    Email = tokenResponse.User.Email,
                    Name = tokenResponse.User.GetName()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during Supabase SignIn.");
                return null;
            }
        }

        public async Task<bool> SignOutAsync(string accessToken)
        {
            try
            {
                var client = CreateClient(accessToken);
                var logoutUrl = $"{_supabaseUrl}/auth/v1/logout";

                var response = await client.PostAsync(logoutUrl, null);
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                var errBody = await response.Content.ReadAsStringAsync();
                _logger.LogError("Supabase SignOut failed. Status: {Status}, Body: {Body}", response.StatusCode, errBody);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during Supabase SignOut.");
                return false;
            }
        }

        public async Task<bool> SaveAnalysisAsync(RepositoryAnalysis analysis, string accessToken)
        {
            try
            {
                var client = CreateClient(accessToken);
                var dbUrl = $"{_supabaseUrl}/rest/v1/RepositoryAnalyses";

                var options = new JsonSerializerOptions
                {
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                };
                
                var payload = JsonSerializer.Serialize(analysis, options);
                var content = new StringContent(payload, Encoding.UTF8, "application/json");
                
                // Use Prefer header to verify insert behavior
                client.DefaultRequestHeaders.Add("Prefer", "return=representation");

                var response = await client.PostAsync(dbUrl, content);
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                var errBody = await response.Content.ReadAsStringAsync();
                _logger.LogError("Supabase SaveAnalysis failed. Status: {Status}, Body: {Body}", response.StatusCode, errBody);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during Supabase SaveAnalysis.");
                return false;
            }
        }

        public async Task<List<RepositoryAnalysis>> GetUserAnalysesAsync(string userId, string accessToken)
        {
            try
            {
                var client = CreateClient(accessToken);
                var dbUrl = $"{_supabaseUrl}/rest/v1/RepositoryAnalyses?UserId=eq.{userId}&select=*&order=CreatedAt.desc";

                var response = await client.GetAsync(dbUrl);
                if (!response.IsSuccessStatusCode)
                {
                    var errBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Supabase GetUserAnalyses failed. Status: {Status}, Body: {Body}", response.StatusCode, errBody);
                    return new List<RepositoryAnalysis>();
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var analyses = JsonSerializer.Deserialize<List<RepositoryAnalysis>>(responseBody);
                return analyses ?? new List<RepositoryAnalysis>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during Supabase GetUserAnalyses.");
                return new List<RepositoryAnalysis>();
            }
        }

        public async Task<RepositoryAnalysis?> GetAnalysisDetailsAsync(string id, string accessToken)
        {
            try
            {
                var client = CreateClient(accessToken);
                var dbUrl = $"{_supabaseUrl}/rest/v1/RepositoryAnalyses?Id=eq.{id}&select=*";

                var response = await client.GetAsync(dbUrl);
                if (!response.IsSuccessStatusCode)
                {
                    var errBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Supabase GetAnalysisDetails failed. Status: {Status}, Body: {Body}", response.StatusCode, errBody);
                    return null;
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var analyses = JsonSerializer.Deserialize<List<RepositoryAnalysis>>(responseBody);
                return analyses?.FirstOrDefault();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during Supabase GetAnalysisDetails.");
                return null;
            }
        }
    }
}
