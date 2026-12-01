using System.Net.Http.Json;

namespace MinXClient;

internal sealed class UserManagementClient
{
    private readonly HttpClient _httpClient;

    public UserManagementClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<UserProfile> RegisterAsync(string username, string password, string phoneNumber, string? email)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/User", new { username, password, phoneNumber, email });
        return await ReadProfileAsync(response);
    }

    public async Task<UserProfile> GetProfileAsync()
    {
        using var response = await _httpClient.GetAsync("api/User");
        return await ReadProfileAsync(response);
    }

    private static async Task<UserProfile> ReadProfileAsync(HttpResponseMessage response)
    {
        await AuthenticationClient.EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<UserProfile>()
            ?? throw new InvalidDataException("The API did not return a user profile.");
    }
}

internal sealed record UserProfile(string Username, string? Email, UserRole Role, string PhoneNumber, string? MediaUrl);

internal enum UserRole
{
    Admin,
    User
}
