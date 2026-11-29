using Cenvo.Modules.Inventory.Domain;
using Cenvo.Modules.Organization.Contracts;
using Cenvo.Modules.Retail.Domain;
using Cenvo.Modules.Retail.Domain.Calculations;
using Cenvo.SharedKernel;

namespace Cenvo.Tests.Unit;

public class RetailMoneyTests
{
    [Theory]
    [InlineData(1_000_000, 100_000, false)] // exactly 10%
    [InlineData(1_000_000, 100_001, true)]
    [InlineData(1_000_000, 0, false)]
    public void Discount_above_ten_percent_needs_a_manager(decimal subtotal, decimal discount, bool expected) =>
        Assert.Equal(expected, Money.DiscountNeedsApproval(subtotal, discount));

    [Fact]
    public void Return_value_takes_its_share_of_the_invoice_discount()
    {
        // 2 × 300.000 + 1 × 400.000 = 1.000.000, discount 100.000 (10%) → one 300.000 unit is worth 270.000.
        Assert.Equal(270_000, Money.ReturnValue(300_000, 1, 1_000_000, 100_000));
        Assert.Equal(1_290_000, Money.ReturnValue(1_290_000, 1, 1_290_000, 0));
    }

    [Fact]
    public void Return_value_is_rounded_to_whole_dong()
    {
        // 100.000 of 300.000 with 10.000 off → 96.666,67 → 96.667
        Assert.Equal(96_667, Money.ReturnValue(100_000, 1, 300_000, 10_000));
    }

    [Fact]
    public void Collection_pays_the_oldest_invoices_first()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();
        var parts = Money.AllocateOldestFirst(700, [(a, 500), (b, 0), (c, 400)]);
        Assert.Equal([(a, 500m), (c, 200m)], parts);
    }
}

public class WarrantyPeriodTests
{
    [Fact]
    public void Twelve_months_end_the_day_before_the_anniversary_in_vietnam_time()
    {
        // 2026-01-31 18:00 UTC = 2026-02-01 01:00 in Vietnam.
        var until = WarrantyPeriod.Until(new DateTime(2026, 1, 31, 18, 0, 0, DateTimeKind.Utc), 12);
        Assert.Equal(new DateOnly(2027, 1, 31), until);
        Assert.True(WarrantyPeriod.Covers(until, new DateOnly(2027, 1, 31)));
        Assert.False(WarrantyPeriod.Covers(until, new DateOnly(2027, 2, 1)));
    }

    [Fact]
    public void No_warranty_never_covers()
    {
        var sold = new DateTime(2026, 5, 10, 3, 0, 0, DateTimeKind.Utc);
        Assert.False(WarrantyPeriod.Covers(WarrantyPeriod.Until(sold, 0), new DateOnly(2026, 5, 10)));
    }
}

public class RetailInvoiceTests
{
    private static readonly SaleProduct Cooker = new(Guid.NewGuid(), "GD-NOICOM", "Nồi cơm", "cái", 1_000_000, true, 12);
    private static readonly SaleProduct Bottle = new(Guid.NewGuid(), "GD-BINH", "Bình", "cái", 200_000, false, 0);

    private static RetailInvoice NewInvoice() =>
        RetailInvoice.Create(Guid.NewGuid(), "BH1", DateTime.UtcNow, null, null, Guid.NewGuid(), "Thu ngân", null);

    [Fact]
    public void Serial_product_needs_one_serial_per_unit()
    {
        var ex = Assert.Throws<BusinessException>(() => RetailInvoiceLine.Create(Cooker, 2, null, ["A1"]));
        Assert.Contains("serial", ex.Message);
        Assert.Throws<BusinessException>(() => RetailInvoiceLine.Create(Bottle, 1, null, ["X"]));
    }

    [Fact]
    public void Changed_price_needs_a_manager()
    {
        var invoice = NewInvoice();
        var line = RetailInvoiceLine.Create(Bottle, 1, 150_000, []);
        Assert.Throws<BusinessException>(() => invoice.Issue([line], 0, null));

        var approved = NewInvoice();
        approved.Issue([RetailInvoiceLine.Create(Bottle, 1, 150_000, [])], 0, new ManagerApproval(Guid.NewGuid(), "Quản lý"));
        Assert.Equal(150_000, approved.Total);
        Assert.Equal("Quản lý", approved.ApprovedByName);
    }

    [Fact]
    public void Paying_more_than_due_is_refused()
    {
        var invoice = NewInvoice();
        invoice.Issue([RetailInvoiceLine.Create(Bottle, 2, null, [])], 0, null);
        invoice.AddPaid(300_000);
        Assert.Equal(100_000, invoice.Due);
        Assert.Throws<BusinessException>(() => invoice.AddPaid(100_001));
    }

    [Fact]
    public void Returning_everything_leaves_no_rounding_drift_and_refunds_the_overpayment()
    {
        var invoice = NewInvoice();
        // 3 × 100.000, 10.000 off → 290.000; each unit's share does not divide evenly.
        invoice.Issue([RetailInvoiceLine.Create(Bottle with { ListPrice = 100_000 }, 3, null, [])], 10_000, null);
        invoice.AddPaid(290_000);
        var line = invoice.Lines[0];

        var first = SalesReturn.Create(invoice, "TH1", DateTime.UtcNow, "Lỗi", "Thu ngân", [(line.Id, 1m, [])]);
        Assert.Equal(96_667, first.Total);
        Assert.Equal(96_667, first.Refund);
        var rest = SalesReturn.Create(invoice, "TH2", DateTime.UtcNow, "Lỗi", "Thu ngân", [(line.Id, 2m, [])]);
        Assert.Equal(193_333, rest.Total);
        Assert.Equal(290_000, invoice.Returned);
    }

    [Fact]
    public void A_serial_cannot_be_returned_twice()
    {
        var invoice = NewInvoice();
        invoice.Issue([RetailInvoiceLine.Create(Cooker, 2, null, ["S1", "S2"])], 0, null);
        var line = invoice.Lines[0];
        SalesReturn.Create(invoice, "TH1", DateTime.UtcNow, "Đổi", "Thu ngân", [(line.Id, 1m, ["S1"])]);
        Assert.Throws<BusinessException>(() =>
            SalesReturn.Create(invoice, "TH2", DateTime.UtcNow, "Đổi", "Thu ngân", [(line.Id, 1m, ["S1"])]));
    }

    [Fact]
    public void Invoice_with_returns_cannot_be_cancelled()
    {
        var invoice = NewInvoice();
        invoice.Issue([RetailInvoiceLine.Create(Bottle, 2, null, [])], 0, null);
        SalesReturn.Create(invoice, "TH1", DateTime.UtcNow, "Lỗi", "Thu ngân", [(invoice.Lines[0].Id, 1m, [])]);
        Assert.Throws<BusinessException>(() => invoice.Cancel("Nhập sai", DateTime.UtcNow));
    }
}

public class StockSerialTests
{
    private static StockDocument Doc(string code) => new() { Code = code };

    [Fact]
    public void Cancelling_a_document_reverts_only_its_own_moves()
    {
        var receipt = Doc("PN1");
        var transfer = Doc("CK1");
        var warehouse = Guid.NewGuid();
        var branch = Guid.NewGuid();
        var serial = StockSerial.Receive(branch, Guid.NewGuid(), "SN1", warehouse, receipt, DateTime.UtcNow);
        serial.MoveTo(SerialStatus.InTransit, null, branch, transfer, DateTime.UtcNow);
        serial.MoveTo(SerialStatus.InStock, Guid.NewGuid(), Guid.NewGuid(), transfer, DateTime.UtcNow);

        // The receipt cannot be cancelled while the transfer still holds the unit.
        Assert.Throws<BusinessException>(() => serial.Revert(receipt.Id));

        serial.Revert(transfer.Id);
        Assert.Equal(SerialStatus.InStock, serial.Status);
        Assert.Equal(warehouse, serial.WarehouseId);
        Assert.Equal(branch, serial.BranchId);
        Assert.Equal("PN1", serial.LastDocumentCode);

        serial.Revert(receipt.Id);
        Assert.Equal(SerialStatus.Voided, serial.Status);
    }
}
