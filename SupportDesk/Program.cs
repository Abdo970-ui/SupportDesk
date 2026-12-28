using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OllamaSharp;
using Scalar.AspNetCore;
using SupportDesk;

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

// add the order tools for the MCP server
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<OrderTools>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();
app.MapMcp("/mcp");
app.Run();