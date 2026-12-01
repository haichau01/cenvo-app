namespace Cenvo.Modules.Storefront.Application.Orders;

/// <param name="AcceptsTransfer">The owner set a receiving account: customers may pay by VietQR.</param>
public record CheckoutOptionsDto(bool AcceptsTransfer);

/// <summary>Which ways to pay the shop offers right now (chain-wide).</summary>
public class CheckoutOptionsQueryService(IPaymentAccount account)
{
    public async Task<CheckoutOptionsDto> Get(CancellationToken ct) => new(await account.Current(ct) != null);
}
