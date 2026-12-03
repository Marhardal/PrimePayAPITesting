using PrimePayAPITesting.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddScoped<IMobilePayments, MobilePayments>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapPost("/mobile-payments", async (IMobilePayments mobilePayments, string mobileNumber, string amount, string currency, string provider, string merchantOrderId) =>
{
    var result = await mobilePayments.GetMobilePayments(mobileNumber, amount, currency, provider, merchantOrderId);
    return Results.Ok(result);
});

app.MapGet("/operators", async (IMobilePayments mobilePayments, string country) =>
{
    var operators = await mobilePayments.Operators(country);
    return Results.Ok(operators);
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
