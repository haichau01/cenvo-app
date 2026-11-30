using System.Net;
using System.Net.Http.Json;
using Cenvo.Modules.CarWash.Domain;

namespace Cenvo.Tests.Integration;

/// <summary>
/// Payroll is chain-wide and months lock in order, so the whole flow is one test on months long before the other tests'
/// data (March and April 2025).
/// </summary>
[Collection(ApiCollection.Name)]
public class PayrollFlowTests(ApiFixture api)
{
    private static readonly DateOnly March = new(2025, 3, 1);
    private static readonly DateOnly April = new(2025, 4, 1);

    private async Task<Guid> BranchId(string name) =>
        (await (await api.LoginAs("admin")).Get("/api/branches")).Arr().First(b => b!.Str("name") == name)!.Id();

    private static DateTime Utc(DateOnly day, int vnHour) => DateTime.SpecifyKind(day.ToDateTime(new TimeOnly(vnHour - 7, 0)), DateTimeKind.Utc);

    [Fact]
    public async Task Locking_snapshots_pay_blocks_back_dating_and_takes_back_commission_of_a_ticket_cancelled_later()
    {
        var admin = await api.LoginAs("admin");
        var manager = await api.LoginAs("quanly1");
        var userName = $"rx{Random.Shared.Next(100000, 999999)}";
        var employeeId = Guid.Parse((await admin.Post("/api/hr/employees", new
        {
            userName, fullName = "Đặng Văn Lương", password = "123456", roles = new[] { "Washer" },
            branchIds = new[] { await BranchId("Cenvo Quận 1") }, department = "CarWash", position = "Rửa xe", hireDate = "2025-01-01",
        })).GetValue<string>());
        await admin.Post($"/api/hr/employees/{employeeId}/salary-rates",
            new { effectiveFrom = March, monthlySalary = 6_200_000, allowance = 310_000, overtimeHourlyRate = 40_000, reason = "Vào làm" });

        // March: two days worked (entered by the manager), one wash, one advance.
        foreach (var day in new[] { new DateOnly(2025, 3, 3), new DateOnly(2025, 3, 4) })
            await manager.Post("/api/attendance/records", new
            {
                employeeId, workDate = day, shiftAssignmentId = (Guid?)null, checkInAt = Utc(day, 8), checkOutAt = Utc(day, 16),
                reason = "Nhập bù",
            });
        await manager.Post("/api/hr/adjustments",
            new { employeeId, kind = "Advance", amount = 100_000, date = new DateOnly(2025, 3, 5), reason = "Ứng tiền xe" });
        var ticket = await Wash(employeeId, completedAt: Utc(new DateOnly(2025, 3, 10), 10)); // 100,000 × 20% → 20,000 to the only washer

        var draft = await admin.Get($"/api/payroll/month?month={March:yyyy-MM-dd}");
        Assert.False(draft["isLocked"]!.GetValue<bool>());
        Assert.Null(draft["lockBlockedReason"]);
        var slip = Slip(draft, employeeId);
        Assert.Equal(2, slip.Dec("paidDays"));
        Assert.Equal(400_000, slip.Dec("basePay")); // 6,200,000 × 2 / 31
        Assert.Equal(20_000, slip.Dec("allowancePay"));
        Assert.Equal(20_000, slip.Dec("commission"));
        Assert.Equal(100_000, slip.Dec("advance"));
        Assert.Equal(340_000, slip.Dec("netPay"));
        Assert.Empty(slip["warnings"]!.Arr());

        // Staff and branch managers never see the payroll.
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync($"/api/payroll/month?month={March:yyyy-MM-dd}")).StatusCode);

        var marchId = Guid.Parse((await admin.Post("/api/payroll/lock", new { month = March })).GetValue<string>());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/payroll/lock", new { month = March })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, // months lock in order: April first
            (await admin.PostAsJsonAsync("/api/payroll/lock", new { month = new DateOnly(2025, 5, 1) })).StatusCode);
        var locked = await admin.Get($"/api/payroll/month?month={March:yyyy-MM-dd}");
        Assert.True(locked["isLocked"]!.GetValue<bool>());
        Assert.Equal(340_000, Slip(locked, employeeId).Dec("netPay"));

        // Net profit takes the locked labour cost (commission and advance left out), split by worked hours.
        var profit = await admin.Get($"/api/reports/profit?from={March:yyyy-MM-dd}&to={March:yyyy-MM-dd}");
        Assert.True(profit["months"]![0]!["payrollLocked"]!.GetValue<bool>());
        var labour = locked["payslips"]!.Arr().Sum(s =>
            s!.Dec("basePay") + s.Dec("allowancePay") + s.Dec("overtimePay") + s.Dec("bonus") - s.Dec("penalty"));
        Assert.Equal(labour, profit["total"]!.Dec("payroll"));
        var q1 = profit["branches"]!.Arr().Single(b => b!.Str("branchName") == "Cenvo Quận 1")!;
        Assert.True(q1["total"]!.Dec("payroll") >= 420_000); // this washer worked only in Quận 1

        // Nothing can be back-dated into the locked month any more.
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PostAsJsonAsync("/api/hr/adjustments",
            new { employeeId, kind = "Bonus", amount = 50_000, date = new DateOnly(2025, 3, 20), reason = "Thưởng" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PostAsJsonAsync("/api/attendance/records", new
        {
            employeeId, workDate = new DateOnly(2025, 3, 6), shiftAssignmentId = (Guid?)null,
            checkInAt = Utc(new DateOnly(2025, 3, 6), 8), checkOutAt = Utc(new DateOnly(2025, 3, 6), 16), reason = "Nhập bù",
        })).StatusCode);

        // The March wash is cancelled after the lock → April takes the commission back, with the ticket code.
        await manager.Post($"/api/carwash/tickets/{ticket}/cancel", new { reason = "Khách khiếu nại, hoàn tiền" });
        var april = Slip(await admin.Get($"/api/payroll/month?month={April:yyyy-MM-dd}"), employeeId);
        Assert.Equal(20_000, april.Dec("commissionReversal"));
        Assert.Equal(-20_000, april.Dec("netPay"));
        var entry = april["entries"]!.Arr().Single()!;
        Assert.Equal("CommissionReversal", entry.Str("kind"));
        Assert.Contains("RX", entry.Str("description"));
        Assert.Contains(april["warnings"]!.Arr(), w => w!.GetValue<string>().Contains("âm"));
        var aprilId = Guid.Parse((await admin.Post("/api/payroll/lock", new { month = April })).GetValue<string>());

        // The person sees their own payslips only.
        var mine = (await (await api.LoginAs(userName)).Get("/api/payroll/mine?year=2025")).Arr();
        Assert.Equal(2, mine.Count);
        Assert.All(mine, p => Assert.Equal(employeeId, p!["payslip"]!.Id("employeeId")));
        Assert.DoesNotContain((await manager.Get("/api/payroll/mine?year=2025")).Arr(), p => p!["payslip"]!.Id("employeeId") == employeeId);

        // Paying; only the latest unpaid lock can be cancelled.
        var marchSlipId = Slip(await admin.Get($"/api/payroll/month?month={March:yyyy-MM-dd}"), employeeId).Id();
        await admin.Post($"/api/payroll/{marchId}/payslips/{marchSlipId}/pay");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"/api/payroll/{marchId}/payslips/{marchSlipId}/pay", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"/api/payroll/{marchId}/cancel", new { reason = "Sai" })).StatusCode);
        await admin.Post($"/api/payroll/{aprilId}/cancel", new { reason = "Chốt nhầm" });
        Assert.False((await admin.Get($"/api/payroll/month?month={April:yyyy-MM-dd}"))["isLocked"]!.GetValue<bool>());
        var year = (await admin.Get("/api/payroll?year=2025")).Arr();
        Assert.Contains(year, p => p!.Id() == aprilId && p!.Str("status") == "Cancelled");
    }

    private static System.Text.Json.Nodes.JsonNode Slip(System.Text.Json.Nodes.JsonNode month, Guid employeeId) =>
        month["payslips"]!.Arr().Single(s => s!.Id("employeeId") == employeeId)!;

    /// <summary>A finished wash by this washer alone, moved back to <paramref name="completedAt"/>.</summary>
    private async Task<Guid> Wash(Guid washerId, DateTime completedAt)
    {
        var cashier = await api.LoginAs("thungan1");
        var offering = (await cashier.Get("/api/carwash/services")).Arr().First(s => s!.Str("code") == "RX-BOT")!.Id();
        var ticket = await cashier.Post("/api/carwash/tickets", new
        {
            plate = $"51L-{Random.Shared.Next(10000, 99999)}", vehicleType = "Sedan",
            services = new[] { new { offeringId = offering, membershipId = (Guid?)null } }, staffIds = new[] { washerId },
        });
        await cashier.Post($"/api/carwash/tickets/{ticket.Id()}/start");
        await cashier.Post($"/api/carwash/tickets/{ticket.Id()}/complete");
        await api.WithDb(async db =>
        {
            var t = await db.Set<WashTicket>().FindAsync(ticket.Id());
            t!.CompletedAt = completedAt;
        });
        return ticket.Id();
    }
}
