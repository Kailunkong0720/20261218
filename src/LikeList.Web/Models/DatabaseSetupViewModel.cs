using System.ComponentModel.DataAnnotations;
using LikeList.Common;
using LikeList.Common.Models;

namespace LikeList.Web.Models;

/// <summary>
/// 資料庫設定頁的表單。
/// 這裡的檢查是為了馬上提示使用者，業務層還會再檢查一次。
/// 其他欄位有預設值，通常只要填 SQL Server 位置和密碼。
/// </summary>
public class DatabaseSetupViewModel : IValidatableObject
{
    [Display(Name = "SQL Server 位置")]
    [Required(ErrorMessage = "請輸入 SQL Server 位置。")]
    [StringLength(ValidationRules.ServerMaxLength, ErrorMessage = "SQL Server 位置最多 {1} 個字。")]
    [RegularExpression(ValidationRules.ServerPattern, ErrorMessage = "SQL Server 位置格式不正確。")]
    public string? Server { get; set; }

    /// <summary>true 是 Windows 驗證，false 是 SQL Server 驗證</summary>
    [Display(Name = "驗證方式")]
    public bool UseWindowsAuthentication { get; set; }

    [Display(Name = "帳號")]
    [StringLength(ValidationRules.SqlLoginMaxLength, ErrorMessage = "帳號最多 {1} 個字。")]
    public string? UserName { get; set; } = "sa";

    [Display(Name = "密碼")]
    [DataType(DataType.Password)]
    [StringLength(ValidationRules.SqlLoginMaxLength, ErrorMessage = "密碼最多 {1} 個字。")]
    public string? Password { get; set; }

    [Display(Name = "資料庫名稱")]
    [Required(ErrorMessage = "請輸入資料庫名稱。")]
    [StringLength(ValidationRules.DatabaseNameMaxLength, ErrorMessage = "資料庫名稱最多 {1} 個字。")]
    [RegularExpression(ValidationRules.DatabaseNamePattern, ErrorMessage = "資料庫名稱需以英文字母開頭，只能包含英文字母、數字與底線。")]
    public string? DatabaseName { get; set; } = "LikeListDB";

    [Display(Name = "匯入範例資料")]
    public bool CreateSampleData { get; set; } = true;

    /// <summary>選擇 SQL Server 驗證時，帳號和密碼才是必填</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (UseWindowsAuthentication)
        {
            yield break;
        }

        if (string.IsNullOrWhiteSpace(UserName))
        {
            yield return new ValidationResult("使用 SQL Server 驗證時，請輸入帳號。", [nameof(UserName)]);
        }

        if (string.IsNullOrEmpty(Password))
        {
            yield return new ValidationResult("使用 SQL Server 驗證時，請輸入密碼。", [nameof(Password)]);
        }
    }

    public DatabaseSetupRequest ToRequest() => new()
    {
        Server = Server ?? string.Empty,
        UseWindowsAuthentication = UseWindowsAuthentication,
        UserName = UserName ?? string.Empty,
        Password = Password ?? string.Empty,
        DatabaseName = DatabaseName ?? string.Empty,
        CreateSampleData = CreateSampleData
    };
}
