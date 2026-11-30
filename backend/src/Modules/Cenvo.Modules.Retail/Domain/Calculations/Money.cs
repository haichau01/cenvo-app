namespace Cenvo.Modules.Retail.Domain.Calculations;

/// <summary>Invoice money rules, pure. All results are whole VND.</summary>
public static class Money
{
    /// <summary>A cashier may discount up to this share of the goods total alone.</summary>
    public const decimal CashierMaxDiscountPercent = 10m;

    public static decimal Vnd(decimal amount) => Math.Round(amount, 0, MidpointRounding.AwayFromZero);

    public static bool IsWholeVnd(decimal amount) => amount == decimal.Truncate(amount);

    public static bool DiscountNeedsApproval(decimal subtotal, decimal discount) =>
        discount > 0 && discount * 100 > subtotal * CashierMaxDiscountPercent;

    /// <summary>
    /// Value given back for <paramref name="quantity"/> returned units: their price minus their share of the invoice
    /// discount (spread in proportion to line value).
    /// </summary>
    public static decimal ReturnValue(decimal unitPrice, decimal quantity, decimal subtotal, decimal discount)
    {
        var gross = unitPrice * quantity;
        var discountShare = subtotal == 0 ? 0 : gross * discount / subtotal;
        return Vnd(gross - discountShare);
    }

    /// <summary>Spreads a payment over debts, oldest first. The caller checks the amount does not exceed the total due.</summary>
    public static List<(Guid Id, decimal Amount)> AllocateOldestFirst(decimal amount, IEnumerable<(Guid Id, decimal Due)> debts)
    {
        var result = new List<(Guid, decimal)>();
        foreach (var (id, due) in debts)
        {
            if (amount <= 0) break;
            if (due <= 0) continue;
            var part = Math.Min(due, amount);
            result.Add((id, part));
            amount -= part;
        }
        return result;
    }
}
