namespace Cenvo.Modules.Payroll.Domain;

public static class PayrollErrors
{
    public const string MonthNotOver = "Chỉ chốt lương được khi tháng đã kết thúc.";
    public const string AlreadyLocked = "Tháng này đã chốt lương.";
    public const string LaterMonthLocked = "Đã chốt lương một tháng sau tháng này — không chốt lùi được.";
    public static string PreviousNotLocked(DateOnly month) => $"Chốt lương tháng {month:MM/yyyy} trước (chốt lần lượt từng tháng).";
    public const string NothingToPay = "Tháng này chưa có ai để tính lương.";
    public const string NotLocked = "Bảng lương này đã hủy.";
    public const string ReasonRequired = "Nhập lý do hủy chốt.";
    public const string HasPaid = "Đã trả lương cho người trong bảng — không hủy chốt được.";
    public const string NotLatest = "Chỉ hủy chốt được bảng lương của tháng chốt gần nhất.";
    public const string AlreadyPaid = "Phiếu lương này đã trả.";
    public const string Concurrency = "Bảng lương vừa được máy khác cập nhật. Tải lại rồi thử lại.";
    public static string MonthLocked(DateOnly month) =>
        $"Tháng {month:MM/yyyy} đã chốt lương — không ghi thêm hay sửa được. Cần bù hoặc trừ thì ghi thưởng/phạt vào tháng hiện tại.";
}
