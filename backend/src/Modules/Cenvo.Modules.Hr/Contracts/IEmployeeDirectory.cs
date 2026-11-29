namespace Cenvo.Modules.Hr.Contracts;

/// <summary>Days someone is employed: from the hire date to the leave date (inclusive; open while still working).</summary>
public record EmploymentPeriod(DateOnly HireDate, DateOnly? LeaveDate)
{
    public bool Covers(DateOnly day) => day >= HireDate && (LeaveDate == null || day <= LeaveDate);
}

/// <summary>Work facts about employees for modules that plan or count work (schedule, attendance, payroll).</summary>
public interface IEmployeeDirectory
{
    /// <summary>Department of each employee that has an HR profile; employees without one are missing from the result.</summary>
    Task<Dictionary<Guid, Department>> Departments(IReadOnlyCollection<Guid> employeeIds, CancellationToken ct);

    /// <summary>Employment period of each employee that has an HR profile; employees without one are missing from the result.</summary>
    Task<Dictionary<Guid, EmploymentPeriod>> Employment(IReadOnlyCollection<Guid> employeeIds, CancellationToken ct);
}
