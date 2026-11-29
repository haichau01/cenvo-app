namespace Cenvo.Modules.Equipment.Domain;

public static class EquipmentErrors
{
    public const string NoBranch = "Chưa chọn chi nhánh làm việc.";
    public const string NameRequired = "Nhập tên thiết bị.";
    public const string CodeRequired = "Nhập mã tài sản.";
    public const string CodeTaken = "Mã tài sản đã được dùng ở chi nhánh này — chọn mã khác.";
    public const string InvalidPrice = "Giá mua và giá trị thu hồi phải từ 0 trở lên, giá trị thu hồi không lớn hơn giá mua.";
    public const string InvalidUsefulMonths = "Thời gian khấu hao phải từ 1 đến 600 tháng.";
    public const string PurchaseInFuture = "Ngày mua không được sau hôm nay.";
    public const string AssetRetired = "Thiết bị đã thanh lý — không ghi nhận thêm được.";
    public const string RetireReasonRequired = "Nhập lý do thanh lý.";
    public const string RetireBeforePurchase = "Ngày thanh lý phải từ ngày mua trở đi và không sau hôm nay.";
    public const string RetireHasOpenWork = "Thiết bị còn phiếu sửa chữa chưa xong — hoàn tất hoặc hủy trước khi thanh lý.";
    public const string InvalidRunHours = "Số giờ chạy phải từ 0 trở lên.";
    public const string RunNoteRequired = "Nhập ghi chú cho lần chỉnh giờ chạy (vd. đọc đồng hồ máy).";
    public const string InvalidUsageMinutes = "Số phút chạy cho mỗi dịch vụ phải từ 1 đến 600.";
    public const string DuplicateUsage = "Mỗi dịch vụ chỉ khai báo một lần cho một thiết bị.";
    public const string PlanNameRequired = "Nhập tên hạng mục bảo trì.";
    public const string PlanIntervalRequired = "Nhập chu kỳ theo ngày, theo giờ chạy, hoặc cả hai (số dương).";
    public const string PlanInactive = "Hạng mục bảo trì đã ngừng áp dụng.";
    public const string TitleRequired = "Nhập nội dung sự cố hoặc công việc.";
    public const string AssigneeRequired = "Nhập người hoặc đơn vị được giao sửa.";
    public const string WorkClosed = "Phiếu đã hoàn tất hoặc đã hủy — không sửa được nữa.";
    public const string WorkCancelled = "Phiếu đã hủy trước đó.";
    public const string CancelReasonRequired = "Nhập lý do hủy.";
    public const string InvalidCost = "Chi phí phải từ 0 trở lên.";
    public const string DoneDateInvalid = "Ngày thực hiện không được trước ngày báo hỏng và không sau hôm nay.";
    public const string PartQuantityMustBePositive = "Số lượng phụ tùng phải lớn hơn 0.";
    public const string PlanOfOtherAsset = "Hạng mục bảo trì không thuộc thiết bị này.";
    public const string WorkChanged = "Phiếu vừa được máy khác cập nhật. Tải lại rồi thử lại.";
}
