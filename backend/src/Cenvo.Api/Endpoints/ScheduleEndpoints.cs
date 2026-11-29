using Cenvo.Modules.Schedule.Application.Planning;
using Cenvo.Modules.Schedule.Application.Requests;
using Cenvo.Modules.Schedule.Application.Templates;

namespace Cenvo.Api.Endpoints;

public static class ScheduleEndpoints
{
    public static void MapScheduleEndpoints(this IEndpointRouteBuilder app)
    {
        var plan = app.MapGroup("/api/schedule").WithTags("Lịch trực").RequireAuthorization(Policies.Managers);
        plan.MapGet("/templates", (TemplateService svc, CancellationToken ct) => svc.List(ct));
        plan.MapPost("/templates", (TemplateInput i, TemplateService svc, CancellationToken ct) => svc.Save(null, i, ct));
        plan.MapPut("/templates/{id:guid}", (Guid id, TemplateInput i, TemplateService svc, CancellationToken ct) => svc.Save(id, i, ct));
        plan.MapDelete("/templates/{id:guid}", (Guid id, TemplateService svc, CancellationToken ct) => svc.Delete(id, ct));
        plan.MapGet("/settings", (TemplateService svc, CancellationToken ct) => svc.Settings(ct));
        plan.MapPut("/settings", (ScheduleSettingsDto i, TemplateService svc, CancellationToken ct) => svc.SaveSettings(i, ct));

        plan.MapGet("/week", (DateOnly date, WeekQueryService svc, CancellationToken ct) => svc.Week(date, ct));
        plan.MapPost("/assignments", (AssignInput i, PlanningService svc, CancellationToken ct) => svc.Assign(i, ct));
        plan.MapDelete("/assignments/{id:guid}", (Guid id, PlanningService svc, CancellationToken ct) => svc.Remove(id, ct));

        // Everyone sees their own shifts (all branches); nobody else's.
        app.MapGet("/api/schedule/mine", (DateOnly from, DateOnly to, MyScheduleQueryService svc, CancellationToken ct) =>
            svc.Mine(from, to, ct)).WithTags("Lịch trực").RequireAuthorization();

        MapStaffRequests(app.MapGroup("/api/schedule").WithTags("Lịch trực — yêu cầu của tôi").RequireAuthorization());
        MapReview(app.MapGroup("/api/schedule").WithTags("Lịch trực — duyệt yêu cầu").RequireAuthorization(Policies.Managers));
    }

    /// <summary>Anyone signed in, on their own shifts and requests only (checked in the services).</summary>
    private static void MapStaffRequests(RouteGroupBuilder g)
    {
        g.MapGet("/requests/mine", (RequestQueryService svc, CancellationToken ct) => svc.Mine(ct));
        g.MapGet("/open-shifts", (OpenShiftQueryService svc, CancellationToken ct) => svc.Mine(ct));
        g.MapGet("/swaps/candidates", (Guid assignmentId, RequestQueryService svc, CancellationToken ct) => svc.SwapCandidates(assignmentId, ct));
        g.MapPost("/claims", (ClaimInput i, ClaimService svc, CancellationToken ct) => svc.Claim(i, ct));
        g.MapPost("/claims/{id:guid}/withdraw", (Guid id, ClaimService svc, CancellationToken ct) => svc.Withdraw(id, ct));
        g.MapPost("/swaps", (SwapInput i, SwapService svc, CancellationToken ct) => svc.Propose(i, ct));
        g.MapPost("/swaps/{id:guid}/accept", (Guid id, SwapService svc, CancellationToken ct) => svc.Accept(id, ct));
        g.MapPost("/swaps/{id:guid}/decline", (Guid id, SwapService svc, CancellationToken ct) => svc.Decline(id, ct));
        g.MapPost("/swaps/{id:guid}/withdraw", (Guid id, SwapService svc, CancellationToken ct) => svc.Withdraw(id, ct));
        g.MapPost("/leaves", (LeaveRequestInput i, LeaveService svc, CancellationToken ct) => svc.Request(i, ct));
        g.MapPost("/leaves/{id:guid}/withdraw", (Guid id, LeaveService svc, CancellationToken ct) => svc.Withdraw(id, ct));
        g.MapPut("/availability/mine", (AvailabilityInput i, AvailabilityService svc, CancellationToken ct) => svc.Set(i, ct));
        g.MapDelete("/availability/mine", (DateOnly date, AvailabilityService svc, CancellationToken ct) => svc.Clear(date, ct));
    }

    private static void MapReview(RouteGroupBuilder g)
    {
        g.MapGet("/requests/pending", (RequestQueryService svc, CancellationToken ct) => svc.Pending(ct));
        g.MapGet("/availability", (DateOnly from, DateOnly to, RequestQueryService svc, CancellationToken ct) =>
            svc.BranchAvailability(from, to, ct));
        g.MapPost("/claims/{id:guid}/approve", (Guid id, ClaimService svc, CancellationToken ct) => svc.Approve(id, ct));
        g.MapPost("/claims/{id:guid}/reject", (Guid id, RejectRequestInput i, ClaimService svc, CancellationToken ct) => svc.Reject(id, i, ct));
        g.MapPost("/swaps/{id:guid}/approve", (Guid id, SwapService svc, CancellationToken ct) => svc.Approve(id, ct));
        g.MapPost("/swaps/{id:guid}/reject", (Guid id, RejectRequestInput i, SwapService svc, CancellationToken ct) => svc.Reject(id, i, ct));
        g.MapPost("/leaves/{id:guid}/approve", (Guid id, LeaveService svc, CancellationToken ct) => svc.Approve(id, ct));
        g.MapPost("/leaves/{id:guid}/reject", (Guid id, RejectRequestInput i, LeaveService svc, CancellationToken ct) => svc.Reject(id, i, ct));
    }
}
