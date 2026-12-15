using CustomerOrderApi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace CustomerOrderApi.Hubs
{
    [Authorize]
    // Можно ограничить доступ: [Authorize]
    // [Authorize]
    public class ChatHub : Hub
    {
        // ConnectionId -> Username
        private static readonly ConcurrentDictionary<string, string> _connections = new();

        // Username -> список ConnectionId (если пользователь подключается с нескольких устройств)
        private static readonly ConcurrentDictionary<string, ConcurrentBag<string>> _userConnections = new();

        // Работа с базой данных
        private readonly AppDbContext _dbContext;
        public ChatHub(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        // Регистрация пользователя в хабе
        public async Task Register(string username)
        {
            _connections[Context.ConnectionId] = username;

            var bag = _userConnections.GetOrAdd(username, _ => new ConcurrentBag<string>());
            bag.Add(Context.ConnectionId);

            await Clients.Caller.SendAsync("Registered", username);
            await Clients.All.SendAsync("ReceiveSystemMessage", $"{username} подключился");

            // загрузим последние 20 сообщений общего чата
            var history = await _dbContext.ChatMessages
                .Where(m => m.GroupName == null && m.ToUserId == null)
                .OrderByDescending(m => m.SentAt)
                .Take(20)
                .OrderBy(m => m.SentAt)
                .ToListAsync();
            history.ForEach(h => h.SentAt = new DateTime(h.SentAt.Year, h.SentAt.Month, h.SentAt.Day, h.SentAt.Hour, h.SentAt.Minute, h.SentAt.Second));

            await Clients.Caller.SendAsync("LoadHistory", history);
        }

        // Общий чат
        public async Task SendMessageToAll(string message)
        {
            var username = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");
            var userId = Context.UserIdentifier ?? "anonymous";

            var chatMessage = new ChatMessage
            {
                ClientMessageId = Guid.NewGuid(),
                FromUserId = userId,
                FromUsername = username,
                Text = message,
                SentAt = DateTime.Now,
                IsRead = false
            };

            await _dbContext.ChatMessages.AddAsync(chatMessage);
            await _dbContext.SaveChangesAsync();

            await Clients.All.SendAsync("ReceiveMessage", username, message, chatMessage.SentAt);
        }

        // Приватное сообщение админу — предполагаем, что админ имеет username "Admin"
        public async Task SendMessageToAdmin(string message)
        {
            var fromUserId = Context.UserIdentifier ?? "anonymous";
            var fromUsername = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");

            // фиксированные значения для админа
            var toUsername = "admin@example.com";
            var toUserId = "admin@example.com"; // если у тебя UserId = имя пользователя, либо замени на реальный AspNetUsers.Id

            var chatMessage = new ChatMessage
            {
                ClientMessageId = Guid.NewGuid(),
                FromUserId = fromUserId,
                FromUsername = fromUsername,
                ToUserId = toUserId,
                ToUsername = toUsername,
                GroupName = null,
                Text = message,
                SentAt = DateTime.Now,
                IsRead = false
            };

            await _dbContext.ChatMessages.AddAsync(chatMessage);
            await _dbContext.SaveChangesAsync();

            // отправляем админу, если он онлайн
            if (_userConnections.TryGetValue(toUsername, out var conns))
            {
                foreach (var conn in conns)
                {
                    await Clients.Client(conn).SendAsync(
                        "ReceivePrivateMessage", fromUsername, message, chatMessage.SentAt
                    );
                }
            }

            // и себе (копия)
            await Clients.Caller.SendAsync(
                "PrivateMessageSent", toUsername, message, chatMessage.SentAt
            );
        }


        // Приватное сообщение конкретному пользователю по имени
        public async Task SendPrivateMessage(string toUsername, string message)
        {
            var fromUserId = Context.UserIdentifier ?? "anonymous";
            var fromUsername = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");

            var chatMessage = new ChatMessage
            {
                ClientMessageId = Guid.NewGuid(),
                FromUserId = fromUserId,
                FromUsername = fromUsername,
                ToUserId = toUsername,
                ToUsername = toUsername,
                Text = message,
                SentAt = DateTime.Now,
                IsRead = false
            };

            await _dbContext.ChatMessages.AddAsync(chatMessage);
            await _dbContext.SaveChangesAsync();

            // отправим получателю
            if (_userConnections.TryGetValue(toUsername, out var conns))
            {
                foreach (var conn in conns)
                {
                    await Clients.Client(conn).SendAsync("ReceivePrivateMessage", fromUsername, message, chatMessage.SentAt);
                }
            }

            // и себе (копия)
            await Clients.Caller.SendAsync("PrivateMessageSent", toUsername, message, chatMessage.SentAt);
        }
        // Сообщение в группу
        public async Task SendMessageToGroup(string groupName, string message)
        {
            var username = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");
            var userId = Context.UserIdentifier ?? "anonymous";

            var chatMessage = new ChatMessage
            {
                ClientMessageId = Guid.NewGuid(),
                FromUserId = userId,
                FromUsername = username,
                GroupName = groupName,
                Text = message,
                SentAt = DateTime.Now,
                IsRead = false
            };

            await _dbContext.ChatMessages.AddAsync(chatMessage);
            await _dbContext.SaveChangesAsync();

            await Clients.Group(groupName).SendAsync("ReceiveMessage", username, message, chatMessage.SentAt);
        }

        // Присоединиться к комнате (группе)
        public async Task JoinGroup(string groupName)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
            var username = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");

            // загрузка последних сообщений группы
            var history = await _dbContext.ChatMessages
                .Where(m => m.GroupName == groupName)
                .OrderByDescending(m => m.SentAt)
                .Take(20)
                .OrderBy(m => m.SentAt)
                .ToListAsync();
            history.ForEach(h => h.SentAt = new DateTime(h.SentAt.Year, h.SentAt.Month, h.SentAt.Day, h.SentAt.Hour, h.SentAt.Minute, h.SentAt.Second));

            await Clients.Caller.SendAsync("LoadHistory", history);
            await Clients.Group(groupName).SendAsync("ReceiveSystemMessage", $"{username} присоединился к комнате {groupName}");
        }

        public async Task LeaveGroup(string groupName)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
            var username = _connections.GetValueOrDefault(Context.ConnectionId, "Guest");
            await Clients.Group(groupName).SendAsync("ReceiveSystemMessage", $"{username} покинул комнату {groupName}");
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            if (_connections.TryRemove(Context.ConnectionId, out var username))
            {
                // удалим connectionId из списка пользователя
                if (_userConnections.TryGetValue(username, out var bag))
                {
                    // ConcurrentBag не поддерживает удаление — простое решение: создаём новый список без этого connectionId.
                    var newBag = new ConcurrentBag<string>(bag.Where(id => id != Context.ConnectionId));
                    _userConnections[username] = newBag;
                }

                await Clients.All.SendAsync("ReceiveSystemMessage", $"{username} отключился");
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
