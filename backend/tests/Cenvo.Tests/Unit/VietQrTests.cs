using Cenvo.Modules.Storefront.Domain;

namespace Cenvo.Tests.Unit;

public class VietQrTests
{
    [Fact]
    public void Crc_matches_the_ccitt_false_check_value() =>
        Assert.Equal(0x29B1, VietQr.Crc16("123456789"));

    [Fact]
    public void Payload_carries_bank_account_amount_and_content_in_emvco_fields()
    {
        var payload = VietQr.Payload("970436", "0123456789", 85000.4m, "DH261130-0001");

        Assert.Equal(
            "000201" + "010212"
            + "3854" + "0010A000000727" + "0124" + "0006970436" + "01100123456789" + "0208QRIBFTTA"
            + "5303704" + "540585000" + "5802VN"
            + "6216" + "0812DH2611300001"
            + "6304",
            payload[..^4]);
        Assert.Equal(VietQr.Crc16(payload[..^4]).ToString("X4"), payload[^4..]);
    }

    [Theory]
    [InlineData("DH261130-0001", "DH2611300001")]
    [InlineData("đơn #12 của Hà", "N12CAH")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123", "ABCDEFGHIJKLMNOPQRSTUVWXY")]
    public void Transfer_content_keeps_only_letters_and_digits_up_to_25(string text, string expected) =>
        Assert.Equal(expected, VietQr.TransferContent(text));
}
