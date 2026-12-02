namespace DienChiNhanh.Core.Billing;

/// <summary>
/// Ngoại lệ xác thực nghiệp vụ với thông báo tiếng Việt thân thiện cho người dùng.
/// </summary>
public sealed class DomainValidationException : Exception
{
    public string? FieldName { get; }

    public DomainValidationException(string message, string? fieldName = null)
        : base(message)
    {
        FieldName = fieldName;
    }
}
