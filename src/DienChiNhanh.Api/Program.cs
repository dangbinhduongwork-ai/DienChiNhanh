using System.Text.Json;
using System.Text.Json.Serialization;
using DienChiNhanh.Api;
using DienChiNhanh.Api.Hubs;
using DienChiNhanh.Api.Security;
using DienChiNhanh.Core.Billing;
using DienChiNhanh.Core.Entities;
using DienChiNhanh.Data;
using DienChiNhanh.Data.Models;
using DienChiNhanh.Data.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddSingleton(_ => new DynamicAppDbContextFactory(DatabaseConfig.LoadSettings()));
builder.Services.AddSingleton<IDbContextFactory<AppDbContext>>(sp => sp.GetRequiredService<DynamicAppDbContextFactory>());
builder.Services.AddSingleton<CustomerMeterService>();
builder.Services.AddSingleton<ReadingService>();
builder.Services.AddSingleton<TariffService>();
builder.Services.AddSingleton<InvoiceService>();
builder.Services.AddSingleton<PaymentService>();
builder.Services.AddSingleton<ReportService>();
builder.Services.AddSingleton<DashboardService>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<AuditService>();
builder.Services.AddSingleton<AiAssistantService>();
builder.Services.AddSingleton<MeterOcrService>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IBranchRealtimeNotifier, SignalRBranchRealtimeNotifier>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyHeader().AllowAnyMethod().AllowCredentials().SetIsOriginAllowed(_ => true));
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = JwtTokenService.BuildTokenValidationParameters(builder.Configuration);
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "Phiên làm việc đã hết hạn hoặc chưa đăng nhập."
                });
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "Tài khoản hiện tại không có quyền thực hiện thao tác này."
                });
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(nameof(UserRole.Admin)));
    options.AddPolicy("MeterOps", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.MeterReader)));
    options.AddPolicy("BillingOps", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.BillingClerk)));
    options.AddPolicy("CashierOps", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.Cashier)));
});

builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PayloadSerializerOptions.PropertyNameCaseInsensitive = true;
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

var app = builder.Build();

try
{
    var dbFactory = app.Services.GetRequiredService<DynamicAppDbContextFactory>();
    await DatabaseInitializer.InitializeAsync(dbFactory);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "Không thể khởi tạo/migration CSDL lúc khởi động Web API.");
}

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (DomainValidationException ex)
    {
        var statusCode = ex.FieldName is not null &&
                         ex.FieldName.Contains("RowVersion", StringComparison.OrdinalIgnoreCase)
            ? StatusCodes.Status409Conflict
            : StatusCodes.Status400BadRequest;

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new
        {
            error = ex.Message,
            field = ex.FieldName
        });
    }
    catch (Exception ex) when (!context.Response.HasStarted)
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new
        {
            error = ex.Message
        });
    }
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/portal", [AllowAnonymous] () =>
    Results.Content(PortalHtml.Render(), "text/html; charset=utf-8"));

var api = app.MapGroup("/api");

api.MapGet("/health", [AllowAnonymous] async (DynamicAppDbContextFactory dbFactory) =>
{
    var settings = dbFactory.CurrentSettings;
    bool dbConnected;
    string? dbError = null;
    try
    {
        await using var db = dbFactory.CreateDbContext();
        dbConnected = await db.Database.CanConnectAsync();
    }
    catch (Exception ex)
    {
        dbConnected = false;
        dbError = ex.Message;
    }

    return Results.Ok(new
    {
        ok = true,
        version = "4.2.0",
        server = settings.Server,
        database = settings.Database,
        dbConnected,
        dbError
    });
});

api.MapGet("/public/lookup", [AllowAnonymous] async (
    string? customerCode,
    int? periodYear,
    int? periodMonth,
    DynamicAppDbContextFactory dbFactory) =>
{
    var code = (customerCode ?? string.Empty).Trim().ToUpperInvariant();
    if (string.IsNullOrWhiteSpace(code))
    {
        throw new DomainValidationException("Vui lòng nhập mã khách hàng để tra cứu.", "customerCode");
    }

    if (periodYear.HasValue ^ periodMonth.HasValue)
    {
        throw new DomainValidationException("Vui lòng nhập đầy đủ cả tháng và năm khi lọc theo kỳ.");
    }

    if (periodYear.HasValue && periodMonth.HasValue)
    {
        PeriodHelper.ValidatePeriod(periodYear.Value, periodMonth.Value);
    }

    await using var db = dbFactory.CreateDbContext();
    var query = db.Invoices
        .AsNoTracking()
        .Include(i => i.BillingPeriod)
        .Include(i => i.Lines)
        .Include(i => i.Payment)
        .Where(i => i.CustomerCodeSnapshot.ToUpper() == code);

    if (periodYear.HasValue && periodMonth.HasValue)
    {
        query = query.Where(i =>
            i.BillingPeriod.Year == periodYear.Value &&
            i.BillingPeriod.Month == periodMonth.Value);
    }

    var invoice = await query
        .OrderByDescending(i => i.BillingPeriod.Year)
        .ThenByDescending(i => i.BillingPeriod.Month)
        .ThenByDescending(i => i.IssuedAt)
        .FirstOrDefaultAsync();

    if (invoice is null)
    {
        return Results.NotFound(new
        {
            error = $"Không tìm thấy hóa đơn tiền điện cho mã khách hàng '{code}'."
        });
    }

    return Results.Ok(new
    {
        invoiceId = invoice.Id,
        invoiceNumber = invoice.InvoiceNumber,
        periodYear = invoice.BillingPeriod.Year,
        periodMonth = invoice.BillingPeriod.Month,
        customerCode = invoice.CustomerCodeSnapshot,
        customerName = invoice.CustomerNameSnapshot,
        customerAddress = invoice.CustomerAddressSnapshot,
        meterSerialNumber = invoice.MeterSerialSnapshot,
        oldIndex = invoice.OldIndex,
        newIndex = invoice.NewIndex,
        consumptionKwh = invoice.ConsumptionKwh,
        subtotalVnd = invoice.SubtotalVnd,
        vatAmountVnd = invoice.VatAmountVnd,
        totalVnd = invoice.TotalVnd,
        issuedAt = invoice.IssuedAt,
        isPaid = invoice.Payment is not null,
        paidAt = invoice.Payment?.PaidAt,
        paymentMethod = invoice.Payment?.PaymentMethod,
        lines = invoice.Lines
            .OrderBy(l => l.TierOrder)
            .Select(l => new
            {
                tierOrder = l.TierOrder,
                rangeLabel = l.TierDescription,
                kwh = l.Kwh,
                unitPriceVnd = l.UnitPriceVnd,
                amountVnd = l.LineAmountVnd
            })
            .ToList()
    });
});

api.MapPost("/auth/login", [AllowAnonymous] async (
    LoginApiRequest req,
    AuthService authService,
    AuditService auditService,
    JwtTokenService jwtService) =>
{
    var user = await authService.AuthenticateAsync(req.Username, req.Password);
    var (token, expiresAtUtc) = jwtService.GenerateToken(user);

    await auditService.LogAsync(
        user.Username,
        user.FullName,
        JwtTokenService.FormatRoleLabel(user.Role),
        "Auth.Login",
        "AppUser",
        user.Username,
        $"Đăng nhập API với vai trò {JwtTokenService.FormatRoleLabel(user.Role)}.");

    return Results.Ok(new
    {
        user,
        token,
        expiresAtUtc
    });
});

api.MapPost("/auth/logout", [Authorize] async (
    HttpContext ctx,
    AuditService auditService) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    try
    {
        await auditService.LogAsync(
            actor.Username,
            actor.FullName,
            actor.RoleLabel,
            "Auth.Logout",
            "AppUser",
            actor.Username,
            "Đăng xuất khỏi phiên làm việc API.");
    }
    catch
    {
        // Bỏ qua lỗi ghi log khi đăng xuất.
    }

    return Results.Ok(new { ok = true });
});

api.MapGet("/auth/session", [Authorize] async (
    HttpContext ctx,
    DynamicAppDbContextFactory dbFactory) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    await using var db = dbFactory.CreateDbContext();
    var dbUser = await db.AppUsers
        .AsNoTracking()
        .FirstOrDefaultAsync(u => u.Username == actor.Username);

    if (dbUser is null || !dbUser.IsActive)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new UserDto(
        dbUser.Id,
        dbUser.Username,
        dbUser.FullName,
        dbUser.Role,
        dbUser.IsActive,
        dbUser.CreatedAt));
});

api.MapGet("/users", [Authorize(Policy = "AdminOnly")] (AuthService authService) =>
    authService.GetAllUsersAsync());

api.MapPost("/users", [Authorize(Policy = "AdminOnly")] async (
    SaveUserRequest req,
    HttpContext ctx,
    AuthService authService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var saved = await authService.SaveUserAsync(req);
    var summary = $"{(req.Id.HasValue ? "Cập nhật" : "Tạo mới")} tài khoản '{saved.Username}' ({saved.FullName}) – vai trò {JwtTokenService.FormatRoleLabel(saved.Role)}.";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "User.Save", "AppUser", saved.Username, summary);
    await notifier.NotifyChangedAsync("users", summary, actor.Username);
    return Results.Ok(saved);
});

api.MapPatch("/users/{userId:int}/active", [Authorize(Policy = "AdminOnly")] async (
    int userId,
    SetActiveApiRequest req,
    HttpContext ctx,
    AuthService authService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    await authService.SetUserActiveAsync(userId, req.IsActive);
    var summary = $"{(req.IsActive ? "Kích hoạt lại" : "Khóa")} tài khoản ID={userId}.";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "User.SetActive", "AppUser", userId.ToString(), summary);
    await notifier.NotifyChangedAsync("users", summary, actor.Username);
    return Results.Ok(new { ok = true });
});

api.MapGet("/audit", [Authorize(Policy = "AdminOnly")] (
    string? searchText,
    string? action,
    int? limit,
    AuditService auditService) =>
    auditService.QueryAsync(searchText, action, limit ?? 200));

api.MapGet("/dashboard", [Authorize] (int year, int month, DashboardService dashboardService) =>
    dashboardService.GetOverviewAsync(year, month));

api.MapGet("/customers", [Authorize] (string? searchText, bool? activeOnly, CustomerMeterService customerService) =>
    customerService.SearchAsync(searchText, activeOnly ?? false));

api.MapPost("/customers", [Authorize(Policy = "MeterOps")] async (
    SaveCustomerMeterRequest req,
    HttpContext ctx,
    CustomerMeterService customerService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var saved = await customerService.SaveAsync(req);
    var typeText = saved.CustomerType == CustomerType.Business ? "Kinh doanh" : "Sinh hoạt";
    var summary = $"{(req.CustomerId.HasValue ? "Cập nhật" : "Tạo mới")} hộ {saved.CustomerCode} ({saved.FullName}, {typeText}) – Công tơ {saved.MeterSerialNumber}.";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Customer.Save", "Customer", saved.CustomerCode, summary);
    await notifier.NotifyChangedAsync("customers", summary, actor.Username);
    return Results.Ok(saved);
});

api.MapPatch("/meters/{meterId:int}/active", [Authorize(Policy = "MeterOps")] async (
    int meterId,
    SetActiveApiRequest req,
    HttpContext ctx,
    CustomerMeterService customerService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    await customerService.SetActiveAsync(meterId, req.IsActive);
    var summary = $"Chuyển công tơ ID={meterId} sang trạng thái {(req.IsActive ? "Đang hoạt động" : "Ngừng sử dụng")}.";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Customer.SetActive", "Meter", meterId.ToString(), summary);
    await notifier.NotifyChangedAsync("customers", summary, actor.Username);
    return Results.Ok(new { ok = true });
});

api.MapDelete("/meters/{meterId:int}", [Authorize(Policy = "MeterOps")] async (
    int meterId,
    HttpContext ctx,
    CustomerMeterService customerService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var deleted = await customerService.DeleteMeterAsync(meterId);
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Meter.Delete", "Meter", deleted.MeterSerialNumber, deleted.Message);
    await notifier.NotifyChangedAsync("customers", deleted.Message, actor.Username);
    return Results.Ok(deleted);
});

api.MapPost("/meters/replace", [Authorize(Policy = "MeterOps")] async (
    ReplaceMeterRequest req,
    HttpContext ctx,
    CustomerMeterService customerService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var replaced = await customerService.ReplaceMeterAsync(req);
    var summary = $"Đổi công tơ cho {replaced.CustomerCode} kỳ {PeriodHelper.FormatPeriod(replaced.PeriodYear, replaced.PeriodMonth)}: {replaced.OldMeterSerial} → {replaced.NewMeterSerial}.";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Meter.Replace", "MeterReplacement", $"{replaced.CustomerCode}:{replaced.NewMeterSerial}", summary);
    await notifier.NotifyChangedAsync("meters", summary, actor.Username);
    return Results.Ok(replaced);
});

api.MapGet("/meters/replacements", [Authorize] (int? customerId, CustomerMeterService customerService) =>
    customerService.GetReplacementsAsync(customerId));

api.MapGet("/readings", [Authorize] (int year, int month, string? searchText, ReadingService readingService) =>
    readingService.GetEntriesForPeriodAsync(year, month, searchText));

api.MapPost("/readings/draft", [Authorize(Policy = "MeterOps")] async (
    SaveDraftReadingApiRequest req,
    HttpContext ctx,
    ReadingService readingService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var saved = await readingService.SaveDraftReadingAsync(
        req.MeterId,
        req.Year,
        req.Month,
        req.NewIndex,
        req.ExpectedRowVersion);
    var summary = $"Lưu nháp chỉ số công tơ ID={req.MeterId} kỳ {PeriodHelper.FormatPeriod(req.Year, req.Month)}: {saved.OldIndex} → {saved.NewIndex} ({saved.ConsumptionKwh} kWh).";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Reading.SaveDraft", "MeterReading", $"{req.MeterId}:{PeriodHelper.FormatPeriod(req.Year, req.Month)}", summary);
    await notifier.NotifyChangedAsync("readings", summary, actor.Username);

    return Results.Ok(new
    {
        readingId = saved.Id,
        meterId = saved.MeterId,
        oldIndex = saved.OldIndex,
        newIndex = saved.NewIndex,
        carryoverKwh = saved.CarryoverKwh,
        consumptionKwh = saved.ConsumptionKwh,
        status = saved.Status,
        rowVersion = saved.RowVersion.Length > 0 ? Convert.ToBase64String(saved.RowVersion) : null
    });
});

api.MapPost("/readings/import", [Authorize(Policy = "MeterOps")] async (
    ImportReadingsApiRequest req,
    HttpContext ctx,
    ReadingService readingService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var result = await readingService.ImportDraftReadingsAsync(req.Year, req.Month, req.Rows);
    var summary = $"Nhập chỉ số qua API kỳ {PeriodHelper.FormatPeriod(req.Year, req.Month)}: thành công {result.ImportedCount} dòng, bỏ qua {result.SkippedCount} dòng.";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Reading.ImportCsv", "BillingPeriod", PeriodHelper.FormatPeriod(req.Year, req.Month), summary);
    await notifier.NotifyChangedAsync("readings", summary, actor.Username);
    return Results.Ok(result);
});

api.MapGet("/tariffs", [Authorize] (TariffService tariffService) =>
    tariffService.GetAllAsync());

api.MapPost("/tariffs", [Authorize(Policy = "BillingOps")] async (
    SaveTariffApiRequest req,
    HttpContext ctx,
    TariffService tariffService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var effectiveFrom = req.EffectiveFrom ?? new DateOnly(req.EffectiveYear ?? DateTime.Today.Year, req.EffectiveMonth ?? 1, 1);
    var saved = await tariffService.SaveAsync(new SaveTariffVersionRequest(
        Id: req.Id,
        EffectiveFrom: effectiveFrom,
        SourceLabel: req.SourceLabel,
        VatBasisPoints: req.VatBasisPoints,
        Tiers: req.Tiers,
        CustomerType: req.CustomerType,
        RowVersion: req.RowVersion));

    var groupLabel = saved.CustomerType == CustomerType.Business ? "Kinh doanh" : "Sinh hoạt";
    var summary = $"Lưu biểu giá {groupLabel} hiệu lực {CurrencyFormatter.FormatDate(saved.EffectiveFrom)} ({saved.Tiers.Count} bậc, VAT {CurrencyFormatter.FormatVatPercent(saved.VatBasisPoints)}).";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Tariff.Save", "TariffVersion", $"{groupLabel}:{CurrencyFormatter.FormatDate(saved.EffectiveFrom)}", summary);
    await notifier.NotifyChangedAsync("tariffs", summary, actor.Username);
    return Results.Ok(saved);
});

api.MapGet("/invoices", [Authorize] (
    int year,
    int month,
    string? searchText,
    InvoiceListFilter? filter,
    InvoiceService invoiceService) =>
    invoiceService.GetItemsByPeriodAsync(year, month, searchText, filter ?? InvoiceListFilter.All));

api.MapGet("/invoices/preview/{readingId:int}", [Authorize] (int readingId, InvoiceService invoiceService) =>
    invoiceService.PreviewByReadingAsync(readingId));

api.MapGet("/invoices/{invoiceId:int}", [Authorize] (int invoiceId, InvoiceService invoiceService) =>
    invoiceService.GetDetailAsync(invoiceId));

api.MapPost("/invoices/issue", [Authorize(Policy = "BillingOps")] async (
    IssueInvoiceApiRequest req,
    HttpContext ctx,
    InvoiceService invoiceService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var issued = await invoiceService.IssueAsync(req.ReadingId);
    var summary = $"Phát hành hóa đơn {issued.InvoiceNumber} cho hộ {issued.CustomerCodeSnapshot} ({CurrencyFormatter.FormatVnd(issued.TotalVnd)}).";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Invoice.Issue", "Invoice", issued.InvoiceNumber, summary);
    await notifier.NotifyChangedAsync("invoices", summary, actor.Username);
    return Results.Ok(issued);
});

api.MapPost("/invoices/issue-all", [Authorize(Policy = "BillingOps")] async (
    IssueAllInvoicesApiRequest req,
    HttpContext ctx,
    InvoiceService invoiceService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var res = await invoiceService.IssueAllDraftsInPeriodAsync(req.Year, req.Month);
    if (res.IssuedCount > 0)
    {
        var summary = $"Phát hành hàng loạt {res.IssuedCount} hóa đơn kỳ {PeriodHelper.FormatPeriod(req.Year, req.Month)}, tổng {CurrencyFormatter.FormatVnd(res.TotalIssuedVnd)}.";
        await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Invoice.BatchIssue", "BillingPeriod", PeriodHelper.FormatPeriod(req.Year, req.Month), summary);
        await notifier.NotifyChangedAsync("invoices", summary, actor.Username);
    }

    return Results.Ok(res);
});

api.MapPost("/payments/record-full", [Authorize(Policy = "CashierOps")] async (
    RecordPaymentApiRequest req,
    HttpContext ctx,
    PaymentService paymentService,
    AuditService auditService,
    IBranchRealtimeNotifier notifier) =>
{
    var actor = JwtTokenService.ExtractActor(ctx.User);
    var payment = await paymentService.RecordFullPaymentAsync(req.InvoiceId, note: req.Note, paymentMethod: req.PaymentMethod);
    var methodLabel = req.PaymentMethod switch
    {
        PaymentMethod.BankTransfer => "Chuyển khoản VietQR",
        PaymentMethod.EWallet => "Ví điện tử",
        _ => "Tiền mặt"
    };
    var summary = $"Thu đủ {CurrencyFormatter.FormatVnd(payment.AmountVnd)} phiếu {payment.InvoiceNumber} ({methodLabel}).";
    await auditService.LogAsync(actor.Username, actor.FullName, actor.RoleLabel, "Payment.Collect", "Payment", payment.InvoiceNumber, summary);
    await notifier.NotifyChangedAsync("payments", summary, actor.Username);
    return Results.Ok(payment);
});

api.MapGet("/reports/period", [Authorize] (
    int year,
    int month,
    PeriodReportFilter? filter,
    ReportService reportService) =>
    reportService.GetPeriodReportAsync(year, month, filter ?? PeriodReportFilter.All));

api.MapPost("/ai/ask", [Authorize] (
    AiQueryRequest req,
    AiAssistantService aiService) =>
    aiService.AskAsync(req));

api.MapPost("/ai/models", [Authorize] (
    AiModelsRequest req,
    AiAssistantService aiService) =>
    aiService.FetchAvailableModelsAsync(req));

api.MapPost("/ai/test", [Authorize] (
    AiConnectionTestRequest req,
    AiAssistantService aiService) =>
    aiService.TestConnectionAsync(req));

api.MapPost("/ai/ocr-meter", [Authorize(Policy = "MeterOps")] (
    MeterOcrRequest req,
    MeterOcrService ocrService) =>
    ocrService.AnalyzeMeterImageAsync(req));

app.MapHub<BranchHub>("/hubs/branch");

app.Run();

public sealed record LoginApiRequest(string Username, string Password);
public sealed record SetActiveApiRequest(bool IsActive);
public sealed record SaveDraftReadingApiRequest(int MeterId, int Year, int Month, int NewIndex, string? ExpectedRowVersion = null);
public sealed record ImportReadingsApiRequest(int Year, int Month, IReadOnlyList<ReadingImportRowInput> Rows);
public sealed record SaveTariffApiRequest(
    int? Id,
    int? EffectiveYear,
    int? EffectiveMonth,
    DateOnly? EffectiveFrom,
    string SourceLabel,
    int VatBasisPoints,
    IReadOnlyList<TariffTierSpec> Tiers,
    CustomerType CustomerType = CustomerType.Household,
    string? RowVersion = null);
public sealed record IssueInvoiceApiRequest(int ReadingId);
public sealed record IssueAllInvoicesApiRequest(int Year, int Month);
public sealed record RecordPaymentApiRequest(int InvoiceId, string? Note = null, PaymentMethod PaymentMethod = PaymentMethod.Cash);

public partial class Program;
