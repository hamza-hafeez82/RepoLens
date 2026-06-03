using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RepoLens.Models
{
    public class SupabaseTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("refresh_token")]
        public string RefreshToken { get; set; } = string.Empty;

        [JsonPropertyName("user")]
        public SupabaseUser? User { get; set; }
    }

    public class SupabaseUser
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("user_metadata")]
        public Dictionary<string, object>? UserMetadata { get; set; }

        public string GetName()
        {
            if (UserMetadata != null && UserMetadata.TryGetValue("name", out var nameObj))
            {
                return nameObj?.ToString() ?? string.Empty;
            }
            return string.Empty;
        }
    }

    public class SupabaseAuthResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
    }
    public class Profile
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
