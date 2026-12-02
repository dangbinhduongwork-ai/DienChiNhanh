namespace DienChiNhanh.Desktop.WebBridge;

/// <summary>
/// Lưu trạng thái kết nối SQL Server hiện tại của phiên ứng dụng.
/// </summary>
public sealed class DatabaseConnectionState
{
    public bool IsInitializing { get; set; } = true;
    public bool IsConnected { get; set; }
    public string? ConnectionError { get; set; }
}
