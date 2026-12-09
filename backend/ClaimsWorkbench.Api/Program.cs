using ClaimsWorkbench.Api.IRepositoryService;
using ClaimsWorkbench.Api.IServices;
using ClaimsWorkbench.Api.Services;
using ClaimsWorkbench.Api.SqlRepository;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddScoped<IClaimRepositoryService, SqlClaimRepositoryService>();
builder.Services.AddScoped<IClaimService, ClaimService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
