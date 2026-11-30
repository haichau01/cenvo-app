using Cenvo.Modules.Retail.Application.Invoices;

namespace Cenvo.Modules.Retail.Application.Warranty;

public record ClaimInput(Guid InvoiceLineId, string? SerialNo, string Problem);
public record ResolutionInput(string Resolution);

/// <summary>Warranty claims: take a sold unit in, record the fix, hand it back.</summary>
public class WarrantyService(AppDbContext db, IDocumentNumberGenerator numbers, ICurrentUser user)
{
    public async Task<Guid> Receive(ClaimInput input, CancellationToken ct)
    {
        var invoice = await db.Set<RetailInvoice>().Include(i => i.Lines)
                          .FirstOrDefaultAsync(i => i.Lines.Any(l => l.Id == input.InvoiceLineId), ct)
                      ?? throw new NotFoundException("dòng hóa đơn", input.InvoiceLineId);
        invoice.EnsureIssued();
        var line = invoice.Lines.First(l => l.Id == input.InvoiceLineId);
        var serial = InvoiceService.NormalizeSerials(input.SerialNo == null ? [] : [input.SerialNo]).FirstOrDefault();

        var now = DateTime.UtcNow;
        var code = await numbers.Next(invoice.BranchId, WarrantyClaim.CodePrefix, now, ct);
        var claim = WarrantyClaim.Receive(invoice, line, serial, code, now, input.Problem, user.FullName);
        db.Add(claim);
        await db.SaveChangesAsync(ct);
        return claim.Id;
    }

    public Task MarkReady(Guid id, string resolution, CancellationToken ct) =>
        Change(id, c => c.MarkReady(resolution, DateTime.UtcNow), ct);

    public Task MarkReturned(Guid id, CancellationToken ct) => Change(id, c => c.MarkReturned(DateTime.UtcNow), ct);

    public Task Cancel(Guid id, string reason, CancellationToken ct) => Change(id, c => c.Cancel(reason), ct);

    private async Task Change(Guid id, Action<WarrantyClaim> change, CancellationToken ct)
    {
        var claim = await db.Set<WarrantyClaim>().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("phiếu bảo hành", id);
        change(claim);
        await db.SaveChangesAsync(ct);
    }
}
