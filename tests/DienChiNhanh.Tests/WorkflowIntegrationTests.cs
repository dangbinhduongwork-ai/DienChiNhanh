using DienChiNhanh.Core.Billing;
using DienChiNhanh.Core.Entities;
using DienChiNhanh.Data.Models;
using DienChiNhanh.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Tests;

public class WorkflowIntegrationTests
{
    [Fact]
    public async Task SaveDraftReading_MissingOrDraftPreviousPeriod_ReportsExactMissingPeriod()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var readingService = new ReadingService(scope.ContextFactory);

        var kh001 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 2, "KH001"));
        Assert.Contains("01/2026", kh001.BlockingReason);

        var ex1 = await Assert.ThrowsAsync<DomainValidationException>(() =>
            readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 2, 1400));
        Assert.Contains("01/2026", ex1.Message);

        // Nếu tháng 01/2026 mới chỉ là bản nháp (chưa phát hành), tháng 02/2026 vẫn bị chặn
        await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1375);
        var ex2 = await Assert.ThrowsAsync<DomainValidationException>(() =>
            readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 2, 1400));
        Assert.Contains("01/2026", ex2.Message);
    }

    [Fact]
    public async Task PreviewAndIssue_MissingApplicableTariff_KeepsReadingAsDraftAndExplainsReason()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var customerService = new CustomerMeterService(scope.ContextFactory);
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);

        // Tạo hộ bắt đầu từ 12/2025 (trước ngày hiệu lực biểu giá seed 01/01/2026)
        var created = await customerService.SaveAsync(new SaveCustomerMeterRequest(
            CustomerId: null,
            MeterId: null,
            CustomerCode: "KH010",
            FullName: "Phạm Văn Mười",
            Address: "10 Đường Test",
            MeterSerialNumber: "CT-2025-0010",
            StartYear: 2025,
            StartMonth: 12,
            InitialIndex: 100));

        var draft = await readingService.SaveDraftReadingAsync(created.MeterId, 2025, 12, 150);

        var previewEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
            invoiceService.PreviewByReadingAsync(draft.Id));
        Assert.Contains("12/2025", previewEx.Message);

        var issueEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
            invoiceService.IssueAsync(draft.Id));
        Assert.Contains("12/2025", issueEx.Message);

        await using var db = await scope.ContextFactory.CreateDbContextAsync();
        var readingInDb = await db.MeterReadings.AsNoTracking().SingleAsync(r => r.Id == draft.Id);
        Assert.Equal(ReadingStatus.Draft, readingInDb.Status);
        Assert.Equal(0, await db.Invoices.CountAsync());
    }

    [Fact]
    public async Task Payment_RecordTwiceAndZeroVndInvoice_EnforcesSinglePaymentAndMarksZeroAsPaid()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);
        var paymentService = new PaymentService(scope.ContextFactory);

        var kh001 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 1, "KH001"));
        var kh002 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 1, "KH002"));

        // KH001: 1250 -> 1250 (0 kWh, 0 đ)
        var draftZero = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1250);
        var issuedZero = await invoiceService.IssueAsync(draftZero.Id);
        Assert.Equal(0, issuedZero.TotalVnd);
        Assert.False(issuedZero.IsPaid);

        var zeroPayment = await paymentService.RecordFullPaymentAsync(issuedZero.InvoiceId);
        Assert.Equal(0, zeroPayment.AmountVnd);

        var reloadedZero = await invoiceService.GetDetailAsync(issuedZero.InvoiceId);
        Assert.NotNull(reloadedZero);
        Assert.True(reloadedZero.IsPaid);

        // Thu lần 2 bị chặn
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            paymentService.RecordFullPaymentAsync(issuedZero.InvoiceId));

        // KH002: 500 -> 550 (50 kWh = 110.000 đ), thu 1 lần
        var draft50 = await readingService.SaveDraftReadingAsync(kh002.MeterId, 2026, 1, 550);
        var issued50 = await invoiceService.IssueAsync(draft50.Id);
        var payment50 = await paymentService.RecordFullPaymentAsync(issued50.InvoiceId);
        Assert.Equal(110000, payment50.AmountVnd);

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            paymentService.RecordFullPaymentAsync(issued50.InvoiceId));

        await using var db = await scope.ContextFactory.CreateDbContextAsync();
        Assert.Equal(2, await db.Payments.CountAsync());
    }

    [Fact]
    public async Task SnapshotAndTariffLock_ChangingCustomerNameAndAddingTariffAfterIssue_PreservesOldInvoice()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var customerService = new CustomerMeterService(scope.ContextFactory);
        var tariffService = new TariffService(scope.ContextFactory);
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);

        // Phát hành KH001 kỳ 01/2026
        var kh001 = Assert.Single(await customerService.SearchAsync("KH001"));
        var draft1 = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1375);
        var inv1 = await invoiceService.IssueAsync(draft1.Id);

        // Đổi tên và địa chỉ KH001 sau phát hành
        await customerService.SaveAsync(new SaveCustomerMeterRequest(
            CustomerId: kh001.CustomerId,
            MeterId: kh001.MeterId,
            CustomerCode: kh001.CustomerCode,
            FullName: "Nguyễn Văn An (Đã đổi tên)",
            Address: "999 Địa chỉ mới",
            MeterSerialNumber: kh001.MeterSerialNumber,
            StartYear: kh001.StartYear,
            StartMonth: kh001.StartMonth,
            InitialIndex: kh001.InitialIndex));

        // Kiểm tra biểu giá 01/01/2026 đã bị khóa sửa
        var tariffs = await tariffService.GetAllAsync();
        var janTariff = Assert.Single(tariffs);
        Assert.True(janTariff.IsLocked);

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            tariffService.SaveAsync(new SaveTariffVersionRequest(
                Id: janTariff.Id,
                EffectiveFrom: janTariff.EffectiveFrom,
                SourceLabel: "Sửa lén",
                VatBasisPoints: 800,
                Tiers: janTariff.Tiers)));

        // Tạo biểu giá mới từ 01/02/2026
        await tariffService.SaveAsync(new SaveTariffVersionRequest(
            Id: null,
            EffectiveFrom: new DateOnly(2026, 2, 1),
            SourceLabel: "Giá minh họa tháng 02/2026",
            VatBasisPoints: 1000,
            Tiers:
            [
                new TariffTierSpec(1, 50, 2200),
                new TariffTierSpec(2, null, 3500)
            ]));

        // Đọc lại hóa đơn kỳ 01/2026 -> giữ nguyên tên cũ, địa chỉ cũ và số tiền cũ
        var reloadedInv1 = await invoiceService.GetDetailAsync(inv1.InvoiceId);
        Assert.NotNull(reloadedInv1);
        Assert.Equal("Nguyễn Văn An", reloadedInv1.CustomerNameSnapshot);
        Assert.Equal("123 Đường Lê Lợi, Phường Bến Nghé, Quận 1", reloadedInv1.CustomerAddressSnapshot);
        Assert.Equal(330000, reloadedInv1.TotalVnd);

        // Kỳ 02/2026 lấy chỉ số mới kỳ 1 (1375) làm chỉ số cũ, áp biểu giá mới 01/02/2026
        var draft2 = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 2, 1435); // 60 kWh
        Assert.Equal(1375, draft2.OldIndex);
        Assert.Equal(60, draft2.ConsumptionKwh);

        var inv2 = await invoiceService.IssueAsync(draft2.Id);
        // 50*2200 + 10*3500 = 110.000 + 35.000 = 145.000; VAT 10% = 14.500 -> 159.500
        Assert.Equal(145000, inv2.SubtotalVnd);
        Assert.Equal(14500, inv2.VatAmountVnd);
        Assert.Equal(159500, inv2.TotalVnd);
    }

    [Fact]
    public async Task ReportService_WithOnePaidAndOneUnpaidInvoice_ComputesExactTotalsAndFilters()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);
        var paymentService = new PaymentService(scope.ContextFactory);
        var reportService = new ReportService(scope.ContextFactory);
        var customerService = new CustomerMeterService(scope.ContextFactory);

        var kh001 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 1, "KH001"));
        var kh002 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 1, "KH002"));

        // KH001: 125 kWh = 330.000 đ -> Đã thu
        var d1 = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1375);
        var i1 = await invoiceService.IssueAsync(d1.Id);
        await paymentService.RecordFullPaymentAsync(i1.InvoiceId);

        // KH002: 50 kWh = 110.000 đ -> Chưa thu
        var d2 = await readingService.SaveDraftReadingAsync(kh002.MeterId, 2026, 1, 550);
        var i2 = await invoiceService.IssueAsync(d2.Id);

        // Ngừng sử dụng KH002 sau khi có lịch sử không làm mất báo cáo
        await customerService.SetActiveAsync(kh002.MeterId, false);

        var allReport = await reportService.GetPeriodReportAsync(2026, 1, PeriodReportFilter.All);
        Assert.Equal(175, allReport.TotalKwh);
        Assert.Equal(440000, allReport.TotalReceivableVnd);
        Assert.Equal(330000, allReport.TotalCollectedVnd);
        Assert.Equal(110000, allReport.TotalRemainingVnd);
        Assert.Equal(2, allReport.InvoiceCount);
        Assert.Equal(1, allReport.PaidCount);
        Assert.Equal(1, allReport.UnpaidCount);
        Assert.Equal(2, allReport.Rows.Count);

        var paidOnly = await reportService.GetPeriodReportAsync(2026, 1, PeriodReportFilter.Paid);
        var paidRow = Assert.Single(paidOnly.Rows);
        Assert.Equal("KH001", paidRow.CustomerCode);
        Assert.Equal(440000, paidOnly.TotalReceivableVnd);
        Assert.Equal(110000, paidOnly.TotalRemainingVnd);

        var unpaidOnly = await reportService.GetPeriodReportAsync(2026, 1, PeriodReportFilter.Unpaid);
        var unpaidRow = Assert.Single(unpaidOnly.Rows);
        Assert.Equal("KH002", unpaidRow.CustomerCode);
        Assert.Equal(i2.InvoiceNumber, unpaidRow.InvoiceNumber);
    }
}
