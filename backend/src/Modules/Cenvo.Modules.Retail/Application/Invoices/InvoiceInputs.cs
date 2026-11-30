namespace Cenvo.Modules.Retail.Application.Invoices;

/// <summary>A manager typing their own account on the seller's device to approve a price change or a large discount.</summary>
public record ApprovalCredentials(string UserName, string Password);

public record PaymentInput(CashFund Fund, decimal Amount);

/// <param name="Quantity">Base unit.</param>
/// <param name="UnitPrice">Null = the customer's list price; another price needs a manager's approval.</param>
public record InvoiceLineInput(Guid ProductId, decimal Quantity, decimal? UnitPrice, string[]? Serials);

/// <param name="Payments">Money actually kept (change already given back). Less than the total = debt.</param>
public record InvoiceInput(Guid? CustomerId, InvoiceLineInput[] Lines, decimal Discount, PaymentInput[] Payments, string? Note,
    ApprovalCredentials? Approval);

