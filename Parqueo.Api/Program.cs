using Microsoft.EntityFrameworkCore;
using Parqueo.Data;
using Parqueo.Repositories;
using Parqueo.Api.Hubs;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>(optional: true);
builder.Services.AddControllers();
builder.Services.AddSignalR();
var mvcOrigins = builder.Configuration
    .GetSection("Cors:MvcOrigins")
    .Get<string[]>() ?? ["http://localhost:5180", "https://localhost:7180"];
builder.Services.AddCors(options => options.AddPolicy("Mvc", policy =>
    policy.WithOrigins(mvcOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

var connectionString = builder.Configuration.GetConnectionString("Parqueo")
    ?? throw new InvalidOperationException(
        "Configure ConnectionStrings:Parqueo mediante User Secrets antes de iniciar la API.");

builder.Services.AddDbContext<ParqueoDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddScoped<IIngresoAutomovilRepository, IngresoAutomovilEfRepository>();
builder.Services.AddScoped<IParqueoRepository, ParqueoEfRepository>();

var app = builder.Build();

app.UseCors("Mvc");
app.MapControllers();
app.MapHub<MonitoreoHub>("/hubs/monitoreo").RequireCors("Mvc");
app.Run();

public partial class Program;
