namespace Cenvo.Modules.Organization.Application.Settings;

/// <summary>Reads and saves the chain-wide app settings (single row).</summary>
public class AppSettingsService(AppDbContext db)
{
    public const string LogoPath = "/api/app-settings/logo";

    public async Task<AppSettingsDto> Get(CancellationToken ct)
    {
        // Project only the small columns: the logo bytes are served by their own (cacheable) endpoint.
        var row = await Current().AsNoTracking()
            .Select(s => new { s.AppName, HasLogo = s.Logo != null, s.LogoVersion })
            .FirstOrDefaultAsync(ct);
        return new AppSettingsDto(
            AppName: row?.AppName ?? AppSettings.DefaultAppName,
            MaxAppNameLength: AppSettings.MaxAppNameLength,
            LogoUrl: row is { HasLogo: true } ? $"{LogoPath}?v={row.LogoVersion}" : null,
            MaxLogoBytes: AppSettings.MaxLogoBytes);
    }

    public async Task Save(AppSettingsInput input, CancellationToken ct)
    {
        var settings = await LoadOrCreate(ct);
        settings.Rename(input.AppName ?? "");
        await db.SaveChangesAsync(ct);
    }

    public async Task<LogoFile> OpenLogo(CancellationToken ct)
    {
        var logo = await Current().AsNoTracking()
            .Where(s => s.Logo != null)
            .Select(s => new LogoFile(s.Logo!, s.LogoContentType!))
            .FirstOrDefaultAsync(ct);
        return logo ?? throw new NotFoundException("logo", AppSettings.SingletonId);
    }

    public async Task UploadLogo(Stream content, long length, CancellationToken ct)
    {
        if (length <= 0) throw new BusinessException(OrganizationErrors.NoLogo);
        if (length > AppSettings.MaxLogoBytes) throw new BusinessException(OrganizationErrors.LogoTooLarge);
        using var buffer = new MemoryStream((int)length);
        await content.CopyToAsync(buffer, ct);

        var settings = await LoadOrCreate(ct);
        settings.SetLogo(buffer.ToArray());
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveLogo(CancellationToken ct)
    {
        var settings = await db.Set<AppSettings>().FindAsync([AppSettings.SingletonId], ct);
        if (settings?.Logo == null) return;
        settings.RemoveLogo();
        await db.SaveChangesAsync(ct);
    }

    private IQueryable<AppSettings> Current() => db.Set<AppSettings>().Where(s => s.Id == AppSettings.SingletonId);

    private async Task<AppSettings> LoadOrCreate(CancellationToken ct) =>
        await db.Set<AppSettings>().FindAsync([AppSettings.SingletonId], ct)
        ?? db.Add(new AppSettings { Id = AppSettings.SingletonId }).Entity;
}
