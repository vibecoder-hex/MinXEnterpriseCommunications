using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MinXClient;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        string endpoint = args.Length == 0 ? "http://localhost:8080/" : args[0].TrimEnd('/') + "/";
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme is not ("http" or "https") || baseUri.Query.Length > 0 || baseUri.Fragment.Length > 0)
        {
            Console.Error.WriteLine("Usage: MinXClient [http://localhost:8080/]");
            return;
        }

        using var httpClient = new HttpClient { BaseAddress = baseUri };
        string serverKey = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(baseUri.AbsoluteUri)));
        string tokenPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MinXClient", serverKey, "token.jwt");
        var authentication = new AuthenticationClient(httpClient, tokenPath);
        var users = new UserManagementClient(httpClient);

        try
        {
            await authentication.RestoreAsync();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
        {
            Console.Error.WriteLine($"Could not load the saved session: {ex.Message}");
        }

        while (true)
        {
            Console.WriteLine("1. Log in  2. Register  3. Profile  4. Chat  0. Exit");
            try
            {
                switch (Console.ReadLine()?.Trim())
                {
                    case "1":
                        await authentication.LoginAsync(ReadInput("Username"), ReadPassword());
                        Console.WriteLine("Logged in.");
                        break;
                    case "2":
                        string username = ReadInput("Username");
                        string password = ReadPassword();
                        string phone = ReadInput("Phone number");
                        string email = ReadInput("Email (optional)");
                        PrintProfile(await users.RegisterAsync(username, password, phone,
                            string.IsNullOrEmpty(email) ? null : email));
                        Console.WriteLine("Registration completed. Select Log in to start a session.");
                        break;
                    case "3":
                        if (authentication.AccessToken == null)
                            Console.WriteLine("Log in first.");
                        else
                            PrintProfile(await users.GetProfileAsync());
                        break;
                    case "4":
                        if (authentication.AccessToken == null)
                        {
                            Console.WriteLine("Log in first.");
                            break;
                        }

                        await users.GetProfileAsync();
                        await RunChatAsync(new Uri(baseUri, "Chat"), authentication);
                        break;
                    case "0":
                    case null:
                        return;
                    default:
                        Console.WriteLine("Select a menu option.");
                        break;
                }
            }
            catch (EndOfStreamException)
            {
                return;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                authentication.ClearSession();
                Console.Error.WriteLine("Session expired or rejected. Log in again.");
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException
                or JsonException or OperationCanceledException)
            {
                Console.Error.WriteLine(ex.Message);
            }
        }
    }

    private static async Task RunChatAsync(Uri hubUri, AuthenticationClient authentication)
    {
        string recipient = ReadInput("Recipient username");
        if (recipient.Length == 0)
        {
            Console.WriteLine("Enter a recipient username.");
            return;
        }

        await using var chat = new ChatClient(hubUri, () => authentication.AccessToken);
        chat.MessageReceived += (string sender, string message) =>
        {
            Console.WriteLine($"{sender}: {message}");
        };
        chat.Disconnected += () =>
        {
            Console.WriteLine("Chat disconnected. Enter /back to return to the menu.");
        };

        await chat.ConnectAsync();
        Console.WriteLine("Type a message, or /back to return to the menu.");

        while (Console.ReadLine() is { } message && message != "/back")
        {
            if (string.IsNullOrWhiteSpace(message))
                continue;

            if (!chat.IsConnected)
            {
                Console.WriteLine("Chat is disconnected or reconnecting.");
                continue;
            }

            try
            {
                await chat.SendMessageAsync(recipient, message);
            }
            catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException)
            {
                Console.Error.WriteLine(ex.Message);
            }
        }
    }

    private static string ReadInput(string prompt)
    {
        Console.Write($"{prompt}: ");
        return (Console.ReadLine() ?? throw new EndOfStreamException()).Trim();
    }

    private static string ReadPassword()
    {
        Console.Write("Password: ");
        if (Console.IsInputRedirected)
            return Console.ReadLine() ?? throw new EndOfStreamException();

        var password = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                password.Length--;
            else if (!char.IsControl(key.KeyChar))
                password.Append(key.KeyChar);
        }
    }

    private static void PrintProfile(UserProfile profile)
    {
        Console.WriteLine($"Username: {profile.Username}");
        Console.WriteLine($"Role: {profile.Role}");
        Console.WriteLine($"Phone: {profile.PhoneNumber}");
        Console.WriteLine($"Email: {profile.Email}");
        Console.WriteLine($"Media URL: {profile.MediaUrl}");
    }
}
