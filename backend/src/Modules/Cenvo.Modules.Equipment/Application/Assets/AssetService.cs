namespace Cenvo.Modules.Equipment.Application.Assets;

/// <summary>Machine records: create, edit, retire, hour-meter readings, which wash services run it.</summary>
public class AssetService(AppDbContext db)
{
    public async Task<Guid> Create(AssetInput input, CancellationToken ct)
    {
        await EnsureCodeFree(input.Code, null, ct);
        var asset = new Asset();
        asset.Update(input.Code, input.Name, input.Category, input.SerialNumber, input.Supplier, input.PurchasedOn,
            input.PurchasePrice, input.SalvageValue, input.UsefulMonths, input.WarrantyUntil, input.Note, VnTime.Today);
        db.Add(asset);
        if (input.OpeningRunHours is { } hours and not 0) AddReading(asset, 0, hours, "Số giờ ban đầu");
        await db.SaveChangesAsync(ct);
        return asset.Id;
    }

    public async Task Update(Guid id, AssetInput input, CancellationToken ct)
    {
        await EnsureCodeFree(input.Code, id, ct);
        var asset = await db.LoadAsset(id, ct);
        asset.Update(input.Code, input.Name, input.Category, input.SerialNumber, input.Supplier, input.PurchasedOn,
            input.PurchasePrice, input.SalvageValue, input.UsefulMonths, input.WarrantyUntil, input.Note, VnTime.Today);
        await db.SaveChangesAsync(ct);
    }

    public async Task Retire(Guid id, RetireInput input, CancellationToken ct)
    {
        var asset = await db.LoadAsset(id, ct);
        if (await db.Set<AssetWork>().AnyAsync(w => w.AssetId == id && (w.Status == WorkStatus.Reported || w.Status == WorkStatus.InProgress), ct))
            throw new BusinessException(EquipmentErrors.RetireHasOpenWork);
        asset.Retire(input.RetiredOn, input.Reason, VnTime.Today);
        await db.SaveChangesAsync(ct);
    }

    public async Task SetRunReading(Guid id, RunReadingInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Note)) throw new BusinessException(EquipmentErrors.RunNoteRequired);
        var asset = await db.LoadAsset(id, ct);
        asset.EnsureNotRetired();
        AddReading(asset, await db.RunMinutes(id, ct), input.RunHours, input.Note.Trim());
        await db.SaveChangesAsync(ct);
    }

    public async Task SetUsages(Guid id, UsageInput[] usages, CancellationToken ct)
    {
        var asset = await db.LoadAsset(id, ct);
        var offeringIds = usages.Select(u => u.OfferingId).Distinct().ToList();
        var known = await db.Set<CarWash.Domain.WashOffering>().CountAsync(o => offeringIds.Contains(o.Id), ct);
        if (known != offeringIds.Count) throw new NotFoundException("dịch vụ rửa xe", offeringIds.First());
        asset.SetUsages(usages.Select(u => (u.OfferingId, u.Minutes)).ToList());
        await db.SaveChangesAsync(ct);
    }

    private void AddReading(Asset asset, long currentMinutes, decimal hours, string note)
    {
        if (hours < 0) throw new BusinessException(EquipmentErrors.InvalidRunHours);
        var delta = (int)Math.Round(hours * AssetQueries.MinutesPerHour) - currentMinutes;
        if (delta == 0) return;
        db.Add(new AssetRunEntry
        {
            BranchId = asset.BranchId, AssetId = asset.Id, Minutes = (int)delta, Source = RunSource.Manual, Note = note,
            At = DateTime.UtcNow,
        });
    }

    private async Task EnsureCodeFree(string code, Guid? id, CancellationToken ct)
    {
        var normalized = code.Trim().ToUpperInvariant();
        if (await db.Set<Asset>().AnyAsync(a => a.Code == normalized && a.Id != id, ct))
            throw new BusinessException(EquipmentErrors.CodeTaken);
    }
}
