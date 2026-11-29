namespace Cenvo.Modules.Equipment.Domain;

/// <summary>A machine owned by a branch (máy rửa áp lực, máy nén khí, máy pha cà phê...).</summary>
public class Asset : BaseEntity, IBranchScoped
{
    public const int MaxUsefulMonths = 600;
    public const int MaxUsageMinutes = 600;

    public Guid BranchId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Free-text group shown in lists (máy rửa, máy hút bụi...).</summary>
    public string? Category { get; set; }
    public string? SerialNumber { get; set; }
    public string? Supplier { get; set; }
    public DateOnly PurchasedOn { get; set; }
    public decimal PurchasePrice { get; set; }
    /// <summary>Expected value when disposed of; not depreciated.</summary>
    public decimal SalvageValue { get; set; }
    public int UsefulMonths { get; set; }
    public DateOnly? WarrantyUntil { get; set; }
    public AssetStatus Status { get; set; } = AssetStatus.InUse;
    public DateOnly? RetiredOn { get; set; }
    public string? RetireReason { get; set; }
    public string? Note { get; set; }
    /// <summary>Wash services that run this machine, and for how long per vehicle.</summary>
    public List<AssetServiceUsage> Usages { get; set; } = [];

    public bool IsRetired => Status == AssetStatus.Retired;

    public void Update(string code, string name, string? category, string? serialNumber, string? supplier, DateOnly purchasedOn,
        decimal purchasePrice, decimal salvageValue, int usefulMonths, DateOnly? warrantyUntil, string? note, DateOnly today)
    {
        EnsureNotRetired();
        if (string.IsNullOrWhiteSpace(code)) throw new BusinessException(EquipmentErrors.CodeRequired);
        if (string.IsNullOrWhiteSpace(name)) throw new BusinessException(EquipmentErrors.NameRequired);
        if (purchasePrice < 0 || salvageValue < 0 || salvageValue > purchasePrice)
            throw new BusinessException(EquipmentErrors.InvalidPrice);
        if (usefulMonths is < 1 or > MaxUsefulMonths) throw new BusinessException(EquipmentErrors.InvalidUsefulMonths);
        if (purchasedOn > today) throw new BusinessException(EquipmentErrors.PurchaseInFuture);

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Category = Clean(category);
        SerialNumber = Clean(serialNumber);
        Supplier = Clean(supplier);
        PurchasedOn = purchasedOn;
        PurchasePrice = purchasePrice;
        SalvageValue = salvageValue;
        UsefulMonths = usefulMonths;
        WarrantyUntil = warrantyUntil;
        Note = Clean(note);
    }

    public void SetUsages(IReadOnlyCollection<(Guid OfferingId, int Minutes)> usages)
    {
        EnsureNotRetired();
        if (usages.Any(u => u.Minutes < 1 || u.Minutes > MaxUsageMinutes)) throw new BusinessException(EquipmentErrors.InvalidUsageMinutes);
        if (usages.GroupBy(u => u.OfferingId).Any(g => g.Count() > 1)) throw new BusinessException(EquipmentErrors.DuplicateUsage);

        Usages.RemoveAll(u => usages.All(w => w.OfferingId != u.OfferingId));
        foreach (var (offeringId, minutes) in usages)
        {
            var existing = Usages.FirstOrDefault(u => u.OfferingId == offeringId);
            if (existing != null) existing.Minutes = minutes;
            else Usages.Add(new AssetServiceUsage { AssetId = Id, OfferingId = offeringId, Minutes = minutes });
        }
    }

    public void MarkBroken()
    {
        EnsureNotRetired();
        Status = AssetStatus.Broken;
    }

    public void MarkWorking()
    {
        if (!IsRetired) Status = AssetStatus.InUse;
    }

    public void Retire(DateOnly on, string reason, DateOnly today)
    {
        EnsureNotRetired();
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(EquipmentErrors.RetireReasonRequired);
        if (on < PurchasedOn || on > today) throw new BusinessException(EquipmentErrors.RetireBeforePurchase);
        Status = AssetStatus.Retired;
        RetiredOn = on;
        RetireReason = reason.Trim();
    }

    public void EnsureNotRetired()
    {
        if (IsRetired) throw new BusinessException(EquipmentErrors.AssetRetired);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
