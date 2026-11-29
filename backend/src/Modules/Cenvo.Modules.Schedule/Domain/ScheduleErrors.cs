namespace Cenvo.Modules.Schedule.Domain;

public static class ScheduleErrors
{
    public const string NoBranch = "Chưa chọn chi nhánh làm việc.";
    public const string TemplateNameRequired = "Nhập tên ca, ví dụ Sáng.";
    public const string TemplateZeroLength = "Giờ bắt đầu và giờ kết thúc ca không được trùng nhau.";
    public const string TemplateTooLong = "Một ca dài tối đa 16 giờ — chia thành hai ca.";
    public const string InvalidMinStaff = "Số người tối thiểu mỗi bộ phận từ 0 đến 50.";
    public const string TemplateInactive = "Ca này đã ngừng dùng — bật lại trong \"Ca làm\" hoặc chọn ca khác.";
    public const string StaffNotInBranch = "Nhân viên không làm ở chi nhánh này hoặc tài khoản đã khóa.";
    public const string AlreadyAssigned = "Nhân viên đã có trong ca này.";
    public const string PastDayLocked = "Không sửa lịch của ngày đã qua — lịch cũ dùng để đối chiếu chấm công.";
    public const string InvalidMaxWeeklyHours = "Giờ làm tối đa mỗi tuần từ 1 đến 168.";
    public const string InvalidRange = "Khoảng ngày không hợp lệ — tối đa 31 ngày.";
    public const string InvalidLeadHours = "Số giờ báo trước từ 0 đến 168.";
    public static string TooLate(int hours) => $"Phải gửi trước giờ vào ca ít nhất {hours} giờ — gấp thì báo trực tiếp quản lý.";
    public const string ShiftStarted = "Ca đã bắt đầu — không đổi được nữa.";
    public const string ShiftGone = "Ca này đã bị gỡ hoặc đổi người — yêu cầu không còn dùng được.";
    public const string NotYourShift = "Đây không phải ca của bạn.";
    public const string NotPending = "Yêu cầu này đã được xử lý.";
    public const string OwnRequest = "Không tự duyệt yêu cầu của chính mình — nhờ chủ quán.";
    public const string ReasonRequired = "Nhập lý do.";
    public const string SwapWithSelf = "Chọn một đồng nghiệp khác để đổi ca.";
    public const string SwapPeerShift = "Ca muốn đổi lại không phải của đồng nghiệp này hoặc không cùng chi nhánh.";
    public const string SwapOpen = "Ca này đang có yêu cầu đổi chưa xong — rút yêu cầu cũ trước.";
    public const string LeaveOpen = "Ca này đã có đơn nghỉ.";
    public const string LeaveOnHoliday = "Ngày lễ không cần xin phép — vẫn được tính công. Nhờ quản lý gỡ ca nếu bạn nghỉ.";
    public const string ClaimOpen = "Bạn đã đăng ký ca này.";
    public const string ClaimNotShort = "Ca này đã đủ người cho bộ phận của bạn.";
    public const string AvailabilityRange = "Chỉ báo lịch rảnh từ hôm nay đến 5 tuần tới.";
    public const string AvailabilityTimes = "Nhập cả giờ bắt đầu và giờ kết thúc (cùng ngày), hoặc để trống cả hai nếu rảnh cả ngày.";
    public const string Concurrency = "Yêu cầu vừa được người khác cập nhật. Tải lại rồi thử lại.";

    public static string Overlap(string employee, string shift, DateOnly date, string branch) =>
        $"{employee} đã có ca {shift} ngày {date:dd/MM/yyyy} tại {branch} trùng giờ — bỏ ca đó trước hoặc chọn người khác.";
}
