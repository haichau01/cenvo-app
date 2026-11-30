using Cenvo.Modules.Reports.Application.Dashboard;
using Cenvo.Modules.Reports.Application.Insights;
using Cenvo.Modules.Reports.Application.Profit;

namespace Cenvo.Api.Endpoints;

public static class ReportsEndpoints
{
    public static void MapReportsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/reports").WithTags("Báo cáo");

        g.MapGet("/dashboard", (DashboardService svc, CancellationToken ct) => svc.Today(ct))
            .RequireAuthorization(Policies.Managers);
        // Net profit includes salaries, which only the owner may see.
        g.MapGet("/profit", (DateOnly from, DateOnly to, ProfitReportService svc, CancellationToken ct) => svc.Monthly(from, to, ct))
            .RequireAuthorization(Policies.Admin);
        g.MapGet("/inventory", (int? slowDays, InventoryReportService svc, CancellationToken ct) => svc.Overview(slowDays, ct))
            .RequireAuthorization(Policies.Storekeepers);
        g.MapGet("/retail", (DateOnly from, DateOnly to, RetailReportService svc, CancellationToken ct) => svc.Sales(from, to, ct))
            .RequireAuthorization(Policies.Managers);
        g.MapGet("/staff", (DateOnly from, DateOnly to, StaffReportService svc, CancellationToken ct) => svc.Performance(from, to, ct))
            .RequireAuthorization(Policies.Managers);
        g.MapGet("/equipment", (DateOnly from, DateOnly to, EquipmentReportService svc, CancellationToken ct) => svc.Usage(from, to, ct))
            .RequireAuthorization(Policies.Managers);
    }
}
