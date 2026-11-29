namespace Cenvo.Modules.Equipment.Domain;

/// <summary>
/// Append-only run-time ledger of a machine. The total is the sum of entries (no counter on the asset), so concurrent washes
/// never overwrite each other.
/// </summary>
public class AssetRunEntry : BaseEntity, IBranchScoped
{
    public const int MaxNoteLength = 500;

    public Guid BranchId { get; set; }
    public Guid AssetId { get; set; }
    /// <summary>Negative when taken back.</summary>
    public int Minutes { get; set; }
    public RunSource Source { get; set; }
    /// <summary>The wash ticket for wash entries.</summary>
    public Guid? RefId { get; set; }
    public string? RefCode { get; set; }
    public string? Note { get; set; }
    public DateTime At { get; set; }
}
