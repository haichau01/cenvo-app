namespace Cenvo.Modules.Payroll.Application.Payrolls;

/// <summary>What the owner should look at before locking a draft payslip. Only warns — locking is never blocked.</summary>
public static class DraftWarnings
{
    public static string[] For(bool hasProfile, bool hasRate, TimesheetTotals? t, Payslip slip)
    {
        var warnings = new List<string>();
        if (!hasProfile) warnings.Add("Chưa có hồ sơ nhân sự — chưa có lương cứng.");
        else if (!hasRate) warnings.Add("Chưa có mức lương áp dụng cho tháng này.");
        if (t is { PendingApprovals: > 0 }) warnings.Add($"{t.PendingApprovals} lượt chấm công chờ duyệt (chưa tính công).");
        if (t is { ForgottenCheckOuts: > 0 }) warnings.Add($"{t.ForgottenCheckOuts} lượt quên chấm ra.");
        if (t is { UnreviewedOvertimeMinutes: > 0 }) warnings.Add($"{t.UnreviewedOvertimeMinutes} phút tăng ca chưa duyệt (chưa trả).");
        if (slip.NetPay < 0) warnings.Add("Thực lĩnh âm — tạm ứng hoặc khoản trừ lớn hơn lương tháng.");
        return warnings.ToArray();
    }
}
