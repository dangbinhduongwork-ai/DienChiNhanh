import React, { useEffect, useRef, useState } from 'react';
import {
  Sparkles,
  X,
  Upload,
  Link2,
  Trash2,
  RotateCcw,
  Check,
  Loader2,
  Image as ImageIcon,
  Sun,
  Moon,
  SlidersHorizontal,
} from 'lucide-react';
import { ThemeConfig, ThemeMode, WallpaperPosition } from '../lib/types';
import {
  WALLPAPER_PRESETS,
  sanitizeWallpaperUrl,
  toSafeCssUrl,
} from '../lib/themeStorage';

interface ThemeSettingsModalProps {
  open: boolean;
  config: ThemeConfig;
  customWallpaperDataUrl: string | null;
  onClose: () => void;
  onChangeConfig: (next: ThemeConfig) => void;
  onUploadWallpaper: (file: File) => Promise<void>;
  onClearCustomWallpaper: () => Promise<void>;
  onResetDefaults: () => Promise<void>;
}

const MODE_OPTIONS: Array<{
  mode: ThemeMode;
  title: string;
  desc: string;
  icon: React.ComponentType<{ className?: string }>;
}> = [
  {
    mode: 'cosmic',
    title: 'Kính mờ Vàng-Xanh',
    desc: 'Nền tùy chỉnh & viền sáng',
    icon: Sparkles,
  },
  {
    mode: 'dark',
    title: 'Tối cổ điển',
    desc: 'Nền tối tối giản, độ tương phản cao',
    icon: Moon,
  },
  {
    mode: 'light',
    title: 'Sáng',
    desc: 'Nền sáng ban ngày rõ nét',
    icon: Sun,
  },
];

const POSITION_OPTIONS: Array<{ value: WallpaperPosition; label: string }> = [
  { value: 'center', label: 'Giữa (Center)' },
  { value: 'top', label: 'Phía trên (Top)' },
  { value: 'bottom', label: 'Phía dưới (Bottom)' },
];

export const ThemeSettingsModal: React.FC<ThemeSettingsModalProps> = ({
  open,
  config,
  customWallpaperDataUrl,
  onClose,
  onChangeConfig,
  onUploadWallpaper,
  onClearCustomWallpaper,
  onResetDefaults,
}) => {
  const fileInputRef = useRef<HTMLInputElement>(null);
  const [urlInput, setUrlInput] = useState(config.customWallpaperUrl);
  const [urlError, setUrlError] = useState<string | null>(null);
  const [checkingUrl, setCheckingUrl] = useState(false);
  const [dragOver, setDragOver] = useState(false);
  const [uploading, setUploading] = useState(false);

  useEffect(() => {
    if (open) {
      setUrlInput(config.customWallpaperUrl);
      setUrlError(null);
    }
  }, [open, config.customWallpaperUrl]);

  useEffect(() => {
    if (!open) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        e.preventDefault();
        onClose();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [open, onClose]);

  if (!open) return null;

  const handleFilePicked = async (file: File | undefined) => {
    if (!file || uploading) return;
    setUploading(true);
    try {
      await onUploadWallpaper(file);
    } finally {
      setUploading(false);
      if (fileInputRef.current) {
        fileInputRef.current.value = '';
      }
    }
  };

  const handleApplyUrl = async (e: React.FormEvent) => {
    e.preventDefault();
    if (checkingUrl) return;
    setUrlError(null);

    const safeUrl = sanitizeWallpaperUrl(urlInput);
    if (!safeUrl) {
      setUrlError('URL ảnh phải bắt đầu bằng http:// hoặc https:// và đúng định dạng.');
      return;
    }

    setCheckingUrl(true);
    try {
      await new Promise<void>((resolve, reject) => {
        const img = new Image();
        const timer = window.setTimeout(() => {
          img.onload = null;
          img.onerror = null;
          reject(new Error('Hết thời gian tải ảnh từ đường dẫn đã nhập.'));
        }, 8000);
        img.onload = () => {
          window.clearTimeout(timer);
          resolve();
        };
        img.onerror = () => {
          window.clearTimeout(timer);
          reject(new Error('Không tải được ảnh từ đường dẫn này (URL không phải ảnh hoặc bị chặn).'));
        };
        img.src = safeUrl;
      });

      onChangeConfig({
        ...config,
        mode: 'cosmic',
        customWallpaperUrl: safeUrl,
        hasCustomImage: false,
      });
    } catch (err) {
      setUrlError(err instanceof Error ? err.message : 'Không tải được ảnh từ URL.');
    } finally {
      setCheckingUrl(false);
    }
  };

  const activeCustomPreview = config.hasCustomImage
    ? customWallpaperDataUrl
    : config.customWallpaperUrl
      ? config.customWallpaperUrl
      : null;

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/65 backdrop-blur-[3px] p-4"
      onMouseDown={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
    >
      <div className="animate-modal-in w-full max-w-[600px] max-h-[90vh] flex flex-col rounded-2xl bg-[var(--bg-surface)] border border-[var(--border-strong)] shadow-[var(--shadow-modal)] overflow-hidden">
        {/* Header */}
        <div className="px-5 py-3.5 border-b border-[var(--border)] bg-[var(--bg-elevated)] flex items-center justify-between shrink-0">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-gradient-to-br from-amber-400/25 via-sky-400/25 to-cyan-500/25 border border-amber-400/40 flex items-center justify-center">
              <Sparkles className="w-4 h-4 text-[var(--gold)]" />
            </div>
            <div>
              <h2 className="text-[14.5px] font-semibold text-[var(--text-primary)]">
                Tùy chỉnh giao diện &amp; Hình nền
              </h2>
              <p className="text-[11.5px] text-[var(--text-muted)]">
                Cá nhân hóa kính mờ, ảnh nền riêng và viền phát sáng Vàng – Xanh
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            title="Đóng"
            className="w-7 h-7 rounded-md flex items-center justify-center text-[var(--text-muted)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-hover)] transition-colors cursor-pointer"
          >
            <X className="w-4 h-4" />
          </button>
        </div>

        {/* Scrollable Content */}
        <div className="flex-1 overflow-y-auto p-5 space-y-5">
          {/* 1. Theme Mode Selector */}
          <section className="space-y-2">
            <label className="block text-[11.5px] font-semibold uppercase tracking-wider text-[var(--text-muted)]">
              Chế độ giao diện
            </label>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
              {MODE_OPTIONS.map((opt) => {
                const Icon = opt.icon;
                const active = config.mode === opt.mode;
                return (
                  <button
                    key={opt.mode}
                    type="button"
                    onClick={() => onChangeConfig({ ...config, mode: opt.mode })}
                    className={`p-3 rounded-xl text-left border transition-all cursor-pointer relative ${
                      active
                        ? 'bg-[var(--accent-soft)] border-[var(--border-strong)] shadow-sm'
                        : 'bg-[var(--bg-elevated)] hover:bg-[var(--bg-hover)] border-[var(--border)]'
                    }`}
                  >
                    <div className="flex items-center justify-between mb-1">
                      <Icon
                        className={`w-4 h-4 ${
                          opt.mode === 'cosmic'
                            ? 'text-[var(--gold)]'
                            : active
                              ? 'text-[var(--accent-text)]'
                              : 'text-[var(--text-muted)]'
                        }`}
                      />
                      {active && (
                        <span className="w-4 h-4 rounded-full bg-[var(--accent)] text-white flex items-center justify-center">
                          <Check className="w-2.5 h-2.5" />
                        </span>
                      )}
                    </div>
                    <div className="text-[12.5px] font-semibold text-[var(--text-primary)]">
                      {opt.title}
                    </div>
                    <div className="text-[11px] text-[var(--text-muted)] mt-0.5 leading-snug">
                      {opt.desc}
                    </div>
                  </button>
                );
              })}
            </div>
          </section>

          {/* 2. Wallpaper Studio */}
          <section className="space-y-3">
            <div className="flex items-center justify-between">
              <label className="text-[11.5px] font-semibold uppercase tracking-wider text-[var(--text-muted)]">
                Hình nền tùy chỉnh
              </label>
              {activeCustomPreview && (
                <button
                  type="button"
                  onClick={() => void onClearCustomWallpaper()}
                  className="inline-flex items-center gap-1 text-[11.5px] text-[var(--danger-text)] hover:underline cursor-pointer"
                >
                  <Trash2 className="w-3 h-3" /> Xóa ảnh riêng
                </button>
              )}
            </div>

            {/* Drag & drop upload zone */}
            <div
              onDragOver={(e) => {
                e.preventDefault();
                setDragOver(true);
              }}
              onDragLeave={() => setDragOver(false)}
              onDrop={(e) => {
                e.preventDefault();
                setDragOver(false);
                void handleFilePicked(e.dataTransfer.files?.[0]);
              }}
              className={`rounded-xl border border-dashed p-3.5 transition-colors flex flex-wrap items-center justify-between gap-3 ${
                dragOver
                  ? 'border-[var(--gold)] bg-[var(--gold-soft)]'
                  : 'border-[var(--border-strong)] bg-[var(--bg-elevated)]'
              }`}
            >
              <div className="flex items-center gap-3 min-w-0">
                {activeCustomPreview ? (
                  <div
                    className="w-16 h-11 rounded-lg border border-[var(--border-strong)] bg-cover bg-center shrink-0"
                    style={{ backgroundImage: toSafeCssUrl(activeCustomPreview) }}
                  />
                ) : (
                  <div className="w-11 h-11 rounded-lg bg-[var(--bg-surface)] border border-[var(--border)] flex items-center justify-center shrink-0">
                    <ImageIcon className="w-5 h-5 text-[var(--accent-text)]" />
                  </div>
                )}
                <div className="min-w-0">
                  <div className="text-[12.5px] font-medium text-[var(--text-primary)] truncate">
                    {config.hasCustomImage && customWallpaperDataUrl
                      ? 'Đang dùng ảnh nền từ máy tính'
                      : config.customWallpaperUrl
                        ? 'Đang dùng ảnh nền từ đường dẫn URL'
                        : 'Kéo thả ảnh vào đây hoặc chọn từ máy tính'}
                  </div>
                  <div className="text-[11px] text-[var(--text-muted)]">
                    Hỗ trợ PNG, JPG, WebP (tự tối ưu độ phân giải tối đa 2K)
                  </div>
                </div>
              </div>

              <div className="flex items-center gap-2 shrink-0">
                <input
                  ref={fileInputRef}
                  type="file"
                  accept="image/*"
                  className="hidden"
                  onChange={(e) => void handleFilePicked(e.target.files?.[0])}
                />
                <button
                  type="button"
                  disabled={uploading}
                  onClick={() => fileInputRef.current?.click()}
                  className="h-8 px-3 rounded-lg text-[12px] font-semibold cosmic-btn-accent bg-[var(--accent)] hover:bg-[var(--accent-hover)] text-white inline-flex items-center gap-1.5 cursor-pointer disabled:opacity-50"
                >
                  {uploading ? (
                    <Loader2 className="w-3.5 h-3.5 animate-spin" />
                  ) : (
                    <Upload className="w-3.5 h-3.5" />
                  )}
                  Chọn ảnh từ máy tính
                </button>
              </div>
            </div>

            {/* URL Input */}
            <form onSubmit={(e) => void handleApplyUrl(e)} className="space-y-1.5">
              <div className="flex items-center gap-2">
                <div className="relative flex-1">
                  <Link2 className="w-3.5 h-3.5 text-[var(--text-muted)] absolute left-3 top-1/2 -translate-y-1/2" />
                  <input
                    type="url"
                    value={urlInput}
                    onChange={(e) => {
                      setUrlInput(e.target.value);
                      setUrlError(null);
                    }}
                    placeholder="Hoặc dán đường dẫn ảnh (URL: https://...)"
                    className="w-full h-8.5 pl-8.5 pr-3 rounded-lg bg-[var(--bg-input)] border border-[var(--border)] focus:border-[var(--accent)] text-[12px] text-[var(--text-primary)] outline-none"
                  />
                </div>
                <button
                  type="submit"
                  disabled={!urlInput.trim() || checkingUrl}
                  className="h-8.5 px-3 rounded-lg text-[12px] font-medium bg-[var(--bg-elevated)] hover:bg-[var(--bg-hover)] text-[var(--text-primary)] border border-[var(--border)] cursor-pointer disabled:opacity-45 shrink-0 inline-flex items-center gap-1.5"
                >
                  {checkingUrl && <Loader2 className="w-3 h-3 animate-spin" />}
                  Áp dụng URL
                </button>
              </div>
              {urlError && (
                <div className="text-[11.5px] text-[var(--danger-text)]">{urlError}</div>
              )}
            </form>

            {/* Built-in Presets */}
            <div className="space-y-1.5">
              <div className="text-[11.5px] font-medium text-[var(--text-secondary)]">
                Hoặc chọn mẫu nền vũ trụ có sẵn (hoạt động ngoại tuyến)
              </div>
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-2">
                {WALLPAPER_PRESETS.map((preset) => {
                  const isPresetActive =
                    config.mode === 'cosmic' &&
                    !config.hasCustomImage &&
                    !config.customWallpaperUrl &&
                    config.presetId === preset.id;
                  return (
                    <button
                      key={preset.id}
                      type="button"
                      onClick={() =>
                        onChangeConfig({
                          ...config,
                          mode: 'cosmic',
                          presetId: preset.id,
                          hasCustomImage: false,
                          customWallpaperUrl: '',
                        })
                      }
                      className={`group rounded-xl overflow-hidden border text-left transition-all cursor-pointer ${
                        isPresetActive
                          ? 'border-[var(--gold)] ring-1 ring-[var(--gold)]/60 bg-[var(--accent-soft)]'
                          : 'border-[var(--border)] hover:border-[var(--border-strong)] bg-[var(--bg-elevated)]'
                      }`}
                    >
                      <div
                        className="h-14 w-full relative"
                        style={{ background: preset.previewCss }}
                      >
                        {isPresetActive && (
                          <span className="absolute top-1.5 right-1.5 w-4 h-4 rounded-full bg-amber-400 text-slate-950 flex items-center justify-center shadow">
                            <Check className="w-2.5 h-2.5 stroke-[3]" />
                          </span>
                        )}
                      </div>
                      <div className="p-2">
                        <div className="text-[11.5px] font-semibold text-[var(--text-primary)] truncate">
                          {preset.name}
                        </div>
                        <div className="text-[10px] text-[var(--text-muted)] truncate">
                          {preset.subtitle}
                        </div>
                      </div>
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Wallpaper Position */}
            <div className="flex flex-wrap items-center justify-between gap-2 pt-1">
              <span className="text-[12px] text-[var(--text-secondary)]">
                Vị trí căn chỉnh ảnh nền
              </span>
              <div className="inline-flex p-0.5 rounded-lg bg-[var(--bg-elevated)] border border-[var(--border)]">
                {POSITION_OPTIONS.map((pos) => (
                  <button
                    key={pos.value}
                    type="button"
                    onClick={() =>
                      onChangeConfig({ ...config, wallpaperPosition: pos.value })
                    }
                    className={`px-2.5 h-6.5 rounded-md text-[11px] font-medium transition-colors cursor-pointer ${
                      config.wallpaperPosition === pos.value
                        ? 'bg-[var(--accent)] text-white'
                        : 'text-[var(--text-secondary)] hover:text-[var(--text-primary)]'
                    }`}
                  >
                    {pos.label}
                  </button>
                ))}
              </div>
            </div>
          </section>

          {/* 3. Glassmorphism & Gold-Cyan Border Controls */}
          <section className="p-3.5 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border)] space-y-3.5">
            <div className="flex items-center gap-2 text-[12px] font-semibold text-[var(--text-primary)]">
              <SlidersHorizontal className="w-3.5 h-3.5 text-[var(--accent-text)]" />
              Tinh chỉnh Kính mờ &amp; Viền phát sáng
            </div>

            <div className="space-y-1">
              <div className="flex items-center justify-between text-[11.5px]">
                <span className="text-[var(--text-secondary)]">Độ tối lớp phủ nền</span>
                <span className="font-mono text-[var(--accent-text)]">
                  {Math.round(config.overlayOpacity * 100)}%
                </span>
              </div>
              <input
                type="range"
                min={10}
                max={85}
                value={Math.round(config.overlayOpacity * 100)}
                onChange={(e) =>
                  onChangeConfig({
                    ...config,
                    mode: 'cosmic',
                    overlayOpacity: Number(e.target.value) / 100,
                  })
                }
                className="w-full accent-sky-400 cursor-pointer"
              />
            </div>

            <div className="space-y-1">
              <div className="flex items-center justify-between text-[11.5px]">
                <span className="text-[var(--text-secondary)]">Độ đục kính (Surface)</span>
                <span className="font-mono text-[var(--accent-text)]">
                  {Math.round(config.glassOpacity * 100)}%
                </span>
              </div>
              <input
                type="range"
                min={35}
                max={92}
                value={Math.round(config.glassOpacity * 100)}
                onChange={(e) =>
                  onChangeConfig({
                    ...config,
                    mode: 'cosmic',
                    glassOpacity: Number(e.target.value) / 100,
                  })
                }
                className="w-full accent-sky-400 cursor-pointer"
              />
            </div>

            <div className="space-y-1">
              <div className="flex items-center justify-between text-[11.5px]">
                <span className="text-[var(--text-secondary)]">Độ mờ kính (Blur)</span>
                <span className="font-mono text-[var(--accent-text)]">{config.glassBlur}px</span>
              </div>
              <input
                type="range"
                min={0}
                max={20}
                value={config.glassBlur}
                onChange={(e) =>
                  onChangeConfig({
                    ...config,
                    mode: 'cosmic',
                    glassBlur: Number(e.target.value),
                  })
                }
                className="w-full accent-amber-400 cursor-pointer"
              />
            </div>

            <div className="flex items-center justify-between pt-1 border-t border-[var(--border)]">
              <div>
                <div className="text-[12.5px] font-medium text-[var(--text-primary)]">
                  Viền phát sáng Vàng – Xanh
                </div>
                <div className="text-[11px] text-[var(--text-muted)]">
                  Tạo viền gradient ánh kim – lam cho khung chính &amp; mục đang chọn
                </div>
              </div>
              <button
                type="button"
                role="switch"
                aria-checked={config.goldCyanBorder}
                onClick={() =>
                  onChangeConfig({
                    ...config,
                    goldCyanBorder: !config.goldCyanBorder,
                  })
                }
                className={`w-10 h-5.5 rounded-full p-0.5 transition-colors cursor-pointer shrink-0 ${
                  config.goldCyanBorder ? 'bg-gradient-to-r from-amber-400 to-sky-400' : 'bg-slate-600'
                }`}
              >
                <span
                  className={`block w-4.5 h-4.5 rounded-full bg-white shadow transition-transform ${
                    config.goldCyanBorder ? 'translate-x-4.5' : 'translate-x-0'
                  }`}
                />
              </button>
            </div>
          </section>
        </div>

        {/* Footer */}
        <div className="px-5 py-3 border-t border-[var(--border)] bg-[var(--bg-elevated)] flex items-center justify-between shrink-0">
          <button
            type="button"
            onClick={() => void onResetDefaults()}
            className="h-8 px-3 rounded-lg text-[12px] font-medium text-[var(--text-secondary)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-hover)] inline-flex items-center gap-1.5 cursor-pointer"
          >
            <RotateCcw className="w-3.5 h-3.5" />
            Khôi phục mặc định
          </button>

          <button
            type="button"
            onClick={onClose}
            className="h-8 px-4 rounded-lg text-[12px] font-semibold bg-[var(--accent)] hover:bg-[var(--accent-hover)] text-white cursor-pointer"
          >
            Đóng
          </button>
        </div>
      </div>
    </div>
  );
};
