using Microsoft.AspNetCore.SignalR.Client;

var connection = new HubConnectionBuilder()
    .WithUrl("http://localhost:5212/Chat")
    .Build();

connection.On("ReceiveMessage", (string user, string message) =>
{
    Console.WriteLine($"{user}: {message}");
});

await connection.StartAsync();

Console.WriteLine("Ваше имя: ");
string username = Console.ReadLine();

while (true)
{
    string message = Console.ReadLine();
    await connection.InvokeAsync("SendMessageToAll", username, message);
}
