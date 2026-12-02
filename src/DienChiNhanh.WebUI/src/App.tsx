import React, { useCallback, useEffect, useRef, useState } from 'react';
import { Loader2, Zap, Database } from 'lucide-react';
import { invoke, subscribeHostEvents } from './lib/bridge';
import {
  AppInfoDto,
  DataChangedPayload,
  InvoiceFocusNav,
  TabKey,
  ThemeMode,
  ToastItem,
  UserDto,
} from './lib/types';
import { TitleBar } from './components/TitleBar';
import { NAV_ITEMS, Sidebar } from './components/Sidebar';
import { CommandPalette } from './components/CommandPalette';
import { ToastContainer } from './components/ToastContainer';
import { DbSettingsModal } from './components/DbSettingsModal';
import { UpdateModal } from './components/UpdateModal';
import { LoginView } from './views/LoginView';
import { DashboardView } from './views/DashboardView';
import { CustomersView } from './views/CustomersView';
import { ReadingsView } from './views/ReadingsView';
import { TariffsView } from './views/TariffsView';
import { InvoicesView } from './views/InvoicesView';
import { ReportsView } from './views/ReportsView';
import { AdminView } from './views/AdminView';
import { AiAssistantView } from './views/AiAssistantView';

const THEME_STORAGE_KEY = 'dcn_theme_mode';

function getInitialTheme(): ThemeMode {
  try {
    const saved = localStorage.getItem(THEME_STORAGE_KEY);
    if (saved === 'light' || saved === 'dark') return saved;
  } catch {
    // ignore storage errors
  }
  return 'dark';
}

export const App: React.FC = () => {
  const [activeTab, setActiveTab] = useState<TabKey>('dashboard');
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [theme, setTheme] = useState<ThemeMode>(getInitialTheme);
  const [maximized, setMaximized] = useState(false);
  const [paletteOpen, setPaletteOpen] = useState(false);
  const [dbModalOpen, setDbModalOpen] = useState(false);
  const [updateModalOpen, setUpdateModalOpen] = useState(false);
  const [appInfo, setAppInfo] = useState<AppInfoDto | null>(null);
  const [currentUser, setCurrentUser] = useState<UserDto | null>(null);
  const currentUserRef = useRef<UserDto | null>(null);
  currentUserRef.current = currentUser;
  const [dataRefreshKey, setDataRefreshKey] = useState(0);
  const [toasts, setToasts] = useState<ToastItem[]>([]);
  const [invoiceFocusNav, setInvoiceFocusNav] = useState<InvoiceFocusNav | null>(null);

  const pushToast = useCallback((toast: Omit<ToastItem, 'id'>) => {
    const id = `toast_${Date.now()}_${Math.random().toString(36).slice(2, 7)}`;
    setToasts((prev) => [...prev.slice(-3), { ...toast, id }]);
    setTimeout(() => {
      setToasts((prev) => prev.filter((t) => t.id !== id));
    }, 4200);
  }, []);

  const dismissToast = useCallback((id: string) => {
    setToasts((prev) => prev.filter((t) => t.id !== id));
  }, []);

  // Apply theme attribute & sync native DWM theme
  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme);
    try {
      localStorage.setItem(THEME_STORAGE_KEY, theme);
    } catch {
      // ignore
    }
    void invoke('window.setTheme', { isDark: theme === 'dark' }).catch(() => {});
  }, [theme]);

  // Initial host state + window/db events
  useEffect(() => {
    void invoke<{ maximized: boolean }>('window.getState')
      .then((res) => setMaximized(Boolean(res?.maximized)))
      .catch(() => {});

    void invoke<AppInfoDto>('app.getInfo')
      .then((info) => {
        if (info) {
          setAppInfo(info);
          if (!info.initializing && !info.connected) {
            setDbModalOpen(true);
          }
        }
      })
      .catch(() => {});

    void invoke<UserDto | null>('auth.getSession')
      .then((user) => {
        if (user) setCurrentUser(user);
      })
      .catch(() => {});

    return subscribeHostEvents((ev) => {
      if (ev.event === 'window.stateChanged') {
        setMaximized(Boolean(ev.maximized));
      } else if (ev.event === 'db.statusChanged' && ev.info) {
        const nextInfo = ev.info as AppInfoDto;
        setAppInfo(nextInfo);
        if (!nextInfo.initializing) {
          if (nextInfo.connected) {
            setDataRefreshKey((k) => k + 1);
          } else {
            setDbModalOpen(true);
          }
        }
      } else if (ev.event === 'data.changed' && ev.payload) {
        const changed = ev.payload as DataChangedPayload;
        const activeUsername = currentUserRef.current?.username;
        if (!activeUsername || changed.actor !== activeUsername) {
          pushToast({
            kind: 'info',
            title: 'Đồng bộ thời gian thực',
            message: `${changed.summary} (${changed.actor})`,
          });
          setDataRefreshKey((k) => k + 1);
        }
      }
    });
  }, [pushToast]);

  // Global keyboard shortcuts (Ctrl+K, Ctrl+0..6)
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        setPaletteOpen((prev) => !prev);
      } else if (currentUser && (e.ctrlKey || e.metaKey) && e.key >= '0' && e.key <= '7') {
        const idx = Number(e.key);
        const item = NAV_ITEMS[idx];
        if (item && item.allowedRoles.includes(currentUser.role)) {
          e.preventDefault();
          setActiveTab(item.key);
        }
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [currentUser]);

  const handleToggleTheme = useCallback(() => {
    setTheme((prev) => (prev === 'dark' ? 'light' : 'dark'));
  }, []);

  const handleOpenConfigFolder = useCallback(() => {
    void invoke('app.openDbFolder').catch((err) => {
      pushToast({
        kind: 'error',
        message: err instanceof Error ? err.message : 'Không thể mở thư mục cấu hình.',
      });
    });
  }, [pushToast]);

  const handleOpenInvoiceFromReading = useCallback((nav: InvoiceFocusNav) => {
    setInvoiceFocusNav(nav);
    setActiveTab('invoices');
  }, []);

  const handleDbConnected = useCallback((nextInfo: AppInfoDto) => {
    setAppInfo(nextInfo);
    setCurrentUser(null);
    setDataRefreshKey((k) => k + 1);
  }, []);

  const handleLoginSuccess = useCallback((user: UserDto) => {
    setCurrentUser(user);
    setActiveTab('dashboard');
    setDataRefreshKey((k) => k + 1);
  }, []);

  const handleLogout = useCallback(() => {
    void invoke('auth.logout').catch(() => {});
    setCurrentUser(null);
    setActiveTab('dashboard');
  }, []);

  const isInitializing = appInfo === null || appInfo.initializing;

  return (
    <div className="h-screen w-screen flex flex-col bg-[var(--bg-canvas)] text-[var(--text-primary)] overflow-hidden">
      <TitleBar
        theme={theme}
        maximized={maximized}
        onToggleTheme={handleToggleTheme}
        onOpenPalette={() => setPaletteOpen(true)}
      />

      <div className="flex-1 min-h-0 flex">
        {currentUser && (
          <Sidebar
            activeTab={activeTab}
            collapsed={sidebarCollapsed}
            appInfo={appInfo}
            currentUser={currentUser}
            onSelectTab={setActiveTab}
            onToggleCollapse={() => setSidebarCollapsed((c) => !c)}
            onOpenDbSettings={() => setDbModalOpen(true)}
            onOpenUpdateModal={() => setUpdateModalOpen(true)}
            onLogout={handleLogout}
          />
        )}

        <main key={dataRefreshKey} className="flex-1 min-w-0 min-h-0 p-4 overflow-hidden">
          {isInitializing ? (
            <div className="h-full flex flex-col items-center justify-center gap-4 text-center animate-fade-in">
              <div className="w-12 h-12 rounded-2xl bg-gradient-to-br from-blue-500 to-cyan-400 flex items-center justify-center shadow-lg">
                <Zap className="w-6 h-6 text-white animate-pulse" />
              </div>
              <div className="space-y-1">
                <div className="flex items-center justify-center gap-2 text-[15px] font-semibold text-[var(--text-primary)]">
                  <Loader2 className="w-4 h-4 animate-spin text-[var(--accent-text)]" />
                  {appInfo?.connectionMode === 'ApiServer'
                    ? 'Đang kết nối máy chủ API Chi nhánh...'
                    : 'Đang kết nối Microsoft SQL Server...'}
                </div>
                <p className="text-[12.5px] text-[var(--text-muted)]">
                  {appInfo?.connectionMode === 'ApiServer'
                    ? 'Đang kiểm tra trạng thái Web API và kênh đồng bộ thời gian thực.'
                    : 'Đang kiểm tra cấu trúc bảng và đồng bộ dữ liệu chi nhánh điện.'}
                </p>
              </div>
              {appInfo && (
                <div className="inline-flex items-center gap-2 px-3 py-1.5 rounded-full bg-[var(--bg-surface)] border border-[var(--border)] text-[11.5px] font-mono text-[var(--text-secondary)]">
                  <Database className="w-3.5 h-3.5 text-[var(--accent-text)]" />
                  {appInfo.connectionMode === 'ApiServer'
                    ? appInfo.apiBaseUrl
                    : `${appInfo.server} · ${appInfo.database}`}
                </div>
              )}
            </div>
          ) : !currentUser ? (
            <LoginView
              appInfo={appInfo}
              onLoginSuccess={handleLoginSuccess}
              onOpenDbSettings={() => setDbModalOpen(true)}
              onToast={pushToast}
            />
          ) : (
            <>
              {activeTab === 'dashboard' && (
                <DashboardView
                  onNavigateTab={(tab) => {
                    const target = NAV_ITEMS.find((n) => n.key === tab);
                    if (target && target.allowedRoles.includes(currentUser.role)) {
                      setActiveTab(tab);
                    } else {
                      pushToast({
                        kind: 'info',
                        message: 'Vai trò hiện tại không có quyền truy cập màn hình này.',
                      });
                    }
                  }}
                  onToast={pushToast}
                />
              )}
              {activeTab === 'customers' && (
                <CustomersView userRole={currentUser.role} onToast={pushToast} />
              )}
              {activeTab === 'readings' && (
                <ReadingsView
                  userRole={currentUser.role}
                  onOpenInvoice={handleOpenInvoiceFromReading}
                  onToast={pushToast}
                />
              )}
              {activeTab === 'tariffs' && (
                <TariffsView userRole={currentUser.role} onToast={pushToast} />
              )}
              {activeTab === 'invoices' && (
                <InvoicesView
                  userRole={currentUser.role}
                  focusNav={invoiceFocusNav}
                  onClearFocusNav={() => setInvoiceFocusNav(null)}
                  onToast={pushToast}
                />
              )}
              {activeTab === 'reports' && <ReportsView onToast={pushToast} />}
              {activeTab === 'admin' && currentUser.role === 'Admin' && (
                <AdminView currentUser={currentUser} onToast={pushToast} />
              )}
              {activeTab === 'ai' && <AiAssistantView onToast={pushToast} />}
            </>
          )}
        </main>
      </div>

      <CommandPalette
        open={paletteOpen}
        theme={theme}
        currentUser={currentUser}
        onClose={() => setPaletteOpen(false)}
        onSelectTab={setActiveTab}
        onToggleTheme={handleToggleTheme}
        onToggleSidebar={() => setSidebarCollapsed((c) => !c)}
        onOpenDbSettings={() => setDbModalOpen(true)}
        onOpenUpdateModal={() => setUpdateModalOpen(true)}
        onLogout={handleLogout}
      />

      <DbSettingsModal
        open={dbModalOpen}
        initialError={
          appInfo && !appInfo.initializing && !appInfo.connected ? appInfo.connectionError : null
        }
        onClose={() => setDbModalOpen(false)}
        onConnected={handleDbConnected}
        onOpenConfigFolder={handleOpenConfigFolder}
        onToast={pushToast}
      />

      <UpdateModal
        open={updateModalOpen}
        onClose={() => setUpdateModalOpen(false)}
        onToast={pushToast}
      />

      <ToastContainer toasts={toasts} onDismiss={dismissToast} />
    </div>
  );
};

export default App;
