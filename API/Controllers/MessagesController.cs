using System.Net.WebSockets;
using System.Text;
using API.DTO;
using API.Entites;
using API.Extensions;
using API.Helpers;
using API.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace API.Controllers
{
    public class MessagesController : BaseApiController
    {
        private readonly IUserRepository _userRepository;
        private readonly IMessageRepository _messageRepository;
        private readonly IMapper _mapper;
        private static Dictionary<string, WebSocket> _connectedUsers = new();

        public MessagesController(IUserRepository userRepository, IMessageRepository messageRepository, IMapper mapper)
        {
            _userRepository = userRepository;
            _messageRepository = messageRepository;
            _mapper = mapper;
        }

        [HttpPost]
        public async Task<ActionResult<MessageDTO>> CreateMessage(CreateMessageDTO createMessageDTO)
        {
            var username = User.GetUsername();
            if (username == createMessageDTO.RecipientUsername.ToLower())
                return BadRequest("You cannot send messages to yourself.");

            var sender = await _userRepository.GetUserByUsernameAsync(username);
            var recipient = await _userRepository.GetUserByUsernameAsync(createMessageDTO.RecipientUsername);

            if (recipient == null)
            {
                Console.WriteLine("❌ Recipient not found.");
                return NotFound();
            }

            var message = new Message
            {
                Sender = sender,
                Recipient = recipient,
                SenderUsername = sender.UserName,
                RecipientUsername = recipient.UserName,
                Content = createMessageDTO.Content
            };

            Console.WriteLine($"✅ Adding message: {message.Content}");
            _messageRepository.AddMessage(message);

            Console.WriteLine("🟡 Before SaveAllAsync()");
            bool saveResult = await _messageRepository.SaveAllAsync();
            Console.WriteLine("🟢 After SaveAllAsync()");

            if (saveResult)
            {
                Console.WriteLine("✅ Message successfully saved.");
                return Ok(_mapper.Map<MessageDTO>(message));
            }

            Console.WriteLine("❌ Failed to save message.");
            return BadRequest("Failed to send message.");
        }


        [HttpGet]
        public async Task<ActionResult<PagedList<MessageDTO>>> GetMessagesForUser([FromQuery] MessageParams messageParams)
        {
            messageParams.Username = User.GetUsername();
            var messages = await _messageRepository.GetMessageForUser(messageParams);
            Response.AddPaginationHeader(new PaginationHeader(messages.CurrentPage, messages.PageSize, messages.TotalCount, messages.TotalPages));
            return messages;
        }

        [HttpGet("thread/{username}")]
        public async Task<ActionResult<IEnumerable<MessageDTO>>> GetMessageThread(string username)
        {
            var currentUsername = User.GetUsername();
            return Ok(await _messageRepository.GetMessagesThread(currentUsername, username));
        }

        [HttpGet("ws/{username}")]
        public async Task GetWebSocketConnection(string username)
        {
            if (HttpContext.WebSockets.IsWebSocketRequest)
            {
                using var webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
                _connectedUsers[username] = webSocket;

                await HandleWebSocketConnection(username, webSocket);
            }
            else
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            }
        }

 private async Task HandleWebSocketConnection(string username, WebSocket webSocket)
{
    Console.WriteLine($"{username} connected via WebSocket");

    var buffer = new byte[1024 * 4];

    while (webSocket.State == WebSocketState.Open)
    {
        WebSocketReceiveResult result;
        try
        {
            result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"WebSocket error for {username}: {ex.Message}");
            break;
        }

        if (result.MessageType == WebSocketMessageType.Close)
        {
            break;
        }

        string receivedMessage = Encoding.UTF8.GetString(buffer, 0, result.Count);
        Console.WriteLine($"Received from {username}: {receivedMessage}");

        ReceivedMessage? objReceivedMessage = JsonConvert.DeserializeObject<ReceivedMessage>(receivedMessage);
        if (objReceivedMessage == null) continue;

        var sender = await _userRepository.GetUserByUsernameAsync(username);
        var recipient = await _userRepository.GetUserByUsernameAsync(objReceivedMessage.recipientUsername);

        if (recipient == null)
        {
            Console.WriteLine("❌ Recipient not found.");
            continue;
        }

        var message = new Message
        {
            SenderUsername = username,
            Sender = sender,
            Recipient = recipient,
            RecipientUsername = recipient.UserName,
            Content = objReceivedMessage.content
        };

        _messageRepository.AddMessage(message);
        await _messageRepository.SaveAllAsync();

        var messageDto = _mapper.Map<MessageDTO>(message);
        string broadcastMessage = JsonConvert.SerializeObject(messageDto);

        byte[] responseBuffer = Encoding.UTF8.GetBytes(broadcastMessage);

        // Track disconnected sockets
        List<string> disconnectedUsers = new();

        foreach (var (user, socket) in _connectedUsers)
        {
            if (socket.State == WebSocketState.Open && 
                (user == username || user == objReceivedMessage.recipientUsername))
            {
                try
                {
                    await socket.SendAsync(
                        new ArraySegment<byte>(responseBuffer),
                        WebSocketMessageType.Text,
                        true,
                        CancellationToken.None
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Send failed to {user}: {ex.Message}");
                    disconnectedUsers.Add(user);
                }
            }
            else if (socket.State != WebSocketState.Open)
            {
                disconnectedUsers.Add(user);
            }
        }

        // Clean up
        foreach (var user in disconnectedUsers)
        {
            _connectedUsers.Remove(user);
        }
    }

    Console.WriteLine($"{username} disconnected");
    _connectedUsers.Remove(username);
    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by server", CancellationToken.None);
}
    }

    public class ReceivedMessage
    {
        public string recipientUsername{get;set;}
                public string content{get;set;}

    }
}
