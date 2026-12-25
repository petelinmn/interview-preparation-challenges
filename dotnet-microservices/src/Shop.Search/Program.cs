using Shop.BuildingBlocks.Hosting;
using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;
using Shop.Contracts.Messages;
using Shop.Search.Features;

var builder = WebApplication.CreateBuilder(args);
builder.AddShopObservability("search").AddShopAuth();
builder.Services.AddShopMessaging(builder.Configuration);
builder.Services.Configure<OpenSearchOptions>(builder.Configuration.GetSection("OpenSearch"));
builder.Services.AddHttpClient<OpenSearchClient>((sp, http) =>
    http.BaseAddress = new Uri(sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenSearchOptions>>().Value.Url));
// Индексатор: группа потребителей Kafka. Сменив имя группы, можно перестроить индекс с нуля.
builder.Services.AddKafkaConsumer<SearchIndexer>(builder.Configuration["Search:ConsumerGroup"] ?? "search-indexer", Topics.ProductEvents, Topics.OrderEvents);
builder.Services.AddHealthChecks().AddCheck<OpenSearchHealthCheck>("opensearch", tags: ["ready"]);

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapShopHealth();
app.MapSearchEndpoints();
app.Run();
