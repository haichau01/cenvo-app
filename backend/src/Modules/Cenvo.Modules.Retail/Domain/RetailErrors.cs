namespace Cenvo.Modules.Retail.Domain;

public static class RetailErrors
{
    public const string NoBranch = "Chưa chọn chi nhánh làm việc.";
    public const string GroupNameRequired = "Nhập tên nhóm khách.";
    public const string GroupNameTaken = "Tên nhóm khách đã có — chọn tên khác.";
    public const string GroupInUse = "Nhóm còn khách hàng — chuyển khách sang nhóm khác trước khi xóa.";
    public const string InvalidPrice = "Giá phải từ 0 trở lên.";
    public const string CustomerNameRequired = "Nhập tên khách hàng.";
    public const string CustomerPhoneRequired = "Nhập số điện thoại khách hàng.";
    public const string InvalidPhone = "Số điện thoại không hợp lệ — nhập 9 đến 11 chữ số.";
    public const string PhoneTaken = "Số điện thoại đã thuộc khách hàng khác — tìm khách đó thay vì tạo mới.";
    public const string InvalidCreditLimit = "Hạn mức nợ phải từ 0 trở lên.";
    public const string CustomerHasDebt = "Khách còn nợ — thu hết nợ trước khi xóa.";
    public const string NoLines = "Hóa đơn chưa có hàng.";
    public const string QuantityMustBePositive = "Số lượng phải lớn hơn 0.";
    public const string NotMerchandise = "Chỉ bán được sản phẩm thuộc loại hàng hóa (gia dụng) ở quầy này.";
    public const string InvalidDiscount = "Giảm giá phải từ 0 đến tổng tiền hàng.";
    public const string InvalidAmount = "Số tiền phải lớn hơn 0 và là số nguyên đồng.";
    public const string OverPaid = "Tiền khách trả vượt số phải thu — nhập đúng số tiền thu (tiền thối không ghi vào sổ).";
    public const string DebtNeedsCustomer = "Khách trả thiếu — chọn khách hàng để ghi nợ, hoặc thu đủ tiền.";
    public const string ApprovalRequired =
        "Sửa giá bán hoặc giảm giá trên 10% cần quản lý duyệt — nhờ quản lý nhập tài khoản của họ.";
    public const string InvoiceCancelled = "Hóa đơn đã hủy.";
    public const string CancelReasonRequired = "Nhập lý do hủy.";
    public const string InvoiceHasReturns = "Hóa đơn đã có phiếu trả hàng — hủy các phiếu trả trước.";
    public const string InvoiceHasCollections = "Hóa đơn đã có phiếu thu nợ — hủy các phiếu thu đó trước.";
    public const string ReturnReasonRequired = "Nhập lý do trả hàng.";
    public const string ReturnLineNotFound = "Dòng hàng trả không thuộc hóa đơn này.";
    public const string ReturnTooMany = "Số lượng trả vượt số lượng còn lại trên hóa đơn.";
    public const string ReturnCancelled = "Phiếu trả hàng đã hủy trước đó.";
    public const string CollectNoDebt = "Khách không còn nợ ở chi nhánh này.";
    public const string CollectTooMuch = "Số tiền thu vượt số khách đang nợ.";
    public const string PayTooMuch = "Số tiền trả vượt số đang nợ nhà cung cấp.";
    public const string EntryInFuture = "Ngày thu/chi không được sau thời điểm hiện tại.";
    public const string NoteRequired = "Nhập nội dung thu/chi.";
    public const string EntryCancelled = "Phiếu thu/chi đã hủy trước đó.";
    public const string EntryFromDocument = "Phiếu này sinh từ hóa đơn/phiếu trả hàng — hủy chứng từ gốc thay vì hủy phiếu.";
    public const string NotEnoughFund = "Quỹ không đủ tiền để chi — kiểm tra lại số dư.";
    public const string ProblemRequired = "Nhập tình trạng hỏng của máy.";
    public const string ResolutionRequired = "Nhập kết quả xử lý bảo hành.";
    public const string WarrantyClosed = "Phiếu bảo hành đã trả khách hoặc đã hủy.";
    public const string WarrantyNotReady = "Phiếu bảo hành chưa xử lý xong.";
    public const string SerialNotOnLine = "Serial không thuộc dòng hàng này.";
    public const string Changed = "Chứng từ vừa được máy khác cập nhật. Tải lại rồi thử lại.";

    public static string SerialCountMismatch(string product, decimal quantity, int serials) =>
        $"'{product}' quản lý serial: số lượng {quantity:0.###} nhưng chọn {serials} serial — chọn đúng một serial cho mỗi máy.";
    public static string SerialNotAllowed(string product) => $"'{product}' không quản lý serial — bỏ danh sách serial.";
    public static string CreditLimitExceeded(decimal limit, decimal debtAfter) =>
        $"Vượt hạn mức nợ của khách ({limit:N0}đ; nợ sau hóa đơn này {debtAfter:N0}đ) — thu thêm tiền hoặc nhờ quản lý nâng hạn mức.";
}
