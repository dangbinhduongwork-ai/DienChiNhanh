namespace DienChiNhanh.Core.Billing;

/// <summary>
/// Tiện ích xử lý kỳ hóa đơn theo tháng/năm.
/// </summary>
public static class PeriodHelper
{
    public static void ValidatePeriod(int year, int month)
    {
        if (year < 2000 || year > 2100)
        {
            throw new DomainValidationException("Năm của kỳ phải nằm trong khoảng 2000 – 2100.", "Year");
        }

        if (month < 1 || month > 12)
        {
            throw new DomainValidationException("Tháng của kỳ phải từ 1 đến 12.", "Month");
        }
    }

    public static DateOnly GetPeriodStartDate(int year, int month)
    {
        ValidatePeriod(year, month);
        return new DateOnly(year, month, 1);
    }

    public static (int Year, int Month) GetPreviousPeriod(int year, int month)
    {
        ValidatePeriod(year, month);
        return month == 1 ? (year - 1, 12) : (year, month - 1);
    }

    public static int ComparePeriods(int yearA, int monthA, int yearB, int monthB)
    {
        var keyA = yearA * 12 + monthA;
        var keyB = yearB * 12 + monthB;
        return keyA.CompareTo(keyB);
    }

    public static string FormatPeriod(int year, int month) => $"{month:00}/{year:0000}";
}
