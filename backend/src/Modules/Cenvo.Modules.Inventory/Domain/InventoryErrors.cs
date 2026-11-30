namespace Cenvo.Modules.Inventory.Domain;

public static class InventoryErrors
{
    public const string NoBranch = "Chưa chọn chi nhánh làm việc.";
    public const string NoWarehouse = "Chi nhánh chưa có kho — tạo kho trước khi bán hàng hoặc nhập xuất.";
    public const string WarehouseNotInBranch = "Kho không thuộc chi nhánh hiện tại.";
    public const string NotManualType = "Loại chứng từ này không được tạo thủ công.";
    public const string TypeCannotChange = "Không đổi được loại chứng từ — hãy tạo phiếu mới.";
    public const string TransferTargetRequired = "Chọn kho đến khác kho đi.";
    public const string QuantityMustBePositive = "Số lượng phải lớn hơn 0.";
    public const string StocktakeDuplicateProduct = "Phiếu kiểm kê không được trùng sản phẩm.";
    public const string NotDraft = "Chỉ sửa hoặc duyệt được chứng từ nháp.";
    public const string DeleteOnlyDraft = "Chỉ xóa được chứng từ nháp — chứng từ đã duyệt thì dùng Hủy.";
    public const string NoLines = "Chứng từ chưa có dòng hàng.";
    public const string NotAwaitingReceipt = "Phiếu không ở trạng thái chờ nhận.";
    public const string OnlyDestinationReceives = "Chỉ chi nhánh có kho đến mới được xác nhận nhận hàng.";
    public const string OnlyPostedCanBeCancelled = "Chỉ hủy được chứng từ đã duyệt.";
    public const string SaleIssueCancelFromInvoice = "Phiếu xuất bán được hủy từ hóa đơn bán hàng.";
    public const string UnsupportedType = "Loại chứng từ không được hỗ trợ.";

    public static string SerialCountMismatch(string product, decimal quantity, int serials) =>
        $"'{product}' quản lý serial: số lượng {quantity:0.###} nhưng nhập {serials} serial — nhập đúng một serial cho mỗi máy.";
    public static string SerialNotAllowed(string product) => $"'{product}' không quản lý serial — bỏ danh sách serial.";
    public static string SerialDuplicateInDocument(string serial) => $"Serial {serial} bị nhập trùng trong phiếu.";
    public static string SerialTooLong(string serial) => $"Serial {serial} quá dài (tối đa 100 ký tự).";
    public static string SerialAlreadyExists(string product, string serial) =>
        $"Serial {serial} của '{product}' đã có trong hệ thống — kiểm tra lại máy hoặc hủy phiếu nhập cũ trước.";
    public static string SerialNotInStock(string product, string serial) =>
        $"Serial {serial} của '{product}' không có trong kho này — chọn serial đang tồn.";
    public static string SerialNotSold(string serial) => $"Serial {serial} không ở trạng thái đã bán nên không nhận trả được.";
    public static string SerialMovedLater(string serial, string laterDocument) =>
        $"Serial {serial} đã có giao dịch sau ({laterDocument}) — hủy chứng từ đó trước.";
    public static string SerialInStocktake(string product) =>
        $"'{product}' quản lý serial nên không kiểm kê bằng số lượng — dùng phiếu nhập hoặc xuất hủy theo serial để chỉnh lệch.";

    public static string NotTracked(string product) => $"'{product}' không quản lý tồn kho nên không nhập/xuất được.";

    public static string NotEnoughStock(decimal onHand, decimal issue) =>
        $"Không đủ tồn kho để xuất (tồn {onHand:0.###}, cần xuất {issue:0.###}). Kiểm tra lại số lượng hoặc nhập thêm hàng.";
}
