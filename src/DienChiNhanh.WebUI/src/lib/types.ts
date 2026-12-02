export type TabKey =
  | 'dashboard'
  | 'customers'
  | 'readings'
  | 'tariffs'
  | 'invoices'
  | 'reports'
  | 'admin'
  | 'ai';

export type ThemeMode = 'cosmic' | 'dark' | 'light';

export type WallpaperPosition = 'center' | 'top' | 'bottom';

export interface ThemeConfig {
  mode: ThemeMode;
  presetId: string;
  customWallpaperUrl: string;
  hasCustomImage: boolean;
  wallpaperPosition: WallpaperPosition;
  overlayOpacity: number;
  glassOpacity: number;
  glassBlur: number;
  goldCyanBorder: boolean;
}

export type UserRole = 'Admin' | 'MeterReader' | 'BillingClerk' | 'Cashier';

export type CustomerType = 'Household' | 'Business';

export type PaymentMethod = 'Cash' | 'BankTransfer' | 'EWallet';

export interface UserDto {
  id: number;
  username: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
  createdAt: string;
}

export interface AuditLogDto {
  id: number;
  timestamp: string;
  username: string;
  actorFullName: string;
  actorRole: string;
  action: string;
  entityType: string;
  entityKey: string;
  summary: string;
}

export interface MeterReplacementDto {
  id: number;
  customerId: number;
  customerCode: string;
  customerName: string;
  oldMeterId: number;
  oldMeterSerial: string;
  newMeterId: number;
  newMeterSerial: string;
  periodYear: number;
  periodMonth: number;
  oldMeterStartIndex: number;
  oldMeterFinalIndex: number;
  oldMeterKwh: number;
  newMeterInitialIndex: number;
  reason: string;
  replacedAt: string;
}

export interface ReadingImportErrorDto {
  lineNumber: number;
  identifier: string;
  message: string;
}

export interface ReadingImportResultDto {
  cancelled?: boolean;
  filePath?: string;
  importedCount: number;
  skippedCount: number;
  errors: ReadingImportErrorDto[];
}

export interface CustomerMeterDto {
  customerId: number;
  customerCode: string;
  fullName: string;
  address: string;
  customerIsActive: boolean;
  meterId: number;
  meterSerialNumber: string;
  startYear: number;
  startMonth: number;
  initialIndex: number;
  meterIsActive: boolean;
  hasReadingHistory: boolean;
  customerType: CustomerType;
  customerRowVersion?: string | null;
}

export interface SaveCustomerMeterRequest {
  customerId: number | null;
  meterId: number | null;
  customerCode: string;
  fullName: string;
  address: string;
  meterSerialNumber: string;
  startYear: number;
  startMonth: number;
  initialIndex: number;
  customerType: CustomerType;
  customerRowVersion?: string | null;
}

export type ReadingStatus = 'Draft' | 'Issued';

export interface ReadingEntryDto {
  meterId: number;
  customerId: number;
  customerCode: string;
  customerName: string;
  customerAddress: string;
  meterSerialNumber: string;
  startYear: number;
  startMonth: number;
  readingId: number | null;
  oldIndex: number | null;
  newIndex: number | null;
  consumptionKwh: number | null;
  status: ReadingStatus | null;
  invoiceId: number | null;
  blockingReason: string | null;
  carryoverKwh: number;
  customerType: CustomerType;
  rowVersion?: string | null;
}

export interface SaveDraftReadingResult {
  readingId: number;
  meterId: number;
  oldIndex: number;
  newIndex: number;
  carryoverKwh: number;
  consumptionKwh: number;
  status: ReadingStatus;
  rowVersion?: string | null;
}

export interface TariffTierSpec {
  tierOrder: number;
  upperBoundKwh: number | null;
  unitPriceVnd: number;
}

export interface TariffVersionDto {
  id: number;
  effectiveFrom: string; // YYYY-MM-DD
  sourceLabel: string;
  vatBasisPoints: number;
  isLocked: boolean;
  tiers: TariffTierSpec[];
  customerType: CustomerType;
  rowVersion?: string | null;
}

export interface SaveTariffVersionRequest {
  id: number | null;
  effectiveYear: number;
  effectiveMonth: number;
  sourceLabel: string;
  vatBasisPoints: number;
  tiers: TariffTierSpec[];
  customerType: CustomerType;
  rowVersion?: string | null;
}

export type InvoiceListFilter = 'All' | 'DraftOnly' | 'UnpaidOnly' | 'PaidOnly';

export interface InvoiceListItemDto {
  invoiceId: number | null;
  readingId: number;
  meterId: number;
  invoiceNumber: string | null;
  periodYear: number;
  periodMonth: number;
  customerCode: string;
  customerName: string;
  meterSerialNumber: string;
  oldIndex: number;
  newIndex: number;
  consumptionKwh: number;
  totalVnd: number | null;
  readingStatus: ReadingStatus;
  isPaid: boolean;
  issuedAt: string | null;
  paidAt: string | null;
  customerType: CustomerType;
}

export interface InvoiceLineCalculation {
  tierOrder: number;
  tierDescription: string;
  fromKwh: number;
  toKwh: number | null;
  kwh: number;
  unitPriceVnd: number;
  lineAmountVnd: number;
}

export interface BillingCalculationResult {
  consumptionKwh: number;
  subtotalVnd: number;
  vatBasisPoints: number;
  vatAmountVnd: number;
  totalVnd: number;
  lines: InvoiceLineCalculation[];
}

export interface InvoicePreviewDto {
  readingId: number;
  meterId: number;
  periodYear: number;
  periodMonth: number;
  customerCode: string;
  customerName: string;
  customerAddress: string;
  meterSerialNumber: string;
  oldIndex: number;
  newIndex: number;
  consumptionKwh: number;
  tariffVersionId: number;
  tariffEffectiveFrom: string;
  tariffSourceLabel: string;
  calculation: BillingCalculationResult;
  carryoverKwh: number;
  customerType: CustomerType;
}

export interface InvoiceLineDetailDto {
  tierOrder: number;
  tierDescription: string;
  fromKwh: number;
  toKwh: number | null;
  kwh: number;
  unitPriceVnd: number;
  lineAmountVnd: number;
}

export interface InvoiceDetailDto {
  invoiceId: number;
  invoiceNumber: string;
  meterReadingId: number;
  meterId: number;
  periodYear: number;
  periodMonth: number;
  customerCodeSnapshot: string;
  customerNameSnapshot: string;
  customerAddressSnapshot: string;
  meterSerialSnapshot: string;
  tariffSourceSnapshot: string;
  oldIndex: number;
  newIndex: number;
  consumptionKwh: number;
  subtotalVnd: number;
  vatBasisPoints: number;
  vatAmountVnd: number;
  totalVnd: number;
  issuedAt: string;
  isPaid: boolean;
  paidAt: string | null;
  paidAmountVnd: number | null;
  lines: InvoiceLineDetailDto[];
  carryoverKwh: number;
  customerTypeSnapshot: CustomerType;
  paymentMethod: PaymentMethod | null;
  paymentNote: string | null;
}

export interface PaymentResultDto {
  paymentId: number;
  invoiceId: number;
  invoiceNumber: string;
  amountVnd: number;
  paidAt: string;
  paymentMethod: PaymentMethod;
}

export type PeriodReportFilter = 'All' | 'Paid' | 'Unpaid';

export interface PeriodReportRowDto {
  invoiceId: number;
  invoiceNumber: string;
  customerCode: string;
  customerName: string;
  meterSerialNumber: string;
  oldIndex: number;
  newIndex: number;
  consumptionKwh: number;
  totalVnd: number;
  isPaid: boolean;
  paidAmountVnd: number;
  paidAt: string | null;
  issuedAt: string;
}

export interface PeriodReportDto {
  year: number;
  month: number;
  totalKwh: number;
  totalReceivableVnd: number;
  totalCollectedVnd: number;
  totalRemainingVnd: number;
  invoiceCount: number;
  paidCount: number;
  unpaidCount: number;
  rows: PeriodReportRowDto[];
}

export type ConnectionMode = 'DirectSql' | 'ApiServer';

export interface AppInfoDto {
  version: string;
  connectionMode: ConnectionMode;
  apiBaseUrl: string;
  signalRConnected: boolean;
  server: string;
  database: string;
  useWindowsAuth: boolean;
  initializing: boolean;
  connected: boolean;
  connectionError: string | null;
  configPath: string;
}

export interface DataChangedPayload {
  topic: string;
  summary: string;
  actor: string;
  changedAtUtc: string;
}

export interface MonthlyTrendPointDto {
  year: number;
  month: number;
  label: string;
  totalKwh: number;
  receivableVnd: number;
  collectedVnd: number;
  invoiceCount: number;
}

export interface DashboardAlertDto {
  kind: string;
  severity: 'info' | 'warning' | 'danger';
  title: string;
  description: string;
  customerCode: string | null;
  targetTab: TabKey;
  readingId: number | null;
  invoiceId: number | null;
}

export interface TopConsumerDto {
  customerCode: string;
  customerName: string;
  consumptionKwh: number;
  totalVnd: number | null;
  isIssued: boolean;
  isPaid: boolean;
}

export interface DashboardOverviewDto {
  year: number;
  month: number;
  activeCustomerCount: number;
  activeMeterCount: number;
  recordedReadingCount: number;
  draftReadingCount: number;
  issuedInvoiceCount: number;
  paidInvoiceCount: number;
  unpaidInvoiceCount: number;
  totalKwh: number;
  totalReceivableVnd: number;
  totalCollectedVnd: number;
  totalRemainingVnd: number;
  monthlyTrend: MonthlyTrendPointDto[];
  alerts: DashboardAlertDto[];
  topConsumers: TopConsumerDto[];
}

export interface BatchIssueResultDto {
  issuedCount: number;
  failedCount: number;
  totalIssuedVnd: number;
  errors: string[];
}

export interface ExportCsvResult {
  saved: boolean;
  filePath?: string | null;
}

export interface DbConnectionSettings {
  connectionMode: ConnectionMode;
  apiBaseUrl: string;
  server: string;
  database: string;
  useWindowsAuth: boolean;
  username: string;
  password: string;
  trustServerCertificate: boolean;
}

export interface DbTestResult {
  serverVersion: string;
  databaseExists: boolean;
}

export interface ToastItem {
  id: string;
  kind: 'success' | 'error' | 'info';
  title?: string;
  message: string;
}

export interface InvoiceFocusNav {
  year: number;
  month: number;
  readingId: number;
}

export interface AiInsightTableRow {
  col1: string;
  col2: string;
  col3: string;
  col4: string;
}

export interface AiQueryResponse {
  answer: string;
  engineMode: string;
  detectedIntent: string;
  year: number;
  month: number;
  tableHeaders: string[];
  rows: AiInsightTableRow[];
  suggestedFollowUps: string[];
  warning?: string | null;
}

export interface MeterOcrResult {
  detectedIndex: number | null;
  confidence: number;
  engineMode: string;
  rawText: string;
  anomalyWarning?: string | null;
  isSuspicious: boolean;
  explanation: string;
}

export interface PickAndOcrResponse {
  cancelled: boolean;
  fileName?: string;
  previewDataUrl?: string;
  result?: MeterOcrResult;
}

export type AiProvider = 'Gemini' | 'OpenAICompatible';

export type AiProtocol =
  | 'Auto'
  | 'OpenAiChat'
  | 'OpenAiResponses'
  | 'AnthropicMessages'
  | 'GeminiNative';

export interface DeleteMeterResultDto {
  meterId: number;
  customerId: number;
  customerCode: string;
  meterSerialNumber: string;
  customerAlsoDeleted: boolean;
  message: string;
}

export interface AiProviderProfileViewDto {
  apiBaseUrl: string;
  hasApiKey: boolean;
  maskedApiKey: string;
  model: string;
  apiProtocol: AiProtocol;
}

export interface AiSettingsDto {
  provider: AiProvider;
  apiBaseUrl: string;
  hasApiKey: boolean;
  maskedApiKey: string;
  model: string;
  apiProtocol: AiProtocol;
  configPath: string;
  geminiProfile: AiProviderProfileViewDto;
  openAiProfile: AiProviderProfileViewDto;
}

export interface AiModelsResponse {
  provider: AiProvider;
  endpointUsed: string;
  models: string[];
  recommendedModel?: string | null;
}

export interface AiConnectionTestResponse {
  ok: boolean;
  provider: AiProvider;
  endpointUsed: string;
  protocolUsed: string;
  modelUsed: string;
  latencyMs: number;
  replyPreview?: string | null;
  error?: string | null;
}

export interface AppVersionCheckResult {
  currentVersion: string;
  latestVersion: string;
  hasUpdate: boolean;
  releaseUrl: string;
  releaseName?: string | null;
  releaseNotes?: string | null;
  downloadUrl?: string | null;
  downloadAssetName?: string | null;
  checksumUrl?: string | null;
  publishedAt?: string | null;
  downloadSizeBytes?: number | null;
}

export interface AppUpdateProgressDto {
  stage: 'downloading' | 'verifying' | 'applying' | 'completed' | string;
  percent: number;
  downloadedBytes: number;
  totalBytes: number;
  message: string;
}

export interface AppDownloadUpdateResult {
  filePath: string;
  fileName: string;
  sha256: string;
  checksumVerified: boolean;
  launched: boolean;
  willRestart?: boolean;
  selfReplaceScheduled?: boolean;
  message?: string;
}
