using Grpc.Core;
using Shop.Basket.Data;
using Shop.Contracts.Basket;

namespace Shop.Basket.Features;

/// <summary>Контракт для Ordering: прочитать корзину и очистить её после оформления заказа.</summary>
public sealed class BasketGrpcService(IBasketStore store) : BasketGrpc.BasketGrpcBase
{
    private static Guid Parse(string raw) =>
        Guid.TryParse(raw, out var id) ? id : throw new RpcException(new Status(StatusCode.InvalidArgument, "Некорректный user_id"));

    public override async Task<GetBasketReply> GetBasket(GetBasketRequest request, ServerCallContext context)
    {
        var lines = await store.GetAsync(Parse(request.UserId));
        var reply = new GetBasketReply();
        reply.Lines.AddRange(lines.OrderBy(l => l.Key).Select(l => new BasketLine { ProductId = l.Key.ToString(), Quantity = l.Value }));
        return reply;
    }

    public override async Task<ClearBasketReply> ClearBasket(ClearBasketRequest request, ServerCallContext context)
    {
        await store.ClearAsync(Parse(request.UserId));
        return new ClearBasketReply();
    }
}
