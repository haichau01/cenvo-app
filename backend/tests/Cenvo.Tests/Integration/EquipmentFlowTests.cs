using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class EquipmentFlowTests(ApiFixture api)
{
    private static string NewCode() => $"TB-{Random.Shared.Next(100000, 999999)}";

    private static async Task<Guid> CreateAsset(HttpClient manager, decimal? openingRunHours = null) =>
        Guid.Parse((await manager.Post("/api/equipment/assets", new
        {
            code = NewCode(), name = "Máy rửa áp lực", category = "Máy rửa", purchasedOn = "2026-01-15",
            purchasePrice = 24_000_000, salvageValue = 0, usefulMonths = 24, openingRunHours,
        })).GetValue<string>());

    private static async Task<Guid> ServiceId(HttpClient c, string code) =>
        (await c.Get("/api/carwash/services")).Arr().First(s => s!.Str("code") == code)!.Id();

    private static async Task<JsonNode> Asset(HttpClient manager, Guid id) => await manager.Get($"/api/equipment/assets/{id}");

    [Fact]
    public async Task Completed_wash_adds_service_minutes_and_cancelling_takes_them_back()
    {
        var manager = await api.LoginAs("quanly1");
        var cashier = await api.LoginAs("thungan1");
        var assetId = await CreateAsset(manager, openingRunHours: 100);
        var serviceId = await ServiceId(manager, "RX-BOT");
        await manager.Put($"/api/equipment/assets/{assetId}/usages", new[] { new { offeringId = serviceId, minutes = 30 } });

        var staffIds = (await cashier.Get("/api/carwash/staff")).Arr().Select(s => s!.Id("userId")).ToArray();
        var ticket = await cashier.Post("/api/carwash/tickets", new
        {
            plate = $"51E-{Random.Shared.Next(10000, 99999)}", vehicleType = "Sedan",
            services = new[] { new { offeringId = serviceId, membershipId = (Guid?)null } }, staffIds,
        });
        await cashier.Post($"/api/carwash/tickets/{ticket.Id()}/start");
        await cashier.Post($"/api/carwash/tickets/{ticket.Id()}/complete");
        Assert.Equal(100.5m, (await Asset(manager, assetId)).Dec("runHours"));

        await manager.Post($"/api/carwash/tickets/{ticket.Id()}/cancel", new { reason = "Rửa nhầm xe" });
        Assert.Equal(100m, (await Asset(manager, assetId)).Dec("runHours"));
    }

    [Fact]
    public async Task Repair_issues_parts_at_cost_marks_machine_broken_and_cancelling_returns_parts()
    {
        var manager = await api.LoginAs("quanly1");
        var washer = await api.LoginAs("ruaxe1");
        var assetId = await CreateAsset(manager);
        var partId = await Seeded.ProductId(manager, "HC-RUA");
        var stockBefore = await Seeded.OnHand(manager, "HC-RUA");

        var repairId = Guid.Parse((await washer.Post("/api/equipment/repairs", new
        {
            assetId, title = "Rò nước ở béc phun", description = "Áp yếu", stopsMachine = true,
        })).GetValue<string>());
        Assert.Equal("Broken", (await Asset(manager, assetId)).Str("status"));

        await manager.Post($"/api/equipment/repairs/{repairId}/assign", new { assigneeName = "Thợ Hùng" });
        await manager.Post($"/api/equipment/repairs/{repairId}/complete", new
        {
            doneOn = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).ToString("yyyy-MM-dd"), laborCost = 300_000,
            note = "Thay ron", parts = new[] { new { productId = partId, unitId = (Guid?)null, quantity = 10 } },
        });

        var work = await manager.Get($"/api/equipment/works/{repairId}");
        Assert.Equal("Done", work.Str("status"));
        Assert.Equal(work.Dec("laborCost") + work.Dec("partsCost"), work.Dec("totalCost"));
        Assert.Equal(stockBefore - 10, await Seeded.OnHand(manager, "HC-RUA"));
        Assert.Equal("InUse", (await Asset(manager, assetId)).Str("status"));

        await manager.Post($"/api/equipment/works/{repairId}/cancel", new { reason = "Ghi nhầm thiết bị" });
        Assert.Equal(stockBefore, await Seeded.OnHand(manager, "HC-RUA"));
    }

    [Fact]
    public async Task Maintenance_resets_the_plan_and_cancelling_it_restores_the_previous_due_date()
    {
        var manager = await api.LoginAs("quanly1");
        var assetId = await CreateAsset(manager, openingRunHours: 600);
        var planId = Guid.Parse((await manager.Post($"/api/equipment/assets/{assetId}/plans", new
        {
            name = "Thay dầu bơm", intervalDays = (int?)null, intervalRunHours = 50, isActive = true,
        })).GetValue<string>());
        await manager.Post($"/api/equipment/assets/{assetId}/run-reading", new { runHours = 700, note = "Đọc đồng hồ máy" });

        var due = (await manager.Get("/api/equipment/maintenance/due")).Arr().First(d => d!.Id("planId") == planId)!;
        Assert.Equal("Overdue", due.Str("status"));

        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).ToString("yyyy-MM-dd");
        var workId = Guid.Parse((await manager.Post("/api/equipment/maintenance", new
        {
            assetId, planId, doneOn = today, laborCost = 150_000, parts = Array.Empty<object>(),
        })).GetValue<string>());
        Assert.DoesNotContain((await manager.Get("/api/equipment/maintenance/due")).Arr(), d => d!.Id("planId") == planId);

        await manager.Post($"/api/equipment/works/{workId}/cancel", new { reason = "Chưa làm thật" });
        Assert.Contains((await manager.Get("/api/equipment/maintenance/due")).Arr(), d => d!.Id("planId") == planId);
    }

    [Fact]
    public async Task Machines_of_another_branch_are_invisible_and_staff_cannot_manage_them()
    {
        var manager = await api.LoginAs("quanly1");
        var otherManager = await api.LoginAs("quanly2");
        var cashier = await api.LoginAs("thungan1");
        var assetId = await CreateAsset(manager);

        Assert.DoesNotContain((await otherManager.Get("/api/equipment/assets")).Arr(), a => a!.Id() == assetId);
        Assert.Equal(HttpStatusCode.NotFound, (await otherManager.GetAsync($"/api/equipment/assets/{assetId}")).StatusCode);
        var report = await otherManager.PostAsJsonAsync("/api/equipment/repairs", new { assetId, title = "Hỏng", stopsMachine = false });
        Assert.Equal(HttpStatusCode.NotFound, report.StatusCode);

        Assert.Contains((await cashier.Get("/api/equipment/assets/options")).Arr(), a => a!.Id() == assetId);
        Assert.Equal(HttpStatusCode.Forbidden, (await cashier.GetAsync("/api/equipment/assets")).StatusCode);
    }
}
