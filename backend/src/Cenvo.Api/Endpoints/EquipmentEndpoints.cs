using Cenvo.Modules.Equipment.Application.Assets;
using Cenvo.Modules.Equipment.Application.Works;
using Cenvo.Modules.Equipment.Domain;

namespace Cenvo.Api.Endpoints;

public static class EquipmentEndpoints
{
    public static void MapEquipmentEndpoints(this IEndpointRouteBuilder app)
    {
        // Any staff member can report a broken machine; managers run everything else.
        var staff = app.MapGroup("/api/equipment").WithTags("Thiết bị — báo hỏng").RequireAuthorization();
        staff.MapGet("/assets/options", (AssetQueryService svc, CancellationToken ct) => svc.Options(ct));
        staff.MapPost("/repairs", (RepairReportInput i, WorkService svc, CancellationToken ct) => svc.ReportRepair(i, ct));

        MapAssets(app.MapGroup("/api/equipment/assets").WithTags("Thiết bị").RequireAuthorization(Policies.Managers));
        MapWorks(app.MapGroup("/api/equipment").WithTags("Thiết bị — bảo trì, sửa chữa").RequireAuthorization(Policies.Managers));
    }

    private static void MapAssets(RouteGroupBuilder g)
    {
        g.MapGet("/", (bool? includeRetired, AssetQueryService svc, CancellationToken ct) => svc.List(includeRetired ?? false, ct));
        g.MapGet("/{id:guid}", (Guid id, AssetQueryService svc, CancellationToken ct) => svc.Detail(id, ct));
        g.MapPost("/", (AssetInput i, AssetService svc, CancellationToken ct) => svc.Create(i, ct));
        g.MapPut("/{id:guid}", (Guid id, AssetInput i, AssetService svc, CancellationToken ct) => svc.Update(id, i, ct));
        g.MapPost("/{id:guid}/retire", (Guid id, RetireInput i, AssetService svc, CancellationToken ct) => svc.Retire(id, i, ct));
        g.MapPost("/{id:guid}/run-reading", (Guid id, RunReadingInput i, AssetService svc, CancellationToken ct) =>
            svc.SetRunReading(id, i, ct));
        g.MapPut("/{id:guid}/usages", (Guid id, UsageInput[] i, AssetService svc, CancellationToken ct) => svc.SetUsages(id, i, ct));
        g.MapPost("/{id:guid}/plans", (Guid id, PlanInput i, PlanService svc, CancellationToken ct) => svc.Create(id, i, ct));
    }

    private static void MapWorks(RouteGroupBuilder g)
    {
        g.MapPut("/plans/{planId:guid}", (Guid planId, PlanInput i, PlanService svc, CancellationToken ct) =>
            svc.Update(planId, i, ct));
        g.MapGet("/maintenance/due", (AssetQueryService svc, CancellationToken ct) => svc.Due(ct));
        g.MapPost("/maintenance", (MaintenanceInput i, WorkService svc, CancellationToken ct) => svc.RecordMaintenance(i, ct));

        g.MapGet("/works", (WorkStatus? status, WorkKind? kind, Guid? assetId, DateOnly? from, DateOnly? to, WorkQueryService svc,
            CancellationToken ct) => svc.List(new WorkFilter(status, kind, assetId, from, to), ct));
        g.MapGet("/works/{id:guid}", (Guid id, WorkQueryService svc, CancellationToken ct) => svc.Detail(id, ct));
        g.MapPost("/repairs/{id:guid}/assign", (Guid id, AssignInput i, WorkService svc, CancellationToken ct) => svc.Assign(id, i, ct));
        g.MapPost("/repairs/{id:guid}/complete", (Guid id, CompleteInput i, WorkService svc, CancellationToken ct) =>
            svc.CompleteRepair(id, i, ct));
        g.MapPost("/works/{id:guid}/cancel", (Guid id, CancelWorkInput i, WorkService svc, CancellationToken ct) =>
            svc.Cancel(id, i, ct));
    }
}
