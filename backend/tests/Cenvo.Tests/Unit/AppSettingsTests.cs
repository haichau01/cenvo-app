using Cenvo.Modules.Organization.Domain;
using Cenvo.SharedKernel;

namespace Cenvo.Tests.Unit;

public class AppSettingsTests
{
    [Fact]
    public void Rename_trims_the_name()
    {
        var settings = new AppSettings();
        settings.Rename("  Cà phê Gió  ");
        Assert.Equal("Cà phê Gió", settings.AppName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_rejects_blank_names(string name) =>
        Assert.Throws<BusinessException>(() => new AppSettings().Rename(name));

    [Fact]
    public void Rename_rejects_names_longer_than_the_limit() =>
        Assert.Throws<BusinessException>(() => new AppSettings().Rename(new string('a', AppSettings.MaxAppNameLength + 1)));

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3];

    [Fact]
    public void SetLogo_keeps_the_detected_type_and_bumps_the_version()
    {
        var settings = new AppSettings();
        settings.SetLogo(Png);
        Assert.Equal("image/png", settings.LogoContentType);
        Assert.Equal(1, settings.LogoVersion);

        settings.RemoveLogo();
        Assert.Null(settings.Logo);
        Assert.Equal(2, settings.LogoVersion);
    }

    [Fact]
    public void SetLogo_rejects_non_images_such_as_svg() =>
        Assert.Throws<BusinessException>(() => new AppSettings().SetLogo("<svg onload=alert(1)>"u8.ToArray()));

    [Fact]
    public void SetLogo_rejects_files_over_the_limit()
    {
        var big = new byte[AppSettings.MaxLogoBytes + 1];
        Png.CopyTo(big, 0);
        Assert.Throws<BusinessException>(() => new AppSettings().SetLogo(big));
    }
}
