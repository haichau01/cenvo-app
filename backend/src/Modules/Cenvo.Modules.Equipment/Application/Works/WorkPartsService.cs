namespace Cenvo.Modules.Equipment.Application.Works;

/// <summary>Takes a job's spare parts out of stock (internal-use issue) and prices them at the moving-average cost.</summary>
public class WorkPartsService(IUnitConverterFactory converters, IInternalStockIssuer stock)
{
    public async Task<List<AssetWorkPart>> Issue(AssetWork work, PartInput[] parts, CancellationToken ct)
    {
        if (parts.Length == 0) return [];
        if (parts.Any(p => p.Quantity <= 0)) throw new BusinessException(EquipmentErrors.PartQuantityMustBePositive);

        var converter = await converters.Create(parts.Select(p => p.ProductId), ct);
        var lines = parts.Select(p => (Input: p, Base: converter.ToBase(p.ProductId, p.UnitId, p.Quantity))).ToList();
        var costs = (await stock.IssueForUse(work.BranchId, AssetWork.StockRefType, work.Id, work.Code,
                lines.Select(l => new SaleIssueLine(l.Input.ProductId, l.Base)), ct))
            .ToDictionary(c => c.ProductId, c => c.BaseUnitCost);

        // Products that do not track stock are kept on the job at zero cost (their cost goes in the labour/other amount).
        return lines.Select(l => AssetWorkPart.Create(l.Input.ProductId, converter.Product(l.Input.ProductId).Name, l.Input.UnitId,
            l.Input.Quantity, l.Base, costs.GetValueOrDefault(l.Input.ProductId))).ToList();
    }

    public Task Return(AssetWork work, CancellationToken ct) =>
        stock.CancelByRef(AssetWork.StockRefType, work.Id, $"Hủy phiếu {work.Code}: {work.CancelReason}", ct);
}
