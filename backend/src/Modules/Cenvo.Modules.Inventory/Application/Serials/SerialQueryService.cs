namespace Cenvo.Modules.Inventory.Application.Serials;

public record SerialFilter(Guid? ProductId, Guid? WarehouseId, SerialStatus? Status, string? Q);

public record SerialDto
{
    public required Guid Id { get; init; }
    public required Guid ProductId { get; init; }
    public required string ProductName { get; init; }
    public required string SerialNo { get; init; }
    public required SerialStatus Status { get; init; }
    public Guid? WarehouseId { get; init; }
    public string? WarehouseName { get; init; }
    public required string LastDocumentCode { get; init; }
}

public record SerialEventDto
{
    public required string DocumentCode { get; init; }
    public required DateTime At { get; init; }
    public required SerialStatus FromStatus { get; init; }
    public required SerialStatus ToStatus { get; init; }
    public required bool IsReverted { get; init; }
}

/// <summary>Serial-tracked units held by the current branch (picker when selling or moving goods, lookup).</summary>
public class SerialQueryService(AppDbContext db)
{
    public Task<List<SerialDto>> List(SerialFilter filter, CancellationToken ct)
    {
        var serials = db.Set<StockSerial>().AsNoTracking();
        if (filter.ProductId != null) serials = serials.Where(s => s.ProductId == filter.ProductId);
        if (filter.WarehouseId != null) serials = serials.Where(s => s.WarehouseId == filter.WarehouseId);
        if (filter.Status != null) serials = serials.Where(s => s.Status == filter.Status);
        if (!string.IsNullOrWhiteSpace(filter.Q)) serials = serials.Where(s => s.SerialNo.Contains(StockSerial.Normalize(filter.Q)));

        return (from serial in serials
                join product in db.Set<Product>() on serial.ProductId equals product.Id
                join warehouse in db.Set<Warehouse>() on serial.WarehouseId equals (Guid?)warehouse.Id into held
                from warehouse in held.DefaultIfEmpty()
                orderby product.Name, serial.SerialNo
                select new SerialDto
                {
                    Id = serial.Id, ProductId = serial.ProductId, ProductName = product.Name, SerialNo = serial.SerialNo,
                    Status = serial.Status, WarehouseId = serial.WarehouseId, WarehouseName = warehouse.Name,
                    LastDocumentCode = serial.LastDocumentCode,
                })
            .Take(Limits.MaxListSize)
            .ToListAsync(ct);
    }

    public async Task<List<SerialEventDto>> History(Guid serialId, CancellationToken ct)
    {
        if (!await db.Set<StockSerial>().AnyAsync(s => s.Id == serialId, ct)) throw new NotFoundException("serial", serialId);
        return await db.Set<StockSerialEvent>().AsNoTracking()
            .Where(e => e.SerialId == serialId)
            .OrderBy(e => e.Sequence)
            .Select(e => new SerialEventDto
            {
                DocumentCode = e.DocumentCode, At = e.At, FromStatus = e.FromStatus, ToStatus = e.ToStatus, IsReverted = e.IsReverted,
            })
            .ToListAsync(ct);
    }
}
