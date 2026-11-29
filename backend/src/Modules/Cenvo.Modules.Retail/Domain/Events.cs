namespace Cenvo.Modules.Retail.Domain;

/// <summary>A unit (or several) leaving or coming back to stock with the given serials.</summary>
public record RetailStockLine(Guid ProductId, decimal Quantity, IReadOnlyList<string> Serials);

public record RetailInvoiceIssued(Guid InvoiceId, Guid BranchId, string Code, IReadOnlyList<RetailStockLine> Lines) : IDomainEvent;

public record RetailInvoiceCancelled(Guid InvoiceId, string Code, string Reason) : IDomainEvent;

public record SalesReturnPosted(Guid ReturnId, Guid BranchId, string Code, Guid InvoiceId, IReadOnlyList<RetailStockLine> Lines)
    : IDomainEvent;

public record SalesReturnCancelled(Guid ReturnId, string Code, string Reason) : IDomainEvent;
