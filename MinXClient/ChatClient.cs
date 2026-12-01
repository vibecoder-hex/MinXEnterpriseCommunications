using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace MinXClient;

internal sealed class ChatClient : IAsyncDisposable
{
    private readonly HubConnection _connection;

    public event Action<string, string>? MessageReceived;
    public event Action? Disconnected;

    public bool IsConnected => _connection.State == HubConnectionState.Connected;

    public ChatClient(Uri hubUri, Func<string?> getAccessToken)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl(hubUri, options => options.AccessTokenProvider = () => Task.FromResult(getAccessToken()))
            .WithAutomaticReconnect()
            .Build();

        _connection.On("ReceiveMessage", (string sender, string message) =>
        {
            MessageReceived?.Invoke(sender, message);
        });
        _connection.Closed += _ =>
        {
            Disconnected?.Invoke();
            return Task.CompletedTask;
        };
    }

    public Task ConnectAsync()
    {
        return _connection.StartAsync();
    }

    public async Task SendMessageAsync(string recipient, string message)
    {
        try
        {
            await _connection.InvokeAsync("SendMessageToUser", recipient, message);
        }
        catch (HubException ex)
        {
            throw new InvalidOperationException(ex.Message, ex);
        }
    }

    public ValueTask DisposeAsync()
    {
        return _connection.DisposeAsync();
    }
}
