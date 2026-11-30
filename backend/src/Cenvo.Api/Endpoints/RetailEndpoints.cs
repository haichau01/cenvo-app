using Cenvo.Modules.Retail.Application.Cash;
using Cenvo.Modules.Retail.Application.Customers;
using Cenvo.Modules.Retail.Application.Invoices;
using Cenvo.Modules.Retail.Application.Returns;
using Cenvo.Modules.Retail.Application.Sales;
using Cenvo.Modules.Retail.Application.Setup;
using Cenvo.Modules.Retail.Application.Warranty;
using Cenvo.Modules.Retail.Domain;

namespace Cenvo.Api.Endpoints;

public static class RetailEndpoints
{
    public static void MapRetailEndpoints(this IEndpointRouteBuilder app)
    {
        // The appliance counter: cashiers sell, collect debt and receive warranty units.
        var counter = app.MapGroup("/api/retail").WithTags("Bán gia dụng").RequireAuthorization(Policies.Cashiers);
        MapCounter(counter);
        MapWarranty(counter);

        // Price lists, cancelling documents and the money book are for managers.
        var managers = app.MapGroup("/api/retail").WithTags("Bán gia dụng — quản lý").RequireAuthorization(Policies.Managers);
        MapManagement(managers);
    }

    private static void MapCounter(RouteGroupBuilder g)
    {
        g.MapGet("/products", (Guid? groupId, string? q, SaleProductQueryService svc, CancellationToken ct) => svc.Search(groupId, q, ct));
        g.MapGet("/groups", (GroupService svc, CancellationToken ct) => svc.List(ct));

        g.MapGet("/customers", (string? q, bool? owingOnly, CustomerQueryService svc, CancellationToken ct) =>
            svc.Search(q, owingOnly == true, ct));
        g.MapGet("/customers/{id:guid}", (Guid id, CustomerQueryService svc, CancellationToken ct) => svc.Get(id, ct));
        g.MapPost("/customers", (CustomerInput i, CustomerService svc, CancellationToken ct) => svc.Save(null, i, ct));
        g.MapPut("/customers/{id:guid}", (Guid id, CustomerInput i, CustomerService svc, CancellationToken ct) => svc.Save(id, i, ct));

        g.MapGet("/invoices", ([AsParameters] InvoiceFilter f, InvoiceQueryService svc, CancellationToken ct) => svc.List(f, ct));
        g.MapGet("/invoices/{id:guid}", (Guid id, InvoiceQueryService svc, CancellationToken ct) => svc.Get(id, ct));
        // Carries a manager's typed password when a price is changed → rate-limited like the café discount.
        g.MapPost("/invoices", (InvoiceInput i, InvoiceService svc, CancellationToken ct) => svc.Create(i, ct))
            .RequireRateLimiting(RateLimits.Credentials);

        g.MapGet("/receivables", (DebtQueryService svc, CancellationToken ct) => svc.Receivables(ct));
        g.MapPost("/collections", (CollectInput i, CashbookService svc, CancellationToken ct) => svc.Collect(i, ct));
    }

    private static void MapWarranty(RouteGroupBuilder g)
    {
        g.MapGet("/warranty/lookup", (string q, WarrantyQueryService svc, CancellationToken ct) => svc.Lookup(q, ct));
        g.MapGet("/warranty/claims", (WarrantyStatus? status, WarrantyQueryService svc, CancellationToken ct) => svc.Claims(status, ct));
        g.MapPost("/warranty/claims", (ClaimInput i, WarrantyService svc, CancellationToken ct) => svc.Receive(i, ct));
        g.MapPost("/warranty/claims/{id:guid}/ready", (Guid id, ResolutionInput i, WarrantyService svc, CancellationToken ct) =>
            svc.MarkReady(id, i.Resolution, ct));
        g.MapPost("/warranty/claims/{id:guid}/returned", (Guid id, WarrantyService svc, CancellationToken ct) => svc.MarkReturned(id, ct));
        g.MapPost("/warranty/claims/{id:guid}/cancel", (Guid id, ReasonInput i, WarrantyService svc, CancellationToken ct) =>
            svc.Cancel(id, i.Reason, ct));
    }

    private static void MapManagement(RouteGroupBuilder g)
    {
        g.MapPost("/groups", (GroupInput i, GroupService svc, CancellationToken ct) => svc.Save(null, i, ct));
        g.MapPut("/groups/{id:guid}", (Guid id, GroupInput i, GroupService svc, CancellationToken ct) => svc.Save(id, i, ct));
        g.MapDelete("/groups/{id:guid}", (Guid id, GroupService svc, CancellationToken ct) => svc.Delete(id, ct));
        g.MapGet("/groups/{id:guid}/prices", (Guid id, string? q, GroupService svc, CancellationToken ct) => svc.Prices(id, q, ct));
        g.MapPut("/groups/{id:guid}/prices", (Guid id, GroupPriceInput[] i, GroupService svc, CancellationToken ct) =>
            svc.SetPrices(id, i, ct));
        g.MapDelete("/customers/{id:guid}", (Guid id, CustomerService svc, CancellationToken ct) => svc.Delete(id, ct));

        g.MapPost("/invoices/{id:guid}/cancel", (Guid id, ReasonInput i, InvoiceService svc, CancellationToken ct) =>
            svc.Cancel(id, i.Reason, ct));
        // Returns pay money out of the till → a manager takes them (a cashier signs in as one, or calls one over).
        g.MapPost("/returns", (ReturnInput i, ReturnService svc, CancellationToken ct) => svc.Create(i, ct));
        g.MapPost("/returns/{id:guid}/cancel", (Guid id, ReasonInput i, ReturnService svc, CancellationToken ct) =>
            svc.Cancel(id, i.Reason, ct));

        g.MapGet("/cashbook", (DateOnly from, DateOnly to, CashFund? fund, CashbookQueryService svc, CancellationToken ct) =>
            svc.Get(from, to, fund, ct));
        g.MapPost("/cashbook", (ManualEntryInput i, CashbookService svc, CancellationToken ct) => svc.AddManual(i, ct));
        g.MapPost("/cashbook/{id:guid}/cancel", (Guid id, ReasonInput i, CashbookService svc, CancellationToken ct) =>
            svc.Cancel(id, i.Reason, ct));
        g.MapGet("/payables", (DebtQueryService svc, CancellationToken ct) => svc.Payables(ct));
        g.MapPost("/supplier-payments", (SupplierPaymentInput i, CashbookService svc, CancellationToken ct) => svc.PaySupplier(i, ct));
    }
}
