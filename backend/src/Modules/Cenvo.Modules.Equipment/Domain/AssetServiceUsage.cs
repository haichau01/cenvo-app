namespace Cenvo.Modules.Equipment.Domain;

/// <summary>One wash service runs this machine for a fixed number of minutes per vehicle.</summary>
public class AssetServiceUsage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AssetId { get; set; }
    /// <summary>The car wash service (WashOffering).</summary>
    public Guid OfferingId { get; set; }
    public int Minutes { get; set; }
}
