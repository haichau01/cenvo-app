namespace Cenvo.Modules.Organization.Application.Settings;

/// <param name="LogoUrl">Versioned URL of the uploaded logo; null = default stripes.</param>
public record AppSettingsDto(string AppName, int MaxAppNameLength, string? LogoUrl, int MaxLogoBytes);

public record AppSettingsInput(string AppName);

public record LogoFile(byte[] Content, string ContentType);
