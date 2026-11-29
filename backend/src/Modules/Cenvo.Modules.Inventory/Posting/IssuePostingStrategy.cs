namespace Cenvo.Modules.Inventory.Posting;

/// <summary>Write-off / internal use: deducts stock at the moving-average cost.</summary>
public class IssuePostingStrategy(StockService stock, SerialStockService serials) : IStockPostingStrategy
{
    public bool Handles(StockDocumentType type) =>
        type is StockDocumentType.DisposalIssue or StockDocumentType.InternalIssue;

    public async Task<List<StockMovement>> Post(StockDocument doc, bool allowNegative, CancellationToken ct)
    {
        await serials.TakeOut(doc, doc.WarehouseId, SerialStatus.Disposed, ct);
        return await stock.Post(doc, doc.Lines.Select(l => new MovementRequest(doc.WarehouseId, l.ProductId, -l.BaseQuantity)),
            allowNegative, isReversal: false, ct);
    }
}
