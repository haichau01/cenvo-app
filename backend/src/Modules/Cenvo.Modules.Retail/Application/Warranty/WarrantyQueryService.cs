namespace Cenvo.Modules.Retail.Application.Warranty;

/// <summary>A sold line found by serial, phone or invoice code, with its warranty end date.</summary>
public record WarrantyLookupDto
{
    public required Guid InvoiceId { get; init; }
    public required string InvoiceCode { get; init; }
    public required DateTime IssuedAt { get; init; }
    public string? CustomerName { get; init; }
    public string? CustomerPhone { get; init; }
    public required Guid InvoiceLineId { get; init; }
    public required string ProductName { get; init; }
    public required decimal Quantity { get; init; }
    /// <summary>Serials still with the customer (returned ones are left out).</summary>
    public required List<string> Serials { get; init; }
    public required int WarrantyMonths { get; init; }
    public required DateOnly WarrantyUntil { get; init; }
    public required bool InWarranty { get; init; }
}

public record ClaimDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required string InvoiceCode { get; init; }
    public required string ProductName { get; init; }
    public string? SerialNo { get; init; }
    public string? CustomerName { get; init; }
    public string? CustomerPhone { get; init; }
    public required DateTime ReceivedAt { get; init; }
    public required DateOnly WarrantyUntil { get; init; }
    public required bool InWarranty { get; init; }
    public required string Problem { get; init; }
    public required WarrantyStatus Status { get; init; }
    public string? Resolution { get; init; }
    public DateTime? ReadyAt { get; init; }
    public DateTime? ReturnedAt { get; init; }
    public string? CancelReason { get; init; }
    public required string ReceivedByName { get; init; }
}

public class WarrantyQueryService(AppDbContext db)
{
    private const int MaxLookupRows = 100;

    public async Task<List<WarrantyLookupDto>> Lookup(string q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q)) return [];
        var text = q.Trim().ToUpperInvariant();
        var digits = new string(q.Where(char.IsDigit).ToArray());

        var rows = await (from line in db.Set<RetailInvoiceLine>().AsNoTracking()
                          join invoice in db.Set<RetailInvoice>() on line.InvoiceId equals invoice.Id
                          where invoice.Status == InvoiceStatus.Issued
                                && (line.Serials.Contains(text) || invoice.Code == text
                                    || (digits.Length >= 9 && invoice.CustomerPhone == digits))
                          orderby invoice.IssuedAt descending
                          select new { Line = line, invoice.Code, invoice.IssuedAt, invoice.CustomerName, invoice.CustomerPhone })
            .Take(MaxLookupRows)
            .ToListAsync(ct);

        var today = VnTime.Today;
        return rows.Select(r =>
        {
            var until = WarrantyPeriod.Until(r.IssuedAt, r.Line.WarrantyMonths);
            return new WarrantyLookupDto
            {
                InvoiceId = r.Line.InvoiceId, InvoiceCode = r.Code, IssuedAt = r.IssuedAt, CustomerName = r.CustomerName,
                CustomerPhone = r.CustomerPhone, InvoiceLineId = r.Line.Id, ProductName = r.Line.ProductName,
                Quantity = r.Line.RemainingQuantity, Serials = r.Line.Serials.Except(r.Line.ReturnedSerials).ToList(),
                WarrantyMonths = r.Line.WarrantyMonths, WarrantyUntil = until, InWarranty = WarrantyPeriod.Covers(until, today),
            };
        }).ToList();
    }

    public Task<List<ClaimDto>> Claims(WarrantyStatus? status, CancellationToken ct)
    {
        var claims = db.Set<WarrantyClaim>().AsNoTracking();
        claims = status == null
            ? claims.Where(c => c.Status == WarrantyStatus.Received || c.Status == WarrantyStatus.Ready)
            : claims.Where(c => c.Status == status);
        return claims.OrderByDescending(c => c.ReceivedAt).Take(Limits.MaxListSize)
            .Select(c => new ClaimDto
            {
                Id = c.Id, Code = c.Code, InvoiceCode = c.InvoiceCode, ProductName = c.ProductName, SerialNo = c.SerialNo,
                CustomerName = c.CustomerName, CustomerPhone = c.CustomerPhone, ReceivedAt = c.ReceivedAt,
                WarrantyUntil = c.WarrantyUntil, InWarranty = c.InWarranty, Problem = c.Problem, Status = c.Status,
                Resolution = c.Resolution, ReadyAt = c.ReadyAt, ReturnedAt = c.ReturnedAt, CancelReason = c.CancelReason,
                ReceivedByName = c.ReceivedByName,
            })
            .ToListAsync(ct);
    }
}
