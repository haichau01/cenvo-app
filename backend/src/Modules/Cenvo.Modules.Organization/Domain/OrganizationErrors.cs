namespace Cenvo.Modules.Organization.Domain;

public static class OrganizationErrors
{
    public const string WrongCredentials = "Sai tên đăng nhập hoặc mật khẩu.";
    public const string SessionExpired = "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.";
    public const string UserLocked = "Tài khoản đã bị khóa, liên hệ quản lý.";
    public const string NoBranchAccess = "Bạn không có quyền làm việc ở chi nhánh này.";
    public const string InvalidRole = "Vai trò không hợp lệ.";
    public const string PasswordRequired = "Cần nhập mật khẩu cho tài khoản mới.";
    public const string InvalidUserName = "Tên đăng nhập gồm 3–50 ký tự: chữ không dấu, số, dấu chấm, gạch ngang hoặc gạch dưới.";
    public const string UserNameTaken = "Tên đăng nhập đã có người dùng — chọn tên khác.";
    public const string FullNameRequired = "Nhập họ tên.";
    public const string PasswordTooShort = "Mật khẩu cần ít nhất 6 ký tự.";
    public const string UnknownBranch = "Chi nhánh được chọn không tồn tại hoặc đã ngừng hoạt động.";
    public const string InvalidPin = "Mã PIN gồm 4 đến 6 chữ số.";
    public const string PinNotSet = "Nhân viên chưa đặt mã PIN — đặt trong \"Tài khoản của tôi\" hoặc quét mã QR.";
    public const string PinLocked = "Nhập sai PIN quá 5 lần — thử lại sau 15 phút hoặc quét mã QR.";
    public const string WrongPin = "Sai mã PIN.";
    public const string WrongPassword = "Mật khẩu hiện tại không đúng.";
    public const string InvalidAppName = "Tên ứng dụng không được để trống và tối đa 40 ký tự.";
    public const string NoLogo = "Chưa chọn ảnh logo.";
    public const string LogoTooLarge = "Logo tối đa 512 KB — thu nhỏ ảnh rồi tải lại.";
    public const string LogoNotImage = "Logo phải là ảnh PNG, JPG hoặc WebP.";
    public const string UnknownBank = "Chọn ngân hàng trong danh sách.";
    public const string InvalidAccountNumber = "Số tài khoản chỉ gồm chữ số, từ 6 đến 19 số. Kiểm tra lại trên app ngân hàng.";
    public const string InvalidAccountName = "Nhập tên chủ tài khoản (tối đa 50 ký tự) đúng như ngân hàng ghi.";
    public const string NotBranchManager = "Tài khoản này không phải quản lý của chi nhánh — nhờ quản lý chi nhánh nhập tài khoản của họ.";
}
