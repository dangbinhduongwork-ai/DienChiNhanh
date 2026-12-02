import React, { useEffect, useState } from 'react';
import {
  Sparkles,
  Send,
  Loader2,
  KeyRound,
  AlertTriangle,
  CheckCircle2,
  Cpu,
  MessageSquare,
  Trash2,
} from 'lucide-react';
import { invoke } from '../lib/bridge';
import { AiQueryResponse, AiSettingsDto, ToastItem } from '../lib/types';
import { PeriodPicker } from '../components/PeriodPicker';

interface AiAssistantViewProps {
  onToast: (toast: Omit<ToastItem, 'id'>) => void;
}

const SAMPLE_PROMPTS = [
  'Kỳ 01/2026 còn những hộ nào nợ tiền điện?',
  'Hộ nào chưa ghi điện hoặc đang là nháp kỳ 01/2026?',
  'So sánh sản lượng điện kỳ 02/2026 với tháng trước',
  'Top 5 hộ tiêu thụ điện cao nhất kỳ 01/2026',
  'Thống kê doanh thu và phương thức thanh toán kỳ 01/2026',
  'Tra cứu lịch sử sử dụng điện của hộ KH001',
];

export const AiAssistantView: React.FC<AiAssistantViewProps> = ({ onToast }) => {
  const [year, setYear] = useState(2026);
  const [month, setMonth] = useState(1);
  const [question, setQuestion] = useState('');
  const [asking, setAsking] = useState(false);
  const [response, setResponse] = useState<AiQueryResponse | null>(null);

  const [aiSettings, setAiSettings] = useState<AiSettingsDto | null>(null);
  const [configOpen, setConfigOpen] = useState(false);
  const [apiKeyInput, setApiKeyInput] = useState('');
  const [modelInput, setModelInput] = useState('gemini-2.5-flash');
  const [savingKey, setSavingKey] = useState(false);

  const loadSettings = async () => {
    try {
      const cfg = await invoke<AiSettingsDto>('ai.getSettings');
      setAiSettings(cfg);
      if (cfg?.geminiModel) {
        setModelInput(cfg.geminiModel);
      }
    } catch {
      // ignore if session expired
    }
  };

  useEffect(() => {
    void loadSettings();
  }, []);

  const submitQuestion = async (rawQuestion?: string) => {
    const q = (rawQuestion ?? question).trim();
    if (!q || asking) return;
    if (rawQuestion !== undefined) {
      setQuestion(rawQuestion);
    }

    setAsking(true);
    try {
      const res = await invoke<AiQueryResponse>('ai.ask', {
        question: q,
        defaultYear: year,
        defaultMonth: month,
      });
      setResponse(res);
    } catch (err) {
      onToast({
        kind: 'error',
        title: 'Không thể phân tích câu hỏi',
        message: err instanceof Error ? err.message : String(err),
      });
    } finally {
      setAsking(false);
    }
  };

  const handleSaveKey = async (clearKey = false) => {
    if (savingKey) return;
    setSavingKey(true);
    try {
      const saved = await invoke<AiSettingsDto>('ai.saveSettings', {
        geminiApiKey: clearKey ? '' : apiKeyInput.trim(),
        geminiModel: modelInput.trim() || 'gemini-2.5-flash',
        clearKey,
      });
      setAiSettings(saved);
      setApiKeyInput('');
      setConfigOpen(false);
      onToast({
        kind: 'success',
        message: clearKey
          ? 'Đã xóa Gemini API Key, hệ thống dùng chế độ SQL Offline.'
          : 'Đã lưu cấu hình AI cục bộ thành công.',
      });
    } catch (err) {
      onToast({
        kind: 'error',
        message: err instanceof Error ? err.message : String(err),
      });
    } finally {
      setSavingKey(false);
    }
  };

  return (
    <div className="h-full flex flex-col gap-3.5 animate-fade-in">
      {/* Header */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-[17px] font-semibold tracking-tight text-[var(--text-primary)] flex items-center gap-2">
            <Sparkles className="w-4.5 h-4.5 text-[var(--accent-text)]" />
            7. Trợ lý AI Phân tích dữ liệu chi nhánh
          </h1>
          <p className="text-[12px] text-[var(--text-muted)]">
            Hỏi bằng tiếng Việt tự nhiên về công nợ, sản lượng, đối soát kỳ trước &amp; cảnh báo bất thường (hỗ trợ cả Offline SQL và Gemini API).
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <PeriodPicker
            year={year}
            month={month}
            onChange={(y, m) => {
              setYear(y);
              setMonth(m);
            }}
          />
          <button
            type="button"
            onClick={() => setConfigOpen((v) => !v)}
            className="h-8 px-3 rounded-lg text-[12px] font-medium flex items-center gap-1.5 bg-[var(--bg-surface)] hover:bg-[var(--bg-hover)] text-[var(--text-primary)] border border-[var(--border)] cursor-pointer"
          >
            <KeyRound className="w-3.5 h-3.5 text-[var(--accent-text)]" />
            {aiSettings?.hasGeminiApiKey
              ? `Gemini (${aiSettings.maskedGeminiApiKey})`
              : 'Cấu hình Gemini Key'}
          </button>
        </div>
      </div>

      {/* Optional Gemini Config Panel */}
      {configOpen && (
        <div className="p-4 rounded-xl bg-[var(--bg-surface)] border border-[var(--border-strong)] space-y-3">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div>
              <h3 className="text-[13px] font-semibold text-[var(--text-primary)]">
                Tùy chọn kết nối Google Gemini API (để tổng hợp câu trả lời nâng cao &amp; OCR ảnh bất kỳ)
              </h3>
              <p className="text-[11.5px] text-[var(--text-muted)]">
                Nếu bỏ trống, trợ lý vẫn phân tích chính xác trực tiếp trên SQL Server bằng bộ phân tích tiếng Việt ngoại tuyến. Khóa chỉ lưu cục bộ tại máy bạn.
              </p>
            </div>
            <button
              type="button"
              onClick={() =>
                void invoke('app.openExternalUrl', {
                  url: 'https://aistudio.google.com/apikey',
                }).catch(() => {})
              }
              className="text-[11.5px] text-[var(--accent-text)] hover:underline cursor-pointer"
            >
              Lấy API Key miễn phí tại Google AI Studio ↗
            </button>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-3 gap-2.5">
            <div className="md:col-span-2">
              <label className="block text-[11px] font-medium text-[var(--text-secondary)] mb-1">
                Gemini API Key {aiSettings?.hasGeminiApiKey ? `(đang lưu: ${aiSettings.maskedGeminiApiKey})` : ''}
              </label>
              <input
                type="password"
                value={apiKeyInput}
                onChange={(e) => setApiKeyInput(e.target.value)}
                placeholder="Dán AIza... (để trống nếu chỉ đổi model)"
                className="w-full h-8.5 px-3 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] font-mono text-[12.5px] text-[var(--text-primary)] outline-none"
              />
            </div>
            <div>
              <label className="block text-[11px] font-medium text-[var(--text-secondary)] mb-1">
                Model Gemini
              </label>
              <input
                type="text"
                value={modelInput}
                onChange={(e) => setModelInput(e.target.value)}
                placeholder="gemini-2.5-flash"
                className="w-full h-8.5 px-3 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] font-mono text-[12.5px] text-[var(--text-primary)] outline-none"
              />
            </div>
          </div>

          <div className="flex flex-wrap items-center justify-end gap-2">
            {aiSettings?.hasGeminiApiKey && (
              <button
                type="button"
                disabled={savingKey}
                onClick={() => void handleSaveKey(true)}
                className="h-8 px-3 rounded-lg text-[12px] font-medium text-[var(--danger-text)] bg-[var(--danger-soft)] hover:opacity-90 flex items-center gap-1 cursor-pointer"
              >
                <Trash2 className="w-3.5 h-3.5" />
                Xóa Key
              </button>
            )}
            <button
              type="button"
              disabled={savingKey}
              onClick={() => void handleSaveKey(false)}
              className="h-8 px-3.5 rounded-lg text-[12px] font-semibold bg-[var(--accent)] hover:bg-[var(--accent-hover)] text-white cursor-pointer disabled:opacity-50"
            >
              Lưu cấu hình AI
            </button>
          </div>
        </div>
      )}

      {/* Question Input Bar */}
      <form
        onSubmit={(e) => {
          e.preventDefault();
          void submitQuestion();
        }}
        className="cosmic-frame cosmic-panel relative p-3 rounded-xl bg-[var(--bg-surface)] border border-[var(--border)] flex flex-wrap items-center gap-2.5"
      >
        <svg
          aria-hidden="true"
          viewBox="0 0 64 24"
          className="cosmic-only pointer-events-none absolute -top-2.5 right-4 w-12 h-5 z-10"
          fill="none"
        >
          <path
            d="M4 16 C18 6, 36 18, 56 6"
            stroke="url(#dcnAiComposerGoldCyan)"
            strokeWidth="1.4"
            strokeLinecap="round"
            opacity="0.85"
          />
          <circle cx="56" cy="6" r="2.2" fill="#fbbf24" />
          <circle cx="34" cy="12" r="1.5" fill="#38bdf8" />
          <defs>
            <linearGradient id="dcnAiComposerGoldCyan" x1="4" y1="16" x2="56" y2="6" gradientUnits="userSpaceOnUse">
              <stop stopColor="#38bdf8" />
              <stop offset="1" stopColor="#fbbf24" />
            </linearGradient>
          </defs>
        </svg>
        <MessageSquare className="w-4 h-4 text-[var(--accent-text)] ml-1 shrink-0" />
        <input
          type="text"
          value={question}
          onChange={(e) => setQuestion(e.target.value)}
          placeholder="Nhập câu hỏi tiếng Việt (VD: Kỳ 01/2026 còn những hộ nào nợ trên 200.000 đ?)"
          className="flex-1 min-w-[240px] h-9 px-3 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] text-[13px] text-[var(--text-primary)] outline-none"
        />
        <button
          type="submit"
          disabled={!question.trim() || asking}
          className="cosmic-btn-accent h-9 px-4 rounded-lg text-[12.5px] font-semibold bg-[var(--accent)] hover:bg-[var(--accent-hover)] text-white flex items-center gap-1.5 cursor-pointer disabled:opacity-45"
        >
          {asking ? <Loader2 className="w-3.5 h-3.5 animate-spin" /> : <Send className="w-3.5 h-3.5" />}
          Phân tích ngay
        </button>
      </form>

      {/* Quick Prompts */}
      <div className="flex flex-wrap items-center gap-1.5">
        <span className="text-[11.5px] text-[var(--text-muted)] mr-1">Gợi ý nhanh:</span>
        {SAMPLE_PROMPTS.map((sample) => (
          <button
            key={sample}
            type="button"
            disabled={asking}
            onClick={() => void submitQuestion(sample)}
            className="px-2.5 py-1 rounded-full text-[11.5px] bg-[var(--bg-elevated)] hover:bg-[var(--bg-hover)] text-[var(--text-secondary)] hover:text-[var(--text-primary)] border border-[var(--border)] transition-colors cursor-pointer disabled:opacity-50"
          >
            {sample}
          </button>
        ))}
      </div>

      {/* Response Panel */}
      <div className="flex-1 min-h-0 rounded-xl bg-[var(--bg-surface)] border border-[var(--border)] flex flex-col overflow-hidden">
        {!response ? (
          <div className="flex-1 flex flex-col items-center justify-center p-8 text-center text-[var(--text-muted)] gap-2">
            <Cpu className="w-8 h-8 opacity-60 text-[var(--accent-text)]" />
            <p className="text-[13px] font-medium text-[var(--text-secondary)]">
              Chọn một câu hỏi gợi ý phía trên hoặc gõ câu hỏi nghiệp vụ bất kỳ.
            </p>
            <p className="text-[12px] max-w-lg">
              Dữ liệu trả lời được truy vấn trực tiếp từ SQL Server hiện hành, đảm bảo khớp 100% số liệu báo cáo và hóa đơn.
            </p>
          </div>
        ) : (
          <div className="flex-1 min-h-0 flex flex-col overflow-y-auto p-4 space-y-4">
            {/* Summary Callout */}
            <div className="p-4 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border)] space-y-2">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="inline-flex items-center gap-1.5 text-[11.5px] font-semibold text-[var(--accent-text)]">
                  <CheckCircle2 className="w-3.5 h-3.5" />
                  Kỳ phân tích: {String(response.month).padStart(2, '0')}/{response.year} · Chế độ: {response.engineMode}
                </div>
                <span className="text-[10.5px] font-mono px-2 py-0.5 rounded bg-[var(--bg-surface)] border border-[var(--border)] text-[var(--text-muted)]">
                  {response.detectedIntent}
                </span>
              </div>

              <p className="text-[13.5px] leading-relaxed text-[var(--text-primary)] whitespace-pre-line">
                {response.answer}
              </p>

              {response.warning && (
                <div className="p-2.5 rounded-lg bg-[var(--warning-soft)] border border-[var(--warning)]/30 flex items-center gap-2 text-[11.5px] text-[var(--warning-text)]">
                  <AlertTriangle className="w-3.5 h-3.5 shrink-0" />
                  <span>{response.warning}</span>
                </div>
              )}
            </div>

            {/* Structured Table */}
            {response.rows.length > 0 && (
              <div className="rounded-xl border border-[var(--border)] overflow-hidden">
                <table className="w-full text-left border-collapse text-[12.5px]">
                  <thead className="bg-[var(--bg-elevated)] text-[var(--text-secondary)] border-b border-[var(--border)]">
                    <tr>
                      {response.tableHeaders.map((header, idx) => (
                        <th key={idx} className="px-3.5 py-2.5 font-semibold">
                          {header}
                        </th>
                      ))}
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[var(--border)]">
                    {response.rows.map((row, idx) => (
                      <tr key={idx} className="hover:bg-[var(--bg-hover)]/60">
                        <td className="px-3.5 py-2 font-mono font-medium text-[var(--text-primary)]">
                          {row.col1}
                        </td>
                        <td className="px-3.5 py-2 text-[var(--text-primary)]">{row.col2}</td>
                        <td className="px-3.5 py-2 text-[var(--text-secondary)] tabular-nums">
                          {row.col3}
                        </td>
                        <td className="px-3.5 py-2 text-[var(--text-secondary)]">{row.col4}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}

            {/* Follow-up Suggestions */}
            {response.suggestedFollowUps.length > 0 && (
              <div className="flex flex-wrap items-center gap-1.5 pt-1">
                <span className="text-[11.5px] text-[var(--text-muted)] mr-1">Hỏi tiếp:</span>
                {response.suggestedFollowUps.map((f) => (
                  <button
                    key={f}
                    type="button"
                    disabled={asking}
                    onClick={() => void submitQuestion(f)}
                    className="px-2.5 py-1 rounded-full text-[11.5px] bg-[var(--accent-soft)] hover:opacity-90 text-[var(--accent-text)] border border-[var(--accent)]/30 cursor-pointer"
                  >
                    {f}
                  </button>
                ))}
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  );
};
