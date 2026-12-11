using ClaimsWorkbench.Api.FileStorage;
using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.IServices;
using ClaimsWorkbench.Api.Services;
using ClaimsWorkbench.Api.SqlRepository;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("ClaimsDb")));
builder.Services.AddScoped<IClaimRepositoryService, SqlClaimRepositoryService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IRepairerRepositoryService, SqlRepairerRepositoryService>();
builder.Services.AddScoped<IRepairerService, RepairerService>();
builder.Services.AddScoped<IClaimFileRepositoryService, SqlClaimFileRepositoryService>();
builder.Services.AddScoped<IClaimFileService, ClaimFileService>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<IClaimMessageRepositoryService, SqlClaimMessageRepositoryService>();
builder.Services.AddScoped<IClaimMessageService, ClaimMessageService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    db.Database.EnsureCreated();
    ClaimsDbSeeder.Seed(db);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Lets the integration tests start the API in memory with WebApplicationFactory<Program>.
public partial class Program;
