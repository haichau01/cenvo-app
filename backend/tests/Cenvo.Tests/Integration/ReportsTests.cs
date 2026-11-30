using System.Net;
using System.Text.Json.Nodes;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class ReportsTests(ApiFixture api)
{
    private static DateOnly TodayVn => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
    private static string Today => TodayVn.ToString("yyyy-MM-dd");

    private static Task<JsonNode> Profit(HttpClient admin) => admin.Get($"/api/reports/profit?from={Today}&to={Today}");

    private static JsonNode ChainTotal(JsonNode report) => report["total"]!;
    private static decimal Sales(JsonNode line, string field) => line["sales"]!.Dec(field);

    [Fact]
    public async Task Profit_report_adds_wash_appliance_sales_and_cash_expenses_for_the_owner_only()
    {
        var admin = await api.LoginAs("admin");
        var cashier = await api.LoginAs("thungan1");
        var manager = await api.LoginAs("quanly1");
        await Seeded.EnsureShiftOpen(cashier);
        var before = ChainTotal(await Profit(admin));

        await PaidWash(cashier); // 100,000 VND, 20% commission
        var bottle = await Seeded.ProductId(cashier, "GD-BINH");
        await cashier.Post("/api/retail/invoices", new
        {
            lines = new[] { new { productId = bottle, quantity = 2, serials = Array.Empty<string>() } },
            discount = 0, payments = new[] { new { fund = "Cash", amount = 360000 } },
        });
        await manager.Post("/api/retail/cashbook", new { fund = "Cash", direction = "Out", amount = 50000, note = "Mua văn phòng phẩm" });

        var after = ChainTotal(await Profit(admin));
        Assert.Equal(100000, Sales(after, "washRevenue") - Sales(before, "washRevenue"));
        Assert.Equal(20000, Sales(after, "commission") - Sales(before, "commission"));
        Assert.Equal(360000, Sales(after, "retailRevenue") - Sales(before, "retailRevenue"));
        var retailCost = Sales(after, "retailCost") - Sales(before, "retailCost");
        Assert.InRange(retailCost, 1, 360000);
        Assert.Equal(50000, after.Dec("otherExpense") - before.Dec("otherExpense"));
        Assert.Equal(after.Dec("netProfit") - before.Dec("netProfit"),
            Sales(after, "grossProfit") - Sales(before, "grossProfit") - 50000);

        var managerProfit = await manager.GetAsync($"/api/reports/profit?from={Today}&to={Today}");
        Assert.Equal(HttpStatusCode.Forbidden, managerProfit.StatusCode); // salaries are owner-only
    }

    [Fact]
    public async Task Dashboard_shows_one_branch_with_alerts_to_a_manager_and_every_branch_to_the_owner()
    {
        var mine = await (await api.LoginAs("quanly1")).Get("/api/reports/dashboard");
        var other = await (await api.LoginAs("quanly2")).Get("/api/reports/dashboard");
        var chain = await (await api.LoginAs("admin")).Get("/api/reports/dashboard");

        var myBranch = mine["branches"]!.Arr().Single()!.Id("branchId");
        Assert.NotEqual(myBranch, other["branches"]!.Arr().Single()!.Id("branchId"));
        Assert.Equal(4, mine["alerts"]!.Arr().Count);
        Assert.True(chain["branches"]!.Arr().Count >= 2);
        Assert.Null(chain["alerts"]);
        Assert.Equal(chain["branches"]!.Arr().Sum(b => b!["today"]!.Dec("revenue")), chain["todayTotal"]!.Dec("revenue"));
    }

    [Fact]
    public async Task Inventory_appliance_staff_and_equipment_reports_run()
    {
        var manager = await api.LoginAs("quanly1");
        var range = $"from={TodayVn.AddDays(-30):yyyy-MM-dd}&to={Today}";

        var inventory = await manager.Get("/api/reports/inventory?slowDays=30");
        Assert.True(inventory.Dec("totalValue") > 0);
        Assert.Equal(inventory.Dec("totalValue"), inventory["byWarehouse"]!.Arr().Sum(w => w!.Dec("value")));
        Assert.NotNull(await manager.Get($"/api/reports/retail?{range}"));
        Assert.NotNull(await manager.Get($"/api/reports/staff?{range}"));
        Assert.NotNull(await manager.Get($"/api/reports/equipment?{range}"));

        var tooLong = await manager.GetAsync($"/api/reports/retail?from=2020-01-01&to={Today}");
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        var cashier = await api.LoginAs("thungan1");
        Assert.Equal(HttpStatusCode.Forbidden, (await cashier.GetAsync("/api/reports/dashboard")).StatusCode);
    }

    private static async Task PaidWash(HttpClient cashier)
    {
        var serviceId = (await cashier.Get("/api/carwash/services")).Arr().First(s => s!.Str("code") == "RX-BOT")!.Id();
        var washers = (await cashier.Get("/api/carwash/staff")).Arr().Select(s => s!.Id("userId")).ToArray();
        var ticket = await cashier.Post("/api/carwash/tickets", new
        {
            plate = $"51R-{Random.Shared.Next(10000, 99999)}", vehicleType = "Sedan",
            services = new[] { new { offeringId = serviceId, membershipId = (Guid?)null } }, staffIds = washers,
        });
        await cashier.Post($"/api/carwash/tickets/{ticket.Id()}/start");
        await cashier.Post($"/api/carwash/tickets/{ticket.Id()}/complete");
        await cashier.Post($"/api/carwash/tickets/{ticket.Id()}/pay", new { payments = new[] { new { method = "Cash", amount = 100000 } } });
    }
}
