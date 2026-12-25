using Shop.BuildingBlocks.Hosting;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;
using Shop.Payment.Data;
using Shop.Payment.Features;

var builder = WebApplication.CreateBuilder(args);
builder.AddShopObservability("payment");
builder.AddShopDb<PaymentDb>("payment");
builder.Services.AddShopMessaging(builder.Configuration).AddOutbox<PaymentDb>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddPaymentGateway(builder.Configuration);

builder.Services.AddScoped<ChargePaymentHandler>();
builder.Services.AddScoped<RefundPaymentHandler>();
builder.Services.AddRabbitConsumer("payment", b => b
    .On<ChargePayment, ChargePaymentHandler>()
    .On<RefundPayment, RefundPaymentHandler>());

var app = builder.Build();
await app.Services.EnsureDatabaseAsync<PaymentDb>();
app.MapShopHealth();
app.Run();
