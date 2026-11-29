namespace Cenvo.Modules.Retail.Domain;

public enum InvoiceStatus { Issued = 1, Cancelled = 2 }

/// <summary>Where the money is kept. Each branch has one fund of each kind.</summary>
public enum CashFund { Cash = 1, Bank = 2 }

public enum CashDirection { In = 1, Out = 2 }

public enum CashCategory
{
    /// <summary>Paid when the invoice was issued.</summary>
    Sale = 1,
    /// <summary>A customer pays off earlier invoices.</summary>
    DebtCollection = 2,
    /// <summary>Money given back for returned goods.</summary>
    Refund = 3,
    SupplierPayment = 4,
    OtherIncome = 5,
    OtherExpense = 6,
}

public enum WarrantyStatus
{
    Received = 1,
    /// <summary>Repaired or replaced, waiting for the customer.</summary>
    Ready = 2,
    Returned = 3,
    Cancelled = 4,
}
