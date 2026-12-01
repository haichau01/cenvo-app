namespace Cenvo.Modules.Organization.Domain;

/// <summary>A bank that accepts VietQR transfers, identified by its NAPAS BIN.</summary>
public record Bank(string Bin, string ShortName);

/// <summary>Banks the owner can pick for the chain's receiving account. Customers' banking apps read the BIN from the QR.</summary>
public static class VietnamBanks
{
    public static readonly IReadOnlyList<Bank> All =
    [
        new("970436", "Vietcombank"),
        new("970415", "VietinBank"),
        new("970418", "BIDV"),
        new("970405", "Agribank"),
        new("970407", "Techcombank"),
        new("970422", "MB Bank"),
        new("970416", "ACB"),
        new("970432", "VPBank"),
        new("970423", "TPBank"),
        new("970403", "Sacombank"),
        new("970441", "VIB"),
        new("970443", "SHB"),
        new("970437", "HDBank"),
        new("970448", "OCB"),
        new("970426", "MSB"),
        new("970431", "Eximbank"),
        new("970440", "SeABank"),
        new("970449", "LPBank"),
        new("970428", "Nam A Bank"),
        new("970409", "Bac A Bank"),
    ];

    public static Bank? Find(string? bin) => All.FirstOrDefault(b => b.Bin == bin);
}
