using Cenvo.Modules.Payroll.Application.Payrolls;

namespace Cenvo.Api.Endpoints;

public static class PayrollEndpoints
{
    public static void MapPayrollEndpoints(this IEndpointRouteBuilder app)
    {
        // Everyone: their own payslips of locked months.
        var me = app.MapGroup("/api/payroll/mine").WithTags("Lương của tôi").RequireAuthorization();
        me.MapGet("/", (int year, PayrollQueryService svc, CancellationToken ct) => svc.Mine(year, ct));

        // Pay is the owner's only, and adds up every branch.
        var g = app.MapGroup("/api/payroll").WithTags("Lương").RequireAuthorization(Policies.Admin).RunChainWide();
        g.MapGet("/", (int year, PayrollQueryService svc, CancellationToken ct) => svc.Year(year, ct));
        g.MapGet("/month", (DateOnly month, PayrollQueryService svc, CancellationToken ct) => svc.Month(month, ct));
        g.MapPost("/lock", (LockInput i, PayrollService svc, CancellationToken ct) => svc.Lock(i, ct));
        g.MapPost("/{id:guid}/cancel", (Guid id, CancelPayrollInput i, PayrollService svc, CancellationToken ct) => svc.Cancel(id, i, ct));
        g.MapPost("/{id:guid}/payslips/{payslipId:guid}/pay", (Guid id, Guid payslipId, PayrollService svc, CancellationToken ct) =>
            svc.Pay(id, payslipId, ct));
        g.MapPost("/{id:guid}/pay-all", (Guid id, PayrollService svc, CancellationToken ct) => svc.PayAll(id, ct));
    }
}
