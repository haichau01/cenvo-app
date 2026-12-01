namespace Cenvo.Modules.Organization.Contracts;

/// <summary>The chain's receiving bank account, for VietQR transfers.</summary>
public record BankAccount(string Bin, string BankName, string Number, string HolderName);

public interface IPaymentAccount
{
    /// <returns>The account, or null when the owner has not set one (online transfer not offered).</returns>
    Task<BankAccount?> Current(CancellationToken ct);
}
