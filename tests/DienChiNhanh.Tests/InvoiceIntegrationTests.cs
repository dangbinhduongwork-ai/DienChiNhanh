using DienChiNhanh.Core.Billing;
using DienChiNhanh.Core.Entities;
using DienChiNhanh.Data;
using DienChiNhanh.Data.Services;
using Microsoft.EntityFrameworkCore;

namespace DienChiNhanh.Tests;

public class InvoiceIntegrationTests
{
    [Fact]
    public async Task SeedAndIssueKh001_1250To1375_Matches330000AndPersistsSnapshot()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);

        // 1. Seed ban đầu: KH001 có chỉ số đầu 1250, chưa có chỉ số & hóa đơn
        var entries = await readingService.GetEntriesForPeriodAsync(2026, 1, "KH001");
        var kh001 = Assert.Single(entries);
        Assert.Equal("KH001", kh001.CustomerCode);
        Assert.Equal(1250, kh001.OldIndex);
        Assert.Null(kh001.ReadingId);
        Assert.Null(kh001.InvoiceId);

        // 2. Nhập 1375 -> lưu nháp -> xem trước
        var draft = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1375);
        Assert.Equal(125, draft.ConsumptionKwh);
        Assert.Equal(ReadingStatus.Draft, draft.Status);

        var preview = await invoiceService.PreviewByReadingAsync(draft.Id);
        Assert.Equal(125, preview.ConsumptionKwh);
        Assert.Equal(300000, preview.Calculation.SubtotalVnd);
        Assert.Equal(30000, preview.Calculation.VatAmountVnd);
        Assert.Equal(330000, preview.Calculation.TotalVnd);

        // 3. Phát hành hóa đơn
        var issued = await invoiceService.IssueAsync(draft.Id);
        Assert.Equal(330000, issued.TotalVnd);
        Assert.Equal(3, issued.Lines.Count);

        // 4. Đọc lại từ DbContext mới hoàn toàn (giả lập đóng/mở ứng dụng)
        var reloaded = await invoiceService.GetDetailAsync(issued.InvoiceId);
        Assert.NotNull(reloaded);
        Assert.Equal(issued.InvoiceNumber, reloaded.InvoiceNumber);
        Assert.Equal("KH001", reloaded.CustomerCodeSnapshot);
        Assert.Equal("Nguyễn Văn An", reloaded.CustomerNameSnapshot);
        Assert.Equal(1250, reloaded.OldIndex);
        Assert.Equal(1375, reloaded.NewIndex);
        Assert.Equal(125, reloaded.ConsumptionKwh);
        Assert.Equal(300000, reloaded.SubtotalVnd);
        Assert.Equal(30000, reloaded.VatAmountVnd);
        Assert.Equal(330000, reloaded.TotalVnd);
        Assert.Equal(50, reloaded.Lines[0].Kwh);
        Assert.Equal(50, reloaded.Lines[1].Kwh);
        Assert.Equal(25, reloaded.Lines[2].Kwh);

        await using var db = await scope.ContextFactory.CreateDbContextAsync();
        var readingInDb = await db.MeterReadings.AsNoTracking().SingleAsync(r => r.Id == draft.Id);
        Assert.Equal(ReadingStatus.Issued, readingInDb.Status);
        Assert.NotNull(readingInDb.IssuedAt);
    }

    [Fact]
    public async Task IssueAsync_TwiceOnSameReading_ThrowsAndKeepsSingleInvoice()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);

        var kh001 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 1, "KH001"));
        var draft = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1375);

        await invoiceService.IssueAsync(draft.Id);
        await Assert.ThrowsAsync<DomainValidationException>(() => invoiceService.IssueAsync(draft.Id));

        await using var db = await scope.ContextFactory.CreateDbContextAsync();
        Assert.Equal(1, await db.Invoices.CountAsync(i => i.MeterReadingId == draft.Id));
    }

    [Fact]
    public async Task IssueAsync_WhenErrorOccursBeforeCommit_RollsBackInvoiceAndReadingStatus()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);

        var kh001 = Assert.Single(await readingService.GetEntriesForPeriodAsync(2026, 1, "KH001"));
        var draft = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, 1375);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            invoiceService.IssueInternalAsync(
                draft.Id,
                beforeCommitHook: _ => throw new InvalidOperationException("Simulated failure")));

        await using var db = await scope.ContextFactory.CreateDbContextAsync();
        Assert.Equal(0, await db.Invoices.CountAsync());
        Assert.Equal(0, await db.InvoiceLines.CountAsync());

        var readingInDb = await db.MeterReadings.AsNoTracking().SingleAsync(r => r.Id == draft.Id);
        Assert.Equal(ReadingStatus.Draft, readingInDb.Status);
        Assert.Null(readingInDb.IssuedAt);
    }

    [Fact]
    public async Task InitializeAsync_CalledTwice_DoesNotDuplicateSeedData()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        await DatabaseInitializer.InitializeAsync(scope.ContextFactory);

        await using var db = await scope.ContextFactory.CreateDbContextAsync();
        Assert.Equal(3, await db.Customers.CountAsync());
        Assert.Equal(1, await db.TariffVersions.CountAsync());
        Assert.Equal(0, await db.MeterReadings.CountAsync());
        Assert.Equal(0, await db.Invoices.CountAsync());
    }
}
