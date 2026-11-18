using Microsoft.AspNetCore.SignalR.Client;

var connection = new HubConnectionBuilder()
    .WithUrl("http://localhost:8080/Chat")
    .WithAutomaticReconnect()
    .Build();

connection.On("ReceiveMessage", (string senderId, string message) =>
{
    Console.WriteLine($"{senderId}: {message}");
});

await connection.StartAsync();

Console.WriteLine("Enter username: ");
string senderUsername = Console.ReadLine();
await connection.InvokeAsync("RegisterUser", senderUsername);

Console.WriteLine("Enter target receiver username: ");
string receiverUsername = Console.ReadLine();

while (true)
{
    string message = Console.ReadLine();
    await connection.InvokeAsync("SendMessageToUser", senderUsername, receiverUsername, message);
}