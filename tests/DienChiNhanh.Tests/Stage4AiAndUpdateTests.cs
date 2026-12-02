using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DienChiNhanh.Core.Entities;
using DienChiNhanh.Data;
using DienChiNhanh.Data.Models;
using DienChiNhanh.Data.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DienChiNhanh.Tests;

public sealed class Stage4AiAndUpdateTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task AiAssistantService_UnpaidDebtAndThreshold_ReturnsExactFilteredRows()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var customerService = new CustomerMeterService(scope.ContextFactory);
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);
        var paymentService = new PaymentService(scope.ContextFactory);
        var reportService = new ReportService(scope.ContextFactory);
        var dashboardService = new DashboardService(scope.ContextFactory);

        var kh001 = Assert.Single(await customerService.SearchAsync("KH001"));
        var kh002 = Assert.Single(await customerService.SearchAsync("KH002"));

        // KH001: 125 kWh -> 330.000 đ (chưa thu)
        var r1 = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, kh001.InitialIndex + 125);
        await invoiceService.IssueAsync(r1.Id);

        // KH002: 20 kWh -> 44.000 đ (đã thu)
        var r2 = await readingService.SaveDraftReadingAsync(kh002.MeterId, 2026, 1, kh002.InitialIndex + 20);
        var inv2 = await invoiceService.IssueAsync(r2.Id);
        await paymentService.RecordFullPaymentAsync(inv2.InvoiceId, paymentMethod: PaymentMethod.Cash);

        var ai = new AiAssistantService(scope.ContextFactory, dashboardService, readingService, reportService);
        var result = await ai.AskAsync(new AiQueryRequest(
            Question: "Kỳ 01/2026 còn những hộ nào nợ trên 200.000 đ?",
            DefaultYear: 2026,
            DefaultMonth: 1));

        Assert.Equal("Offline SQL", result.EngineMode);
        Assert.Equal("UnpaidDebt", result.DetectedIntent);
        var row = Assert.Single(result.Rows);
        Assert.Equal("KH001", row.Col1);
        Assert.Contains("330.000", row.Col4);
    }

    [Fact]
    public async Task AiAssistantService_CompareTwoPeriods_ComputesGrowthSummary()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var customerService = new CustomerMeterService(scope.ContextFactory);
        var readingService = new ReadingService(scope.ContextFactory);
        var invoiceService = new InvoiceService(scope.ContextFactory);
        var reportService = new ReportService(scope.ContextFactory);
        var dashboardService = new DashboardService(scope.ContextFactory);

        var kh001 = Assert.Single(await customerService.SearchAsync("KH001"));

        var r1 = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 1, kh001.InitialIndex + 100);
        await invoiceService.IssueAsync(r1.Id);

        var r2 = await readingService.SaveDraftReadingAsync(kh001.MeterId, 2026, 2, r1.NewIndex + 150);
        await invoiceService.IssueAsync(r2.Id);

        var ai = new AiAssistantService(scope.ContextFactory, dashboardService, readingService, reportService);
        var res = await ai.AskAsync(new AiQueryRequest(
            Question: "So sánh sản lượng điện kỳ 02/2026 với tháng trước",
            DefaultYear: 2026,
            DefaultMonth: 2));

        Assert.Equal("ComparePeriods", res.DetectedIntent);
        Assert.Equal(2026, res.Year);
        Assert.Equal(2, res.Month);
        Assert.Contains("150", res.Answer);
        Assert.Contains("+50", res.Answer);
    }

    [Fact]
    public async Task MeterOcrService_OfflineHeuristic_ExtractsDigitsAndFlagsAnomalies()
    {
        var ocr = new MeterOcrService();
        var fakePngBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes("fake-image-content"));

        // Trường hợp bình thường: 1250 -> 1375 (+125 kWh)
        var normal = await ocr.AnalyzeMeterImageAsync(new MeterOcrRequest(
            ImageBase64: fakePngBase64,
            MimeType: "image/png",
            OldIndex: 1250,
            PreviousConsumptionKwh: 110,
            FileName: "KH001_1375.png"));

        Assert.Equal(1375, normal.DetectedIndex);
        Assert.False(normal.IsSuspicious);
        Assert.Null(normal.AnomalyWarning);

        // Trường hợp bất thường: đọc được 1200 < OldIndex (1250)
        var rollback = await ocr.AnalyzeMeterImageAsync(new MeterOcrRequest(
            ImageBase64: fakePngBase64,
            MimeType: "image/png",
            OldIndex: 1250,
            PreviousConsumptionKwh: 110,
            FileName: "KH001_1200.png"));

        Assert.Equal(1200, rollback.DetectedIndex);
        Assert.True(rollback.IsSuspicious);
        Assert.False(string.IsNullOrWhiteSpace(rollback.AnomalyWarning));

        // Trường hợp tăng đột biến > 2.5x so với kỳ trước (100 -> 450 kWh)
        var spike = await ocr.AnalyzeMeterImageAsync(new MeterOcrRequest(
            ImageBase64: fakePngBase64,
            MimeType: "image/png",
            OldIndex: 1250,
            PreviousConsumptionKwh: 100,
            FileName: "KH001_1700.png"));

        Assert.Equal(1700, spike.DetectedIndex);
        Assert.True(spike.IsSuspicious);
        Assert.Contains("2,5", spike.AnomalyWarning ?? string.Empty);
    }

    [Fact]
    public void UpdateVersionHelper_ComparesSemVerCorrectly()
    {
        Assert.True(UpdateVersionHelper.CompareVersions("3.0.0", "v4.0.0"));
        Assert.True(UpdateVersionHelper.CompareVersions("4.0.0", "4.1.0-preview"));
        Assert.False(UpdateVersionHelper.CompareVersions("4.0.0", "v4.0.0"));
        Assert.False(UpdateVersionHelper.CompareVersions("4.0.1", "v4.0.0"));
    }

    [Fact]
    public async Task UpdateVersionHelper_ParsesAndVerifiesSha256Sums()
    {
        var payload = Encoding.UTF8.GetBytes("DienChiNhanh-Release-Test");
        await using var stream = new MemoryStream(payload);
        var sha = await UpdateVersionHelper.ComputeSha256HexAsync(stream);

        var sumsText = $"{sha}  DienChiNhanh.Desktop.exe\n000000  Other.exe\n";
        var parsed = UpdateVersionHelper.ParseSha256Sums(sumsText);

        Assert.True(parsed.TryGetValue("DienChiNhanh.Desktop.exe", out var extracted));
        Assert.Equal(sha, extracted);
    }

    [Fact]
    public async Task Api_AiAskAndOcrEndpoints_AuthorizeAndReturnResults()
    {
        await using var scope = await SqlServerTestScope.CreateInitializedAsync();
        var dynamicFactory = (DynamicAppDbContextFactory)scope.ContextFactory;
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DynamicAppDbContextFactory>();
                services.RemoveAll<IDbContextFactory<AppDbContext>>();
                services.AddSingleton(dynamicFactory);
                services.AddSingleton<IDbContextFactory<AppDbContext>>(dynamicFactory);
            });
        });

        using var client = factory.CreateClient();
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new { username = "ghidien", password = "123456" });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var loginPayload = await loginRes.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var token = loginPayload.GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var askRes = await client.PostAsJsonAsync("/api/ai/ask", new AiQueryRequest(
            Question: "Tổng quan tình hình chi nhánh kỳ 01/2026",
            DefaultYear: 2026,
            DefaultMonth: 1), JsonOptions);
        Assert.Equal(HttpStatusCode.OK, askRes.StatusCode);
        var aiReply = await askRes.Content.ReadFromJsonAsync<AiQueryResponse>(JsonOptions);
        Assert.NotNull(aiReply);
        Assert.Contains("01/2026", aiReply!.Answer);

        var ocrRes = await client.PostAsJsonAsync("/api/ai/ocr-meter", new MeterOcrRequest(
            ImageBase64: Convert.ToBase64String(Encoding.UTF8.GetBytes("meter-img")),
            MimeType: "image/png",
            OldIndex: 1250,
            PreviousConsumptionKwh: 120,
            FileName: "KH001_1385.png"), JsonOptions);
        Assert.Equal(HttpStatusCode.OK, ocrRes.StatusCode);
        var ocrResult = await ocrRes.Content.ReadFromJsonAsync<MeterOcrResult>(JsonOptions);
        Assert.NotNull(ocrResult);
        Assert.Equal(1385, ocrResult!.DetectedIndex);
        Assert.False(ocrResult.IsSuspicious);
    }
}
