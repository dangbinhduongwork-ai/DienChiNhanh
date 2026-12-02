using DienChiNhanh.Core.Entities;
using DienChiNhanh.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Tests;

public class Stage1FeatureTests
{
    [Fact]
    public async Task DashboardService_GetOverviewAsync_ComputesTotalsTrendAndSpikeAlert()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);
        var paymentService = new PaymentService(scope.ContextFactory);
        var dashboardService = new DashboardService(scope.ContextFactory);

        var kh001 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 1, "KH001"));
        var kh002 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 1, "KH002"));

        // Kỳ 01/2026: KH001 dùng 100 kWh (1250 -> 1350), phát hành & thu đủ; KH002 dùng 50 kWh (500 -> 550), phát hành chưa thu
        var r1Jan = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1350);
        var inv1Jan = await invoiceService.IssueAsync(r1Jan.Id);
        await paymentService.RecordFullPaymentAsync(inv1Jan.InvoiceId);

        var r2Jan = await readingService.SaveDraftReadingAsync(kh002.MeterId, 2026, 1, 550);
        await invoiceService.IssueAsync(r2Jan.Id);

        // Kỳ 02/2026: KH001 tăng vọt 180 kWh (1350 -> 1530, +80% > 50% so với 100 kWh) -> phải sinh cảnh báo SpikeAnomaly
        await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 2, 1530);

        var febOverview = await dashboardService.GetOverviewAsync(2026, 2, trendMonths: 6);
        Assert.Equal(3, febOverview.ActiveCustomerCount);
        Assert.Equal(3, febOverview.ActiveMeterCount);
        Assert.Equal(1, febOverview.RecordedReadingCount);
        Assert.Equal(1, febOverview.DraftReadingCount);
        Assert.Equal(180, febOverview.TotalKwh);
        Assert.Equal(6, febOverview.MonthlyTrend.Count);

        var janTrend = febOverview.MonthlyTrend.Single(t => t.Year == 2026 && t.Month == 1);
        Assert.Equal(150, janTrend.TotalKwh);
        Assert.Equal(2, janTrend.InvoiceCount);
        Assert.Equal(inv1Jan.TotalVnd, janTrend.CollectedVnd);

        Assert.Contains(febOverview.Alerts, a => a.Kind == "SpikeAnomaly" && a.CustomerCode == "KH001");
        Assert.Contains(febOverview.Alerts, a => a.Kind == "DraftPending");
        Assert.Contains(febOverview.Alerts, a => a.Kind == "Unrecorded");

        var top = Assert.Single(febOverview.TopConsumers);
        Assert.Equal("KH001", top.CustomerCode);
        Assert.Equal(180, top.ConsumptionKwh);
        Assert.False(top.IsIssued);
    }

    [Fact]
    public async Task InvoiceService_IssueAllDraftsInPeriodAsync_IssuesAllDraftsAndSkipsIssued()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);

        var entries = await readingService.GetEntriesForPeriodAsync(2026, 1);
        var kh001 = entries.Single(e => e.CustomerCode == "KH001");
        var kh002 = entries.Single(e => e.CustomerCode == "KH002");
        var kh003 = entries.Single(e => e.CustomerCode == "KH003");

        // Ghi nháp cả 3 hộ: KH001 (125 kWh = 330.000 đ), KH002 (50 kWh = 110.000 đ), KH003 (100 kWh = 247.500 đ)
        var d1 = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1375);
        await readingService.SaveDraftReadingAsync(kh002.MeterId, 2026, 1, 550);
        await readingService.SaveDraftReadingAsync(kh003.MeterId, 2026, 1, 900);

        // Phát hành riêng KH001 trước
        await invoiceService.IssueAsync(d1.Id);

        // Phát hành hàng loạt phần còn lại -> chỉ phát hành 2 hộ (KH002 + KH003 = 357.500 đ)
        var batch1 = await invoiceService.IssueAllDraftsInPeriodAsync(2026, 1);
        Assert.Equal(2, batch1.IssuedCount);
        Assert.Equal(0, batch1.FailedCount);
        Assert.Equal(357500, batch1.TotalIssuedVnd);
        Assert.Empty(batch1.Errors);

        await using var db = await scope.ContextFactory.CreateDbContextAsync();
        Assert.Equal(3, await db.Invoices.CountAsync());
        Assert.Equal(3, await db.MeterReadings.CountAsync(r => r.Status == ReadingStatus.Issued));

        // Gọi lần 2 không phát sinh thêm hóa đơn nào
        var batch2 = await invoiceService.IssueAllDraftsInPeriodAsync(2026, 1);
        Assert.Equal(0, batch2.IssuedCount);
        Assert.Equal(0, batch2.FailedCount);
    }
}
