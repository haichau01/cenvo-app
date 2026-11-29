namespace Cenvo.Modules.Retail.Application.Invoices;

public record InvoiceFilter(DateOnly? From, DateOnly? To, string? Q, Guid? CustomerId, InvoiceStatus? Status, bool? OwingOnly);

public record InvoiceSummaryDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required DateTime IssuedAt { get; init; }
    public required InvoiceStatus Status { get; init; }
    public string? CustomerName { get; init; }
    public string? CustomerPhone { get; init; }
    public string? GroupName { get; init; }
    public required string SellerName { get; init; }
    public required decimal Total { get; init; }
    public required decimal Returned { get; init; }
    public required decimal Paid { get; init; }
    public required decimal Due { get; init; }
}

public record InvoiceLineDto
{
    public required Guid Id { get; init; }
    public required Guid ProductId { get; init; }
    public required string ProductCode { get; init; }
    public required string ProductName { get; init; }
    public required string UnitName { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal ListPrice { get; init; }
    public required decimal UnitPrice { get; init; }
    public required decimal Amount { get; init; }
    public required int WarrantyMonths { get; init; }
    public required DateOnly WarrantyUntil { get; init; }
    public required List<string> Serials { get; init; }
    public required decimal ReturnedQuantity { get; init; }
    public required List<string> ReturnedSerials { get; init; }
}

public record InvoicePaymentDto
{
    public required Guid EntryId { get; init; }
    public required string Code { get; init; }
    public required DateTime At { get; init; }
    public required CashFund Fund { get; init; }
    public required CashCategory Category { get; init; }
    /// <summary>Negative for refunds.</summary>
    public required decimal Amount { get; init; }
}

public record InvoiceReturnDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required DateTime At { get; init; }
    public required string Reason { get; init; }
    public required decimal Total { get; init; }
    public required decimal Refund { get; init; }
    public required DocumentStatus Status { get; init; }
}

public record InvoiceDetailDto
{
    public required InvoiceSummaryDto Header { get; init; }
    public required decimal Subtotal { get; init; }
    public required decimal Discount { get; init; }
    public string? Note { get; init; }
    public string? ApprovedByName { get; init; }
    public string? CancelReason { get; init; }
    public required List<InvoiceLineDto> Lines { get; init; }
    public required List<InvoicePaymentDto> Payments { get; init; }
    public required List<InvoiceReturnDto> Returns { get; init; }
    /// <summary>Printed on the invoice.</summary>
    public BranchContact? Branch { get; init; }
}
