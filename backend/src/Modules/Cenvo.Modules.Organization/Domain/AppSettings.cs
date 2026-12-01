namespace Cenvo.Modules.Organization.Domain;

/// <summary>Chain-wide settings (one row for the whole chain, not per branch); defaults until the owner saves them.</summary>
public class AppSettings : BaseEntity
{
    public const string DefaultAppName = "Cenvo";
    public const int MaxAppNameLength = 40;
    /// <summary>A logo is a small header image; 512 KB is plenty and keeps the row light.</summary>
    public const int MaxLogoBytes = 512 * 1024;
    /// <summary>Fixed key of the only row, so two first-time saves cannot create two rows.</summary>
    public static readonly Guid SingletonId = new("6f1d6a52-6c1e-4b8e-9a3f-0a5e5e7c0001");

    /// <summary>Name shown in the logo, browser tab and login screen.</summary>
    public string AppName { get; set; } = DefaultAppName;

    /// <summary>PNG/JPEG/WebP bytes (never SVG: it can carry script); null = the default stripes.</summary>
    public byte[]? Logo { get; private set; }
    public string? LogoContentType { get; private set; }
    /// <summary>Bumped on every logo change; part of the logo URL so browsers can cache it forever.</summary>
    public int LogoVersion { get; private set; }

    /// <summary>The chain's one receiving account for VietQR transfers (null = online transfer not offered).</summary>
    public string? BankBin { get; private set; }
    public string? BankAccountNumber { get; private set; }
    /// <summary>Account holder as the bank prints it (upper case, no accents), shown to customers before they pay.</summary>
    public string? BankAccountName { get; private set; }

    public const int MaxBankAccountNameLength = 50;

    public void SetBankAccount(string bin, string accountNumber, string accountName)
    {
        if (VietnamBanks.Find(bin) == null) throw new BusinessException(OrganizationErrors.UnknownBank);
        var number = accountNumber.Replace(" ", "");
        if (number.Length is < 6 or > 19 || !number.All(char.IsAsciiDigit)) throw new BusinessException(OrganizationErrors.InvalidAccountNumber);
        var name = accountName.Trim().ToUpperInvariant();
        if (name.Length is 0 or > MaxBankAccountNameLength) throw new BusinessException(OrganizationErrors.InvalidAccountName);
        BankBin = bin;
        BankAccountNumber = number;
        BankAccountName = name;
    }

    public void RemoveBankAccount()
    {
        BankBin = null;
        BankAccountNumber = null;
        BankAccountName = null;
    }

    public void Rename(string appName)
    {
        var name = appName.Trim();
        if (name.Length is 0 or > MaxAppNameLength) throw new BusinessException(OrganizationErrors.InvalidAppName);
        AppName = name;
    }

    public void SetLogo(byte[] content)
    {
        if (content.Length == 0) throw new BusinessException(OrganizationErrors.NoLogo);
        if (content.Length > MaxLogoBytes) throw new BusinessException(OrganizationErrors.LogoTooLarge);
        var format = ImageFormat.Detect(content.AsSpan(0, Math.Min(content.Length, ImageFormat.HeaderLength)))
            ?? throw new BusinessException(OrganizationErrors.LogoNotImage);
        Logo = content;
        LogoContentType = format.ContentType;
        LogoVersion++;
    }

    public void RemoveLogo()
    {
        Logo = null;
        LogoContentType = null;
        LogoVersion++;
    }
}
