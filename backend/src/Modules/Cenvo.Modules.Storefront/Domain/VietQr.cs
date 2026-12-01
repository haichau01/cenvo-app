using System.Text;

namespace Cenvo.Modules.Storefront.Domain;

/// <summary>
/// Builds the VietQR (NAPAS 247, EMVCo) payload a banking app scans to fill in the transfer:
/// bank, account, amount and the transfer content. Pure function, unit-tested.
/// </summary>
public static class VietQr
{
    private const string NapasGuid = "A000000727";
    /// <summary>Transfer to an account number (as opposed to a card).</summary>
    private const string ToAccountService = "QRIBFTTA";
    private const string VndCurrency = "704";
    private const int MaxContentLength = 25;

    /// <param name="amount">Whole VND (rounded); a dynamic QR always carries the amount.</param>
    /// <param name="content">Transfer content, e.g. the order code; reduced to letters and digits so every bank keeps it.</param>
    public static string Payload(string bankBin, string accountNumber, decimal amount, string content)
    {
        var beneficiary = Field("00", bankBin) + Field("01", accountNumber);
        var merchant = Field("00", NapasGuid) + Field("01", beneficiary) + Field("02", ToAccountService);
        var body = new StringBuilder()
            .Append(Field("00", "01"))      // payload format indicator
            .Append(Field("01", "12"))      // dynamic QR: used once, carries the amount
            .Append(Field("38", merchant))
            .Append(Field("53", VndCurrency))
            .Append(Field("54", ((long)Math.Round(amount, MidpointRounding.AwayFromZero)).ToString()))
            .Append(Field("58", "VN"))
            .Append(Field("62", Field("08", TransferContent(content))))
            .Append("6304");
        return body + Crc16(body.ToString()).ToString("X4");
    }

    /// <summary>Letters and digits only, at most 25 characters: what every Vietnamese bank passes through unchanged.</summary>
    public static string TransferContent(string text)
    {
        var kept = new string(text.Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();
        return kept.Length > MaxContentLength ? kept[..MaxContentLength] : kept;
    }

    /// <summary>CRC-16/CCITT-FALSE (poly 0x1021, init 0xFFFF), as EMVCo requires.</summary>
    public static ushort Crc16(string text)
    {
        ushort crc = 0xFFFF;
        foreach (var b in Encoding.UTF8.GetBytes(text))
        {
            crc ^= (ushort)(b << 8);
            for (var i = 0; i < 8; i++)
                crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ 0x1021) : (ushort)(crc << 1);
        }
        return crc;
    }

    private static string Field(string id, string value) => $"{id}{value.Length:D2}{value}";
}
