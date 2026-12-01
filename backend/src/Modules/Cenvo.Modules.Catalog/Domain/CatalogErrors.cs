namespace Cenvo.Modules.Catalog.Domain;

public static class CatalogErrors
{
    public static string DuplicateCode(string code) => $"Mã sản phẩm '{code}' đã tồn tại, hãy chọn mã khác.";
    public static string MissingConversion(string product) =>
        $"Sản phẩm '{product}' chưa khai báo quy đổi cho đơn vị này — thêm ở mục Đơn vị quy đổi của sản phẩm.";
    public const string SerialNeedsStock = "Chỉ hàng hóa (gia dụng) có theo dõi tồn kho mới quản lý được serial.";
    public const string InvalidWarranty = "Thời gian bảo hành phải từ 0 đến 120 tháng.";
    public const string SerialLocked = "Sản phẩm đã phát sinh kho nên không bật/tắt được quản lý serial.";
    public const string BaseUnitLocked = "Sản phẩm đã phát sinh kho nên không đổi được đơn vị cơ sở.";
    public const string DescriptionTooLong = "Mô tả dài quá 1.000 ký tự. Rút gọn lại rồi lưu.";
    public const string NoImage = "Chưa chọn ảnh. Chọn một ảnh JPG, PNG hoặc WebP.";
    public const string ImageTooLarge = "Ảnh lớn hơn 1 MB. Chọn ảnh nhỏ hơn hoặc chụp lại với độ phân giải thấp hơn.";
    public const string NotAnImage = "Tệp không phải ảnh JPG, PNG hoặc WebP. Chọn lại ảnh.";
}
