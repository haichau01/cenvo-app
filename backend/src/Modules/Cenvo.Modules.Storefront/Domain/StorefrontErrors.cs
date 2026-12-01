namespace Cenvo.Modules.Storefront.Domain;

public static class StorefrontErrors
{
    public const string InvalidRequest = "Yêu cầu đặt món không hợp lệ. Tải lại trang rồi đặt lại.";
    public const string EmptyCart = "Giỏ hàng đang trống. Chọn món rồi đặt lại.";
    public const string TooManyLines = "Một đơn tối đa 20 món. Chia thành hai đơn giúp quán nhé.";
    public const string InvalidQuantity = "Mỗi món đặt từ 1 đến 20 ly.";
    public const string TooManyToppings = "Mỗi ly tối đa 5 loại topping, mỗi loại tối đa 3 phần.";
    public const string NameRequired = "Nhập tên để quán gọi khi món xong.";
    public const string PhoneRequired = "Nhập số điện thoại để quán gọi khi cần.";
    public const string NoteTooLong = "Ghi chú tối đa 200 ký tự.";
    public const string ItemUnavailable = "Có món vừa hết hoặc ngừng bán online. Tải lại menu rồi chọn lại.";
    public const string ToppingUnavailable = "Có topping vừa hết hoặc không dùng được cho món này. Tải lại menu rồi chọn lại.";
    public const string TransferNotOffered = "Quán chưa nhận chuyển khoản online. Chọn trả tại quầy.";
    public const string TooManyOpenOrders = "Số điện thoại này đang có 3 đơn chờ quán xử lý. Đợi quán nhận đơn rồi đặt thêm.";
    public const string NotAwaitingAction = "Đơn này đã được xử lý trên máy khác. Tải lại danh sách.";
    public const string RejectReasonRequired = "Nhập lý do từ chối để báo cho khách.";
    public const string CannotCancel = "Quán đã nhận hoặc đang chờ xác nhận tiền cho đơn này. Gọi quán nếu muốn hủy.";
    public const string NoRefundDue = "Đơn này không có khoản cần hoàn tiền.";
    public const string ShiftNotOpen = "Mở ca thu ngân trước khi nhận tiền chuyển khoản.";
    public const string NameTooLong = "Tên tối đa 60 ký tự.";
    public const string TooManyTableRequests = "Bàn này đang có 5 lượt gọi món chờ quán duyệt. Đợi nhân viên duyệt rồi gọi thêm.";
    public const string TableQrExpired = "Mã QR của bàn đã đổi. Quét mã đang đặt trên bàn hoặc gọi nhân viên.";
    /// <summary>Reject reason shown to the guest (not an error).</summary>
    public const string TablePaidBeforeApproval = "Bàn đã thanh toán trước khi quán duyệt món này. Quét lại mã QR trên bàn nếu muốn gọi thêm.";
    public const string AmountMismatch = "Tổng tiền đơn quán tạo không khớp số khách đã trả. Báo quản lý kiểm tra giá món.";
}
