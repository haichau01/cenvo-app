namespace Cenvo.Modules.Equipment.Domain;

public enum AssetStatus
{
    InUse = 1,
    /// <summary>An open repair stopped the machine.</summary>
    Broken = 2,
    /// <summary>Disposed of / sold (thanh lý): no more washes, works or depreciation.</summary>
    Retired = 3,
}

public enum WorkKind
{
    Maintenance = 1,
    Repair = 2,
}

public enum WorkStatus
{
    Reported = 1,
    InProgress = 2,
    Done = 3,
    Cancelled = 4,
}

public enum RunSource
{
    /// <summary>Added when a wash using the machine is completed.</summary>
    Wash = 1,
    /// <summary>Taken back when a completed wash is cancelled.</summary>
    WashCancelled = 2,
    /// <summary>Opening reading or a correction from the machine's hour meter.</summary>
    Manual = 3,
}

public enum MaintenanceDue
{
    Ok = 1,
    DueSoon = 2,
    Overdue = 3,
}
