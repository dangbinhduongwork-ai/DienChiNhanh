import React, { useEffect, useState } from 'react';
import {
  Database,
  CheckCircle2,
  AlertTriangle,
  Loader2,
  PlugZap,
  Save,
  X,
  FolderOpen,
} from 'lucide-react';
import { invoke } from '../lib/bridge';
import {
  AppInfoDto,
  ConnectionMode,
  DbConnectionSettings,
  DbTestResult,
  ToastItem,
} from '../lib/types';

interface DbSettingsModalProps {
  open: boolean;
  isAuthenticated?: boolean;
  initialError?: string | null;
  onClose: () => void;
  onConnected: (info: AppInfoDto) => void;
  onOpenConfigFolder: () => void;
  onToast: (toast: Omit<ToastItem, 'id'>) => void;
}

const SERVER_PRESETS = ['.', '.\\SQLEXPRESS', '(localdb)\\MSSQLLocalDB'];
const API_PRESETS = ['http://localhost:5088'];

export const DbSettingsModal: React.FC<DbSettingsModalProps> = ({
  open,
  isAuthenticated = false,
  initialError,
  onClose,
  onConnected,
  onOpenConfigFolder,
  onToast,
}) => {
  const [connectionMode, setConnectionMode] = useState<ConnectionMode>('DirectSql');
  const [apiBaseUrl, setApiBaseUrl] = useState('http://localhost:5088');
  const [server, setServer] = useState('.');
  const [database, setDatabase] = useState('DienChiNhanh');
  const [useWindowsAuth, setUseWindowsAuth] = useState(true);
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [trustServerCertificate, setTrustServerCertificate] = useState(true);
  const [connStrInput, setConnStrInput] = useState('');

  const [testing, setTesting] = useState(false);
  const [saving, setSaving] = useState(false);
  const [testResult, setTestResult] = useState<DbTestResult | null>(null);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setTestResult(null);
    setErrorMsg(initialError ?? null);

    void invoke<DbConnectionSettings>('db.getSettings')
      .then((s) => {
        if (!s) return;
        setConnectionMode(s.connectionMode === 'ApiServer' ? 'ApiServer' : 'DirectSql');
        setApiBaseUrl(s.apiBaseUrl || 'http://localhost:5088');
        setServer(s.server || (isAuthenticated ? '.' : ''));
        setDatabase(s.database || (isAuthenticated ? 'DienChiNhanh' : ''));
        setUseWindowsAuth(Boolean(s.useWindowsAuth));
        setUsername(s.username || '');
        setPassword(s.password || '');
        setTrustServerCertificate(
          s.trustServerCertificate === undefined ? true : s.trustServerCertificate,
        );
      })
      .catch(() => {});
  }, [open, initialError, isAuthenticated]);

  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape' && !saving && !testing) onClose();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, saving, testing, onClose]);

  if (!open) return null;

  const buildPayload = () => ({
    connectionMode,
    apiBaseUrl: apiBaseUrl.trim(),
    server: server.trim(),
    database: database.trim(),
    useWindowsAuth,
    username: username.trim(),
    password,
    trustServerCertificate,
  });

  const handleTest = async () => {
    if (testing || saving) return;
    setErrorMsg(null);
    setTestResult(null);
    setTesting(true);
    try {
      const res = await invoke<DbTestResult>('db.testConnection', buildPayload());
      setTestResult(res);
    } catch (err) {
      setErrorMsg(err instanceof Error ? err.message : String(err));
    } finally {
      setTesting(false);
    }
  };

  const handleParseConnStr = async () => {
    if (!connStrInput.trim() || testing || saving) return;
    setErrorMsg(null);
    setTestResult(null);
    try {
      const parsed = await invoke<DbConnectionSettings>('db.parseConnectionString', {
        connectionString: connStrInput.trim(),
      });
      setServer(parsed.server || '');
      setDatabase(parsed.database || '');
      setUseWindowsAuth(Boolean(parsed.useWindowsAuth));
      setUsername(parsed.username || '');
      setPassword(parsed.password || '');
      setTrustServerCertificate(
        parsed.trustServerCertificate === undefined ? true : parsed.trustServerCertificate,
      );
      setConnStrInput('');
      onToast({
        kind: 'info',
        message: 'Đã tách thông số từ chuỗi kết nối. Hãy nhấn Kiểm tra hoặc Lưu & Kết nối.',
      });
    } catch (err) {
      setErrorMsg(err instanceof Error ? err.message : String(err));
    }
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    if (saving || testing) return;
    setErrorMsg(null);
    setSaving(true);
    try {
      const info = await invoke<AppInfoDto>('db.saveSettings', buildPayload());
      onToast({
        kind: 'success',
        message:
          info.connectionMode === 'ApiServer'
            ? `Đã kết nối API Server (${info.apiBaseUrl}).`
            : isAuthenticated && info.server
              ? `Đã kết nối SQL Server (${info.server} · ${info.database}).`
              : 'Đã lưu cấu hình và kết nối SQL Server thành công.',
      });
      onConnected(info);
      onClose();
    } catch (err) {
      const msg = err instanceof Error ? err.message : String(err);
      setErrorMsg(msg);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-[2px] p-4"
      onMouseDown={(e) => {
        if (e.target === e.currentTarget && !saving && !testing) onClose();
      }}
    >
      <div className="animate-modal-in w-full max-w-[520px] rounded-xl bg-[var(--bg-surface)] border border-[var(--border-strong)] shadow-[var(--shadow-modal)] overflow-hidden">
        {/* Header */}
        <div className="px-5 py-3.5 border-b border-[var(--border)] bg-[var(--bg-elevated)] flex items-center justify-between">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-[var(--accent-soft)] text-[var(--accent-text)] flex items-center justify-center">
              <Database className="w-4 h-4" />
            </div>
            <div>
              <h3 className="text-[14px] font-semibold text-[var(--text-primary)]">
                Cấu hình kết nối dữ liệu chi nhánh
              </h3>
              <p className="text-[11.5px] text-[var(--text-muted)]">
                Chọn kết nối SQL Server trực tiếp hoặc qua Web API + SignalR thời gian thực.
              </p>
            </div>
          </div>

          <button
            type="button"
            disabled={saving || testing}
            onClick={onClose}
            className="w-7 h-7 rounded-md flex items-center justify-center text-[var(--text-muted)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-hover)] cursor-pointer disabled:opacity-40"
          >
            <X className="w-4 h-4" />
          </button>
        </div>

        <form onSubmit={(e) => void handleSave(e)} className="p-5 space-y-4">
          {!isAuthenticated && connectionMode === 'DirectSql' && (
            <div className="p-2.5 rounded-lg bg-[var(--bg-elevated)] border border-[var(--border)] text-[11.5px] text-[var(--text-muted)]">
              Tên máy chủ và CSDL SQL hiện hành được ẩn trước khi đăng nhập để bảo mật thông tin hệ thống. Bạn vẫn có thể nhập máy chủ mới nếu cần.
            </div>
          )}

          {errorMsg && (
            <div className="p-3 rounded-lg bg-[var(--danger-soft)] border border-[var(--danger)]/30 flex items-start gap-2 text-[12px] text-[var(--danger-text)]">
              <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
              <span className="break-words">{errorMsg}</span>
            </div>
          )}

          {testResult && (
            <div className="p-3 rounded-lg bg-[var(--success-soft)] border border-[var(--success)]/30 flex items-start gap-2 text-[12px] text-[var(--success-text)]">
              <CheckCircle2 className="w-4 h-4 shrink-0 mt-0.5" />
              <div className="space-y-0.5">
                <div className="font-semibold">
                  {connectionMode === 'ApiServer'
                    ? 'Kết nối API Server thành công!'
                    : `Kết nối thành công! (${testResult.databaseExists ? `CSDL '${database}' đã tồn tại` : `CSDL '${database}' sẽ được tạo tự động khi lưu`})`}
                </div>
                <div className="text-[11px] opacity-90">{testResult.serverVersion}</div>
              </div>
            </div>
          )}

          {/* Connection Mode Switcher */}
          <div>
            <label className="block text-[11.5px] font-medium text-[var(--text-secondary)] mb-1.5">
              Chế độ kết nối
            </label>
            <div className="grid grid-cols-2 gap-2">
              <button
                type="button"
                onClick={() => {
                  setConnectionMode('DirectSql');
                  setTestResult(null);
                  setErrorMsg(null);
                }}
                className={`h-9 rounded-lg text-[12px] font-medium border transition-colors cursor-pointer ${
                  connectionMode === 'DirectSql'
                    ? 'bg-[var(--accent-soft)] text-[var(--accent-text)] border-[var(--accent)]/50'
                    : 'bg-[var(--bg-elevated)] text-[var(--text-secondary)] border-[var(--border)] hover:text-[var(--text-primary)]'
                }`}
              >
                SQL Server trực tiếp
              </button>
              <button
                type="button"
                onClick={() => {
                  setConnectionMode('ApiServer');
                  setTestResult(null);
                  setErrorMsg(null);
                }}
                className={`h-9 rounded-lg text-[12px] font-medium border transition-colors cursor-pointer ${
                  connectionMode === 'ApiServer'
                    ? 'bg-[var(--accent-soft)] text-[var(--accent-text)] border-[var(--accent)]/50'
                    : 'bg-[var(--bg-elevated)] text-[var(--text-secondary)] border-[var(--border)] hover:text-[var(--text-primary)]'
                }`}
              >
                Qua API Server &amp; SignalR
              </button>
            </div>
          </div>

          {connectionMode === 'ApiServer' ? (
            <div className="space-y-3">
              <div>
                <div className="flex items-center justify-between mb-1">
                  <label className="text-[11.5px] font-medium text-[var(--text-secondary)]">
                    Địa chỉ máy chủ API (DienChiNhanh.Api) *
                  </label>
                  <div className="flex items-center gap-1">
                    {API_PRESETS.map((preset) => (
                      <button
                        key={preset}
                        type="button"
                        onClick={() => setApiBaseUrl(preset)}
                        className={`px-2 py-0.5 rounded text-[10.5px] font-mono border transition-colors cursor-pointer ${
                          apiBaseUrl === preset
                            ? 'bg-[var(--accent-soft)] text-[var(--accent-text)] border-[var(--accent)]/40'
                            : 'bg-[var(--bg-elevated)] text-[var(--text-muted)] hover:text-[var(--text-primary)] border-[var(--border)]'
                        }`}
                      >
                        {preset}
                      </button>
                    ))}
                  </div>
                </div>
                <input
                  type="text"
                  value={apiBaseUrl}
                  onChange={(e) => setApiBaseUrl(e.target.value)}
                  placeholder="http://localhost:5088 hoặc http://192.168.1.10:5088"
                  className="w-full h-9 px-3 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] font-mono text-[13px] text-[var(--text-primary)] outline-none"
                />
              </div>

              <div className="p-3 rounded-lg bg-[var(--bg-elevated)] border border-[var(--border)] text-[11.5px] text-[var(--text-muted)] space-y-1">
                <p>
                  • Máy trạm không cần lưu mật khẩu SQL Server; mọi xác thực sử dụng JWT Bearer và nhận cập nhật tức thì qua SignalR (<code className="font-mono">/hubs/branch</code>).
                </p>
                <p>
                  • Cổng tra cứu hóa đơn dành cho khách hàng mở tại:{' '}
                  <code className="font-mono text-[var(--accent-text)]">
                    {(apiBaseUrl.trim().replace(/\/+$/, '') || 'http://localhost:5088')}/portal
                  </code>
                </p>
              </div>
            </div>
          ) : (
            <>
              {/* Quick paste Connection String for Cloud SQL */}
          <div className="p-2.5 rounded-lg bg-[var(--bg-elevated)] border border-[var(--border)] space-y-1.5">
            <label className="block text-[11px] font-medium text-[var(--text-secondary)]">
              Dán nhanh chuỗi kết nối (Azure SQL / Somee / VPS)
            </label>
            <div className="flex items-center gap-2">
              <input
                type="text"
                value={connStrInput}
                onChange={(e) => setConnStrInput(e.target.value)}
                placeholder="Server=tcp:xxx.database.windows.net,1433;Database=...;User ID=...;Password=...;"
                className="flex-1 h-8 px-2.5 rounded-md bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] font-mono text-[11.5px] text-[var(--text-primary)] outline-none"
              />
              <button
                type="button"
                disabled={!connStrInput.trim() || testing || saving}
                onClick={() => void handleParseConnStr()}
                className="h-8 px-3 rounded-md text-[11.5px] font-medium bg-[var(--bg-surface)] hover:bg-[var(--bg-hover)] text-[var(--text-primary)] border border-[var(--border-strong)] cursor-pointer disabled:opacity-45 shrink-0"
              >
                Điền tự động
              </button>
            </div>
            <p className="text-[11px] text-[var(--text-muted)]">
              Mẹo dùng chung nhóm: nhiều máy cùng trỏ về 1 Cloud SQL (hoặc chép kèm tệp <code className="font-mono">appsettings.json</code> cạnh <code className="font-mono">.exe</code>) sẽ đồng bộ dữ liệu theo thời gian thực.
            </p>
          </div>

          {/* Server + Quick Presets */}
          <div>
            <div className="flex items-center justify-between mb-1">
              <label className="text-[11.5px] font-medium text-[var(--text-secondary)]">
                Máy chủ (Server / Instance) *
              </label>
              <div className="flex items-center gap-1">
                {SERVER_PRESETS.map((preset) => (
                  <button
                    key={preset}
                    type="button"
                    onClick={() => setServer(preset)}
                    className={`px-2 py-0.5 rounded text-[10.5px] font-mono border transition-colors cursor-pointer ${
                      server === preset
                        ? 'bg-[var(--accent-soft)] text-[var(--accent-text)] border-[var(--accent)]/40'
                        : 'bg-[var(--bg-elevated)] text-[var(--text-muted)] hover:text-[var(--text-primary)] border-[var(--border)]'
                    }`}
                  >
                    {preset}
                  </button>
                ))}
              </div>
            </div>
            <input
              type="text"
              value={server}
              onChange={(e) => setServer(e.target.value)}
              placeholder="VD: . hoặc .\SQLEXPRESS hoặc 192.168.1.10,1433"
              className="w-full h-9 px-3 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] font-mono text-[13px] text-[var(--text-primary)] outline-none"
            />
          </div>

          {/* Database Name */}
          <div>
            <label className="block text-[11.5px] font-medium text-[var(--text-secondary)] mb-1">
              Tên cơ sở dữ liệu (Database) *
            </label>
            <input
              type="text"
              value={database}
              onChange={(e) => setDatabase(e.target.value)}
              placeholder="DienChiNhanh"
              className="w-full h-9 px-3 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] font-mono text-[13px] text-[var(--text-primary)] outline-none"
            />
          </div>

          {/* Auth Mode */}
          <div>
            <label className="block text-[11.5px] font-medium text-[var(--text-secondary)] mb-1.5">
              Phương thức xác thực
            </label>
            <div className="grid grid-cols-2 gap-2">
              <button
                type="button"
                onClick={() => setUseWindowsAuth(true)}
                className={`h-9 rounded-lg text-[12.5px] font-medium border transition-colors cursor-pointer ${
                  useWindowsAuth
                    ? 'bg-[var(--accent-soft)] text-[var(--accent-text)] border-[var(--accent)]/50'
                    : 'bg-[var(--bg-elevated)] text-[var(--text-secondary)] border-[var(--border)] hover:text-[var(--text-primary)]'
                }`}
              >
                Windows Authentication
              </button>
              <button
                type="button"
                onClick={() => setUseWindowsAuth(false)}
                className={`h-9 rounded-lg text-[12.5px] font-medium border transition-colors cursor-pointer ${
                  !useWindowsAuth
                    ? 'bg-[var(--accent-soft)] text-[var(--accent-text)] border-[var(--accent)]/50'
                    : 'bg-[var(--bg-elevated)] text-[var(--text-secondary)] border-[var(--border)] hover:text-[var(--text-primary)]'
                }`}
              >
                SQL Server Login
              </button>
            </div>
          </div>

          {!useWindowsAuth && (
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-[11.5px] font-medium text-[var(--text-secondary)] mb-1">
                  Tên đăng nhập (sa / user) *
                </label>
                <input
                  type="text"
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  placeholder="sa"
                  className="w-full h-8.5 px-2.5 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] font-mono text-[12.5px] text-[var(--text-primary)] outline-none"
                />
              </div>
              <div>
                <label className="block text-[11.5px] font-medium text-[var(--text-secondary)] mb-1">
                  Mật khẩu
                </label>
                <input
                  type="password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="••••••••"
                  className="w-full h-8.5 px-2.5 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] text-[12.5px] text-[var(--text-primary)] outline-none"
                />
              </div>
            </div>
          )}

          <label className="inline-flex items-center gap-2 text-[12px] text-[var(--text-secondary)] cursor-pointer select-none">
            <input
              type="checkbox"
              checked={trustServerCertificate}
              onChange={(e) => setTrustServerCertificate(e.target.checked)}
              className="accent-[var(--accent)] rounded cursor-pointer"
            />
            Tin cậy chứng chỉ máy chủ cục bộ (TrustServerCertificate=True)
          </label>
            </>
          )}

          {/* Footer Actions */}
          <div className="pt-3 border-t border-[var(--border)] flex flex-wrap items-center justify-between gap-2">
            <button
              type="button"
              onClick={onOpenConfigFolder}
              className="h-8.5 px-2.5 rounded-lg text-[11.5px] font-medium text-[var(--text-muted)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-hover)] flex items-center gap-1.5 cursor-pointer"
              title="Mở thư mục chứa db-config.json và app.log"
            >
              <FolderOpen className="w-3.5 h-3.5" />
              Thư mục cấu hình
            </button>

            <div className="flex items-center gap-2">
              <button
                type="button"
                disabled={testing || saving}
                onClick={() => void handleTest()}
                className="h-8.5 px-3 rounded-lg text-[12.5px] font-medium bg-[var(--bg-elevated)] hover:bg-[var(--bg-hover)] text-[var(--text-primary)] border border-[var(--border-strong)] flex items-center gap-1.5 cursor-pointer disabled:opacity-50"
              >
                {testing ? (
                  <Loader2 className="w-3.5 h-3.5 animate-spin" />
                ) : (
                  <PlugZap className="w-3.5 h-3.5" />
                )}
                Kiểm tra kết nối
              </button>

              <button
                type="submit"
                disabled={saving || testing}
                className="h-8.5 px-4 rounded-lg text-[12.5px] font-semibold bg-[var(--accent)] hover:bg-[var(--accent-hover)] text-white flex items-center gap-1.5 cursor-pointer disabled:opacity-50"
              >
                {saving ? (
                  <Loader2 className="w-3.5 h-3.5 animate-spin" />
                ) : (
                  <Save className="w-3.5 h-3.5" />
                )}
                {connectionMode === 'ApiServer' ? 'Lưu & Kết nối API' : 'Lưu & Kết nối CSDL'}
              </button>
            </div>
          </div>
        </form>
      </div>
    </div>
  );
};
