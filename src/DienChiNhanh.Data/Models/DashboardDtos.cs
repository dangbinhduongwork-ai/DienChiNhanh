namespace DienChiNhanh.Data.Models;

public sealed record MonthlyTrendPointDto(
    int Year,
    int Month,
    string Label,
    long TotalKwh,
    long ReceivableVnd,
    long CollectedVnd,
    int InvoiceCount);

public sealed record DashboardAlertDto(
    string Kind,
    string Severity,
    string Title,
    string Description,
    string? CustomerCode,
    string TargetTab,
    int? ReadingId,
    int? InvoiceId);

public sealed record TopConsumerDto(
    string CustomerCode,
    string CustomerName,
    int ConsumptionKwh,
    long? TotalVnd,
    bool IsIssued,
    bool IsPaid);

public sealed record DashboardOverviewDto(
    int Year,
    int Month,
    int ActiveCustomerCount,
    int ActiveMeterCount,
    int RecordedReadingCount,
    int DraftReadingCount,
    int IssuedInvoiceCount,
    int PaidInvoiceCount,
    int UnpaidInvoiceCount,
    long TotalKwh,
    long TotalReceivableVnd,
    long TotalCollectedVnd,
    long TotalRemainingVnd,
    IReadOnlyList<MonthlyTrendPointDto> MonthlyTrend,
    IReadOnlyList<DashboardAlertDto> Alerts,
    IReadOnlyList<TopConsumerDto> TopConsumers);

public sealed record BatchIssueResultDto(
    int IssuedCount,
    int FailedCount,
    long TotalIssuedVnd,
    IReadOnlyList<string> Errors);
