using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace MinXClient;

internal sealed class AuthenticationClient
{
    private readonly HttpClient _httpClient;
    private readonly string _tokenPath;

    public string? AccessToken { get; private set; }

    public AuthenticationClient(HttpClient httpClient, string tokenPath)
    {
        _httpClient = httpClient;
        _tokenPath = tokenPath;
    }

    public async Task RestoreAsync()
    {
        try
        {
            SetToken(await File.ReadAllTextAsync(_tokenPath));
        }
        catch (FileNotFoundException)
        {
            SetToken(null);
        }
        catch (DirectoryNotFoundException)
        {
            SetToken(null);
        }
    }

    public async Task LoginAsync(string username, string password)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/Authentication")
        {
            Content = JsonContent.Create(new { username, password })
        };
        using var response = await _httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        string? token = result?.Token;
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidDataException("The API did not return an access token.");

        Directory.CreateDirectory(Path.GetDirectoryName(_tokenPath)!);
        string temporaryPath = $"{_tokenPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllTextAsync(temporaryPath, token);
            File.Move(temporaryPath, _tokenPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }

        SetToken(token);
    }

    public void ClearSession()
    {
        SetToken(null);
    }

    internal static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        string? detail = response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.Conflict
            ? await response.Content.ReadAsStringAsync()
            : response.ReasonPhrase;
        throw new HttpRequestException($"HTTP {(int)response.StatusCode}: {detail}", null, response.StatusCode);
    }

    private void SetToken(string? token)
    {
        string? accessToken = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        _httpClient.DefaultRequestHeaders.Authorization = accessToken == null
            ? null
            : new AuthenticationHeaderValue("Bearer", accessToken);
        AccessToken = accessToken;
    }

    private sealed record LoginResponse(string Token);
}
