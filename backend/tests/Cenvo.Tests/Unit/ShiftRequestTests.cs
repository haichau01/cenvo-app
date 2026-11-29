using Cenvo.Modules.Attendance.Domain.Calculations;
using Cenvo.Modules.Hr.Contracts;
using Cenvo.Modules.Organization.Contracts;
using Cenvo.Modules.Schedule.Contracts;
using Cenvo.Modules.Schedule.Domain;
using Cenvo.Modules.Schedule.Domain.Calculations;
using Cenvo.SharedKernel;

namespace Cenvo.Tests.Unit;

public class ShiftRequestTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 3, 0, 0, DateTimeKind.Utc);
    private static readonly Reviewer Manager = new(Guid.NewGuid(), "Quản lý", IsOwner: false);

    private static ShiftAssignment Shift(Guid employeeId, double hoursFromNow, int minutes = 240) => new()
    {
        BranchId = Guid.NewGuid(), EmployeeId = employeeId, EmployeeName = "An", Date = DateOnly.FromDateTime(Now.AddHours(hoursFromNow)),
        ShiftName = "Sáng", StartsAt = Now.AddHours(hoursFromNow), EndsAt = Now.AddHours(hoursFromNow).AddMinutes(minutes), Minutes = minutes,
    };

    [Theory]
    [InlineData(2026, 2026, 3, 10)] // hired in March: 10 of 12 months
    [InlineData(2026, 2025, 7, 12)] // hired an earlier year: the full year
    [InlineData(2026, 2026, 12, 1)]
    [InlineData(2025, 2026, 1, 0)] // not employed yet that year
    public void Annual_leave_is_pro_rated_by_months_in_the_hire_year(int year, int hireYear, int hireMonth, int days) =>
        Assert.Equal(days * LeaveAllowance.MinutesPerDay,
            LeaveAllowance.EntitledMinutes(new EmploymentPeriod(new DateOnly(hireYear, hireMonth, 15), null, 12), year));

    [Fact]
    public void Rounding_down_and_no_profile_give_whole_days_or_none()
    {
        Assert.Equal(5 * 480, LeaveAllowance.EntitledMinutes(new EmploymentPeriod(new DateOnly(2026, 8, 1), null, 14), 2026)); // 14×5/12 = 5.8
        Assert.Equal(0, LeaveAllowance.EntitledMinutes(null, 2026));
    }

    [Fact]
    public void Leave_must_be_sent_ahead_and_not_on_a_holiday()
    {
        var me = Guid.NewGuid();
        Assert.Throws<BusinessException>(() => LeaveRequest.For(Shift(me, 10), "Ốm", isHoliday: false, Now, leadHours: 24));
        Assert.Throws<BusinessException>(() => LeaveRequest.For(Shift(me, 48), "Lễ", isHoliday: true, Now, leadHours: 24));
        Assert.Throws<BusinessException>(() => LeaveRequest.For(Shift(me, 48), " ", isHoliday: false, Now, leadHours: 24));
        Assert.Equal(240, LeaveRequest.For(Shift(me, 10), "Ốm", isHoliday: false, Now, leadHours: 0).Minutes);
    }

    [Fact]
    public void Leave_is_paid_only_when_the_allowance_covers_the_whole_shift()
    {
        var me = Guid.NewGuid();
        var covered = LeaveRequest.For(Shift(me, 48, minutes: 480), "Việc nhà", false, Now, 24);
        covered.Approve(Manager, paidMinutesLeft: 480, Now);
        Assert.True(covered.IsPaid);

        var short_ = LeaveRequest.For(Shift(me, 48, minutes: 480), "Việc nhà", false, Now, 24);
        short_.Approve(Manager, paidMinutesLeft: 240, Now);
        Assert.Equal(RequestStatus.Approved, short_.Status);
        Assert.False(short_.IsPaid);
        Assert.Throws<BusinessException>(() => short_.Withdraw());
    }

    [Fact]
    public void Nobody_but_the_owner_decides_their_own_request()
    {
        var leave = LeaveRequest.For(Shift(Manager.UserId, 48), "Đi khám", false, Now, 24);
        Assert.Throws<BusinessException>(() => leave.Approve(Manager, 10_000, Now));
        leave.Approve(Manager with { IsOwner = true }, 10_000, Now);
        Assert.Equal(RequestStatus.Approved, leave.Status);
    }

    [Fact]
    public void A_swap_needs_the_colleague_then_the_manager()
    {
        var a = Guid.NewGuid();
        var b = new StaffMember(Guid.NewGuid(), "Bình");
        var mine = Shift(a, 48);
        var theirs = Shift(b.UserId, 72);
        theirs.BranchId = mine.BranchId;

        var swap = ShiftSwap.Propose(mine, b, theirs, null, Now, 24);
        Assert.Throws<BusinessException>(() => swap.Approve(Manager, Now)); // colleague first
        Assert.Throws<BusinessException>(() => swap.Accept(a)); // only the colleague answers
        swap.Accept(b.UserId);
        Assert.Equal(SwapStatus.AwaitingManager, swap.Status);
        Assert.Throws<BusinessException>(() => swap.Reject(Manager, "", Now));
        swap.Approve(Manager, Now);
        Assert.Equal(SwapStatus.Approved, swap.Status);
    }

    [Fact]
    public void A_swap_refuses_oneself_another_branch_and_late_shifts()
    {
        var a = Guid.NewGuid();
        var mine = Shift(a, 48);
        Assert.Throws<BusinessException>(() => ShiftSwap.Propose(mine, new StaffMember(a, "An"), null, null, Now, 24));
        var b = new StaffMember(Guid.NewGuid(), "Bình");
        Assert.Throws<BusinessException>(() => ShiftSwap.Propose(mine, b, Shift(b.UserId, 72), null, Now, 24)); // other branch
        Assert.Throws<BusinessException>(() => ShiftSwap.Propose(Shift(a, 5), b, null, null, Now, 24));
    }

    [Fact]
    public void Availability_is_a_whole_day_or_a_time_range_within_five_weeks()
    {
        var today = new DateOnly(2026, 11, 29);
        var entry = Availability.For(Guid.NewGuid(), today.AddDays(3));
        entry.Set(null, null, "Rảnh cả ngày", today);
        entry.Set(new TimeOnly(8, 0), new TimeOnly(12, 0), null, today);
        Assert.Throws<BusinessException>(() => entry.Set(new TimeOnly(8, 0), null, null, today));
        Assert.Throws<BusinessException>(() => entry.Set(new TimeOnly(12, 0), new TimeOnly(8, 0), null, today));
        Assert.Throws<BusinessException>(() => Availability.For(Guid.NewGuid(), today.AddDays(40)).Set(null, null, null, today));
    }

    [Fact]
    public void Paid_leave_counts_as_a_day_unless_worked_or_a_holiday()
    {
        var me = Guid.NewGuid();
        var worked = new DateOnly(2026, 9, 10);
        var holiday = new DateOnly(2026, 9, 2);
        var leaves = new List<RosterLeave>
        {
            new(me, "An", new DateOnly(2026, 9, 11), IsPaid: true),
            new(me, "An", new DateOnly(2026, 9, 11), IsPaid: true), // two shifts the same day: one day
            new(me, "An", worked, IsPaid: true),
            new(me, "An", holiday, IsPaid: true),
            new(me, "An", new DateOnly(2026, 9, 12), IsPaid: false),
        };
        var punches = new[]
        {
            new PunchFact(worked, Guid.NewGuid(), Counts: true, Pending: false, Forgotten: false, WorkedMinutes: 480, LateMinutes: 0,
                EarlyLeaveMinutes: 0, ProposedOvertimeMinutes: 0, OvertimeApprovedMinutes: null),
        };

        var totals = Timesheet.Calculate(punches, [], new Dictionary<DateOnly, decimal> { [holiday] = 3m }, leaves: leaves);
        Assert.Equal(1, totals.PaidLeaveDays);
        Assert.Equal(1, totals.UnpaidLeaveShifts);
        Assert.Equal(1 + 1 + 1, totals.PaidDays); // worked day + holiday off + one leave day
    }
}
