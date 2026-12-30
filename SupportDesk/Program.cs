using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.IdentityModel.Tokens;
using OllamaSharp;
using Scalar.AspNetCore;
using SupportDesk;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite("Data Source=support.db"));

builder.Services
    .AddChatClient(new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2"))
    .UseFunctionInvocation();
builder.Services.AddMemoryCache();
builder.Services.AddEmbeddingGenerator(
    new OllamaApiClient(new Uri("http://localhost:11434"), "bge-m3"));

// add the policy store as a singleton so it can cache the embeddings
builder.Services.AddSingleton<PolicyStore>();
builder.Services.AddScoped<TicketAnalyzer>();
// add the order tools for the MCP server
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<OrderTools>();

// add jwt authentication and authorization

var jwtKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        IssuerSigningKey = jwtKey,
        ValidateIssuer = false,   // للتعلم بس
        ValidateAudience = false
    });
builder.Services.AddAuthorization();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (!db.Users.Any())
    {
        var hasher = new PasswordHasher<User>();
        foreach (var (email, role) in new[]
        {
            ("ali@test.com", "Customer"),
            ("sara@test.com", "Customer"),
            ("emp@test.com", "Employee")
        })
        {
            var user = new User { Email = email, Role = role };
            user.PasswordHash = hasher.HashPassword(user, "Pass123!");
            db.Users.Add(user);
            db.SaveChanges();
        }
    }
}
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapMcp("/mcp").RequireAuthorization();
app.Run();