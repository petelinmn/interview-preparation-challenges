using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using Shop.Catalog.Data;
using Shop.Contracts.Catalog;

namespace Shop.Catalog.Features;

/// <summary>Синхронный контракт для Basket и Ordering. Читает прямо из базы: цена для заказа должна быть актуальной, а не из кэша.</summary>
public sealed class CatalogGrpcService(CatalogDb db) : CatalogGrpc.CatalogGrpcBase
{
    public const int MaxIds = 200;

    public override async Task<GetProductsReply> GetProducts(GetProductsRequest request, ServerCallContext context)
    {
        if (request.Ids.Count > MaxIds)
            throw new RpcException(new Status(StatusCode.InvalidArgument, $"Не больше {MaxIds} идентификаторов за раз"));

        var ids = new List<Guid>();
        foreach (var raw in request.Ids)
        {
            if (!Guid.TryParse(raw, out var id))
                throw new RpcException(new Status(StatusCode.InvalidArgument, $"Некорректный идентификатор: {raw}"));
            ids.Add(id);
        }

        var products = await db.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync(context.CancellationToken);
        var reply = new GetProductsReply();
        reply.Products.AddRange(products.Select(p => new ProductInfo
        {
            Id = p.Id.ToString(), Sku = p.Sku, Name = p.Name, PriceCents = p.PriceCents, Available = p.Available,
        }));
        return reply;
    }
}
