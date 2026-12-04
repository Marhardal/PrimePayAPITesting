using PrimePayAPITesting.DTOs;
using PrimePayAPITesting.Services;
using Scalar.AspNetCore;
using System.Diagnostics.Metrics;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddHttpClient<IMobilePayments, MobilePayments>();
builder.Services.AddHttpClient<IRefundPayments, RefundPayments>();
builder.Services.AddHttpClient<ITransfers, Transfers>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapPost("/mobile-payments", async (IMobilePayments mobilePayments, MobilePaymentRequestDTO request, CancellationToken ct) =>
{
    try
    {
        var result = await mobilePayments.GetMobilePayments(request, ct);
        return Results.Ok(result);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapGet("/operators", async (IMobilePayments mobilePayments, string country, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(country))
    {
        return Results.BadRequest("country is required.");
    }

    try
    {
        var operators = await mobilePayments.Operators(country, ct);
        return Results.Ok(operators);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapGet("/payment", async (IMobilePayments mobilePayments, string reference, CancellationToken ct) => {
    if (string.IsNullOrWhiteSpace(reference))
    {
        return Results.BadRequest("reference is required.");
    }

    try
    {
        var payment = await mobilePayments.GetPayment(reference, ct);
        return Results.Ok(payment);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapGet("/payment/orderid", async (IMobilePayments mobilePayments, string OrderID, CancellationToken ct) => {
    if (string.IsNullOrWhiteSpace(OrderID))
    {
        return Results.BadRequest("reference is required.");
    }

    try
    {
        var payment = await mobilePayments.GetPaymentByOrderID(OrderID, ct);
        return Results.Ok(payment);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapGet("/payment/refund", async (IRefundPayments refundPayments, string referenceID, CancellationToken ct) => {
    if (string.IsNullOrWhiteSpace(referenceID))
    {
        return Results.BadRequest("reference is required.");
    }

    try
    {
        var payment = await refundPayments.GetRefund(referenceID, ct);
        return Results.Ok(payment);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapGet("/payment/refundable", async (IRefundPayments refundPayments, string referenceID, CancellationToken ct) => {
    if (string.IsNullOrWhiteSpace(referenceID))
    {
        return Results.BadRequest("reference is required.");
    }

    try
    {
        var payment = await refundPayments.GetRefundable(referenceID, ct);
        return Results.Ok(payment);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapGet("/transfers/account", async (ITransfers transfers, string accountCode, CancellationToken ct) => {
    if (string.IsNullOrWhiteSpace(accountCode))
    {
        return Results.BadRequest("Account Code is required.");
    }

    try
    {
        var account = await transfers.GetMerchantAccount(accountCode, ct);
        return Results.Ok(account);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapGet("/transfer", async (ITransfers transfers, string reference, CancellationToken ct) => {
    if (string.IsNullOrWhiteSpace(reference))
    {
        return Results.BadRequest("Reference is required.");
    }

    try
    {
        var transfer = await transfers.GetTransfer(reference, ct);
        return Results.Ok(transfer);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapGet("/transfers/wallet/account", async (ITransfers transfers, string phone, CancellationToken ct) => {
    if (string.IsNullOrWhiteSpace(phone))
    {
        return Results.BadRequest("Phone is required.");
    }

    try
    {
        var account = await transfers.GetWallet(phone, ct);
        return Results.Ok(account);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapPost("/payment/refunds", async (IRefundPayments refundPayments, string reference, decimal amount = 0m, string reason = "", CancellationToken ct = default) =>
{
    if (string.IsNullOrWhiteSpace(reference))
    {
        return Results.BadRequest("reference is required.");
    }

    try
    {
        var payment = await refundPayments.RefundPayment(reference, amount, reason, ct);
        return Results.Ok(payment);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapPost("/merchant/transfer", async (ITransfers transfers, TransferDTO transferDTO, CancellationToken ct = default) =>
{
    if (string.IsNullOrWhiteSpace(transferDTO.AccountCode))
    {
        return Results.BadRequest("Account Code is required.");
    }

    if (string.IsNullOrWhiteSpace(transferDTO.Amount))
    {
        return Results.BadRequest("Amount is required.");
    }

    if (string.IsNullOrWhiteSpace(transferDTO.Currency))
    {
        return Results.BadRequest("Currency is required.");
    }

    try
    {
        var results = await transfers.TransferPayment(transferDTO, ct);
        return Results.Ok(results);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.MapPost("/wallet/transfer", async (ITransfers transfers, TransferToWalletDTO transferDTO, CancellationToken ct = default) =>
{
    if (string.IsNullOrWhiteSpace(transferDTO.Phone))
    {
        return Results.BadRequest("Phone is required.");
    }

    if (string.IsNullOrWhiteSpace(transferDTO.Amount))
    {
        return Results.BadRequest("Amount is required.");
    }

    if (string.IsNullOrWhiteSpace(transferDTO.Currency))
    {
        return Results.BadRequest("Currency is required.");
    }

    try
    {
        var results = await transfers.TransferPaymentToWallet(transferDTO, ct);
        return Results.Ok(results);
    }
    catch (PrimePayApiException ex)
    {
        return PrimePayError(ex);
    }
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Pass PrimePay's status code and error body back to the caller instead of a 500.
static IResult PrimePayError(PrimePayApiException ex)
{
    var statusCode = (int)(ex.StatusCode ?? System.Net.HttpStatusCode.BadGateway);
    return Results.Json(ex.Error, statusCode: statusCode);
}
