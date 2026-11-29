namespace Cenvo.Modules.Retail.Domain;

/// <summary>
/// Appliance customer (separate from car wash customers), shared by every branch and identified by phone number.
/// Debt is counted per branch: each branch collects what it sold.
/// </summary>
public class RetailCustomer : BaseEntity, ISoftDelete
{
    /// <summary>Digits only; unique among customers that are not deleted.</summary>
    public string Phone { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid? GroupId { get; set; }
    public string? Address { get; set; }
    public string? TaxCode { get; set; }
    /// <summary>Most the customer may owe one branch. 0 = must pay in full.</summary>
    public decimal CreditLimit { get; set; }
    public string? Note { get; set; }
    public bool IsDeleted { get; set; }

    /// <param name="phone">Already normalized.</param>
    public void Update(string name, string? phone, Guid? groupId, string? address, string? taxCode, decimal creditLimit, string? note)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new BusinessException(RetailErrors.CustomerNameRequired);
        if (string.IsNullOrWhiteSpace(phone)) throw new BusinessException(RetailErrors.CustomerPhoneRequired);
        if (creditLimit < 0) throw new BusinessException(RetailErrors.InvalidCreditLimit);
        Name = name.Trim();
        Phone = phone;
        GroupId = groupId;
        Address = Clean(address);
        TaxCode = Clean(taxCode);
        CreditLimit = Money.Vnd(creditLimit);
        Note = Clean(note);
    }

    /// <summary>Checks the debt this branch would carry after a sale.</summary>
    public void EnsureCredit(decimal debtAfter)
    {
        if (debtAfter > CreditLimit) throw new BusinessException(RetailErrors.CreditLimitExceeded(CreditLimit, debtAfter));
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
