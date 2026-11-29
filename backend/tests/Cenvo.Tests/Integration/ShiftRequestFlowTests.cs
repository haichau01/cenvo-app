using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class ShiftRequestFlowTests(ApiFixture api)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));

    private async Task<Guid> BranchId(string name) =>
        (await (await api.LoginAs("admin")).Get("/api/branches")).Arr().First(b => b!.Str("name") == name)!.Id();

    /// <summary>A new car wash worker at Quận 1 (tests sharing the database never meet).</summary>
    private async Task<(Guid Id, HttpClient Client)> NewWasher(string fullName)
    {
        var userName = $"yc{Random.Shared.Next(100000, 999999)}";
        var id = Guid.Parse((await (await api.LoginAs("admin")).Post("/api/hr/employees", new
        {
            userName, fullName, password = "123456", roles = new[] { "Washer" }, branchIds = new[] { await BranchId("Cenvo Quận 1") },
            department = "CarWash", position = "Rửa xe", hireDate = "2025-01-01",
        })).GetValue<string>());
        return (id, await api.LoginAs(userName));
    }

    private static async Task<Guid> Template(HttpClient manager) =>
        Guid.Parse((await manager.Post("/api/schedule/templates", new
        {
            name = $"Thử {Random.Shared.Next(1000, 9999)}", startTime = "07:00", endTime = "11:00", sortOrder = 9, isActive = true,
            needs = new[] { new { department = "CarWash", minStaff = 2 } },
        })).GetValue<string>());

    private static async Task<List<JsonNode>> MyShifts(HttpClient c, DateOnly from, DateOnly to) =>
        (await c.Get($"/api/schedule/mine?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}")).Arr().Select(s => s!).ToList();

    [Fact]
    public async Task Claim_swap_and_leave_go_through_the_colleague_and_the_manager_into_the_schedule_and_timesheet()
    {
        var manager = await api.LoginAs("quanly1");
        var (aId, a) = await NewWasher("Phan Văn Nhận");
        var (bId, b) = await NewWasher("Lý Thị Đổi");
        var shift = await Template(manager);
        var day = Today.AddDays(4);

        // Claim a short shift → the manager approves → it is on the person's schedule.
        var open = (await a.Get("/api/schedule/open-shifts")).Arr().First(o => o!.Id("shiftTemplateId") == shift && o!.Str("date") == $"{day:yyyy-MM-dd}")!;
        Assert.Equal(2, open.Dec("missing"));
        await a.Post("/api/schedule/claims", new { shiftTemplateId = shift, date = day });
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync("/api/schedule/claims", new { shiftTemplateId = shift, date = day })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await a.GetAsync("/api/schedule/requests/pending")).StatusCode);
        var claim = (await manager.Get("/api/schedule/requests/pending"))["claims"]!.Arr().First(c => c!.Id("employeeId") == aId)!;
        await manager.Post($"/api/schedule/claims/{claim.Id()}/approve");
        var mine = (await MyShifts(a, day, day)).Single();

        // Exchange it for the colleague's next-day shift: colleague accepts, manager approves.
        await manager.Post("/api/schedule/assignments", new { date = day.AddDays(1), shiftTemplateId = shift, employeeId = bId });
        var theirs = (await a.Get($"/api/schedule/swaps/candidates?assignmentId={mine.Id()}")).Arr()
            .First(c => c!.Id("userId") == bId)!["shifts"]!.Arr().First(s => s!.Str("date") == $"{day.AddDays(1):yyyy-MM-dd}")!;
        Assert.Equal(HttpStatusCode.BadRequest, (await b.PostAsJsonAsync("/api/schedule/swaps", // not their shift
            new { assignmentId = mine.Id(), toEmployeeId = aId, toAssignmentId = (Guid?)null })).StatusCode);
        await a.Post("/api/schedule/swaps", new { assignmentId = mine.Id(), toEmployeeId = bId, toAssignmentId = theirs.Id("assignmentId"), note = "Bận việc nhà" });
        var incoming = (await b.Get("/api/schedule/requests/mine"))["swapsIn"]!.Arr().Single()!;
        await b.Post($"/api/schedule/swaps/{incoming.Id()}/accept");
        await manager.Post($"/api/schedule/swaps/{incoming.Id()}/approve");
        Assert.Equal($"{day.AddDays(1):yyyy-MM-dd}", (await MyShifts(a, day, day.AddDays(1))).Single().Str("date"));
        Assert.Equal($"{day:yyyy-MM-dd}", (await MyShifts(b, day, day.AddDays(1))).Single().Str("date"));

        // Leave for the new shift: another branch cannot decide it; the manager approves → paid, off the schedule.
        var leaveShift = (await MyShifts(a, day.AddDays(1), day.AddDays(1))).Single();
        await a.Post("/api/schedule/leaves", new { assignmentIds = new[] { leaveShift.Id() }, reason = "Đi khám bệnh" });
        var leave = (await manager.Get("/api/schedule/requests/pending"))["leaves"]!.Arr().First(l => l!.Id("employeeId") == aId)!;
        Assert.Equal(12 * 480, leave.Dec("paidMinutesLeft")); // hired in 2025: the full year
        Assert.Equal(HttpStatusCode.NotFound, (await (await api.LoginAs("quanly2")).PostAsJsonAsync($"/api/schedule/leaves/{leave.Id()}/approve", new { })).StatusCode);
        await manager.Post($"/api/schedule/leaves/{leave.Id()}/approve");
        Assert.Empty(await MyShifts(a, day.AddDays(1), day.AddDays(1)));
        var requests = await a.Get("/api/schedule/requests/mine");
        Assert.True(requests["leaves"]!.Arr().Single()!["isPaid"]!.GetValue<bool>());
        Assert.Equal(240, requests["leaveBalance"]!.Dec("usedMinutes"));

        var row = (await manager.Get($"/api/attendance/timesheet?month={day.AddDays(1):yyyy-MM-dd}"))["rows"]!.Arr()
            .First(r => r!.Id("employeeId") == aId)!;
        Assert.Equal(1, row["totals"]!.Dec("paidLeaveDays"));

        // Availability for planning.
        await a.Put("/api/schedule/availability/mine", new { date = day.AddDays(2), fromTime = "08:00", toTime = "12:00", note = "Chỉ buổi sáng" });
        var free = await manager.Get($"/api/schedule/availability?from={day:yyyy-MM-dd}&to={day.AddDays(6):yyyy-MM-dd}");
        Assert.Contains(free.Arr(), f => f!.Id("employeeId") == aId && f!.Str("employeeName") == "Phan Văn Nhận");
    }
}
