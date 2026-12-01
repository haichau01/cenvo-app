namespace Cenvo.Modules.Organization.Application.Settings;

public record BankOptionDto(string Bin, string ShortName);
public record BankAccountDto(string? Bin, string? Number, string? HolderName, BankOptionDto[] Banks);
public record BankAccountInput(string Bin, string Number, string HolderName);

/// <summary>The chain's single receiving account (owner only). Other modules read it through <see cref="IPaymentAccount"/>.</summary>
public class BankAccountService(AppDbContext db) : IPaymentAccount
{
    public async Task<BankAccountDto> Get(CancellationToken ct)
    {
        var row = await Settings().AsNoTracking()
            .Select(s => new { s.BankBin, s.BankAccountNumber, s.BankAccountName })
            .FirstOrDefaultAsync(ct);
        var banks = VietnamBanks.All.Select(b => new BankOptionDto(b.Bin, b.ShortName)).ToArray();
        return new BankAccountDto(row?.BankBin, row?.BankAccountNumber, row?.BankAccountName, banks);
    }

    public async Task Save(BankAccountInput input, CancellationToken ct)
    {
        var settings = await db.Set<AppSettings>().FindAsync([AppSettings.SingletonId], ct)
                       ?? db.Add(new AppSettings { Id = AppSettings.SingletonId }).Entity;
        settings.SetBankAccount(input.Bin, input.Number, input.HolderName);
        await db.SaveChangesAsync(ct);
    }

    public async Task Remove(CancellationToken ct)
    {
        var settings = await db.Set<AppSettings>().FindAsync([AppSettings.SingletonId], ct);
        if (settings?.BankBin == null) return;
        settings.RemoveBankAccount();
        await db.SaveChangesAsync(ct);
    }

    public async Task<BankAccount?> Current(CancellationToken ct)
    {
        var row = await Settings().AsNoTracking()
            .Where(s => s.BankBin != null)
            .Select(s => new { s.BankBin, s.BankAccountNumber, s.BankAccountName })
            .FirstOrDefaultAsync(ct);
        var bank = VietnamBanks.Find(row?.BankBin);
        return row == null || bank == null ? null : new BankAccount(bank.Bin, bank.ShortName, row.BankAccountNumber!, row.BankAccountName!);
    }

    private IQueryable<AppSettings> Settings() => db.Set<AppSettings>().Where(s => s.Id == AppSettings.SingletonId);
}
