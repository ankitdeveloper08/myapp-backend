using System.Net.WebSockets;
using System.Text;
using API.Data;
using API.Entites;
using API.Helpers;
using API.Interfaces;
using API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenAnyIP(80); // Ensure app listens on port 80
});

// Add services
builder.Services.AddScoped<ITokenService, TokenSerice>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());
builder.Services.Configure<CloudinarySettings>(builder.Configuration.GetSection("CloudinarySettings"));
builder.Services.AddScoped<IPhotoService, PhotoService>();
builder.Services.AddScoped<ILikeRepository, LikesRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRopository>();

// Authentication
var tokenKey = builder.Configuration["TokenKey"]
             ?? Environment.GetEnvironmentVariable("TokenKey");

if (string.IsNullOrEmpty(tokenKey))
{
    throw new Exception("TokenKey configuration is missing. Please set 'TokenKey' in appsettings.json or environment variables.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenKey)),
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });

// Add Controllers, Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQL Server only
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlServer(connectionString)
);

// Build and configure
var app = builder.Build();

app.UseWebSockets();
app.Map("/ws", async (HttpContext context, IMessageRepository messageRepository) =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        await HandleWebSocket(webSocket, messageRepository);
    }
    else
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
    }
});

// Enable Swagger UI for all environments
app.UseSwagger();
app.UseSwaggerUI();

// Enable HTTPS redirection only in Development environment
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors(x => x.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

// WebSocket handler
async Task HandleWebSocket(WebSocket webSocket, IMessageRepository messageRepository)
{
    var buffer = new byte[1024 * 4];
    WebSocketReceiveResult result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

    while (!result.CloseStatus.HasValue)
    {
        string receivedMessage = Encoding.UTF8.GetString(buffer, 0, result.Count);
        Console.WriteLine("Received: " + receivedMessage);

        var message = new Message
        {
            Sender = null,
            Recipient = null,
            SenderUsername = "sender.UserName",
            RecipientUsername = "recipient.UserName",
            Content = receivedMessage
        };

        messageRepository.AddMessage(message);
        await messageRepository.SaveAllAsync();

        string responseMessage = $"Echo 2: {receivedMessage} -- {messageRepository.GetMessage(1).Result.MessageSent}";
        byte[] responseBuffer = Encoding.UTF8.GetBytes(responseMessage);

        await webSocket.SendAsync(new ArraySegment<byte>(responseBuffer), result.MessageType, result.EndOfMessage, CancellationToken.None);

        result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
    }

    await webSocket.CloseAsync(result.CloseStatus.Value, result.CloseStatusDescription, CancellationToken.None);
}
