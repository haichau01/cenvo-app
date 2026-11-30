namespace Cenvo.Modules.Reports.Domain;

public static class ReportErrors
{
    public const string MonthRangeInvalid = "Tháng bắt đầu phải trước hoặc bằng tháng kết thúc.";
    public static string MonthRangeTooLong(int max) => $"Chỉ xem tối đa {max} tháng một lần. Hãy thu hẹp khoảng tháng.";
    public const string DateRangeInvalid = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.";
    public static string DateRangeTooLong(int max) => $"Chỉ xem tối đa {max} ngày một lần. Hãy thu hẹp khoảng ngày.";
    public const string BranchRequired = "Hãy chọn một chi nhánh để xem mục này.";
}
