using System.Globalization;

namespace DienChiNhanh.Core.Billing;

/// <summary>
/// Định dạng tiền tệ, số nguyên và ngày giờ theo chuẩn Việt Nam (vi-VN).
/// </summary>
public static class CurrencyFormatter
{
    public static readonly CultureInfo ViCulture = CultureInfo.GetCultureInfo("vi-VN");

    public static string FormatVnd(long amountVnd) =>
        string.Format(ViCulture, "{0:N0} đ", amountVnd);

    public static string FormatNumber(long value) =>
        string.Format(ViCulture, "{0:N0}", value);

    public static string FormatDate(DateOnly date) =>
        date.ToString("dd/MM/yyyy", ViCulture);

    public static string FormatDateTime(DateTime dateTime) =>
        dateTime.ToString("dd/MM/yyyy HH:mm", ViCulture);

    public static string FormatVatPercent(int vatBasisPoints)
    {
        var percent = vatBasisPoints / 100m;
        return percent % 1m == 0m
            ? string.Format(ViCulture, "{0:0}%", percent)
            : string.Format(ViCulture, "{0:0.##}%", percent);
    }
}
