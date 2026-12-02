import React, { useEffect } from 'react';
import { AlertTriangle, CheckCircle2, Loader2, X } from 'lucide-react';

interface ConfirmModalProps {
  open: boolean;
  title: string;
  message: string;
  confirmLabel?: string;
  cancelLabel?: string;
  variant?: 'primary' | 'danger';
  busy?: boolean;
  onConfirm: () => void;
  onCancel: () => void;
}

export const ConfirmModal: React.FC<ConfirmModalProps> = ({
  open,
  title,
  message,
  confirmLabel = 'Xác nhận',
  cancelLabel = 'Hủy',
  variant = 'primary',
  busy = false,
  onConfirm,
  onCancel,
}) => {
  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape' && !busy) onCancel();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, busy, onCancel]);

  if (!open) return null;

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-[2px] p-4"
      onMouseDown={(e) => {
        if (e.target === e.currentTarget && !busy) onCancel();
      }}
    >
      <div className="animate-modal-in w-full max-w-[440px] rounded-xl bg-[var(--bg-surface)] border border-[var(--border-strong)] shadow-[var(--shadow-modal)] overflow-hidden">
        <div className="flex items-start gap-3 p-5 pb-4">
          <div
            className={`w-9 h-9 rounded-lg flex items-center justify-center shrink-0 ${
              variant === 'danger'
                ? 'bg-[var(--danger-soft)] text-[var(--danger-text)]'
                : 'bg-[var(--accent-soft)] text-[var(--accent-text)]'
            }`}
          >
            {variant === 'danger' ? (
              <AlertTriangle className="w-4.5 h-4.5" />
            ) : (
              <CheckCircle2 className="w-4.5 h-4.5" />
            )}
          </div>
          <div className="flex-1 min-w-0">
            <h3 className="text-[14.5px] font-semibold text-[var(--text-primary)]">
              {title}
            </h3>
            <p className="mt-1.5 text-[13px] text-[var(--text-secondary)] whitespace-pre-line leading-relaxed">
              {message}
            </p>
          </div>
          <button
            type="button"
            disabled={busy}
            onClick={onCancel}
            className="w-7 h-7 rounded-md flex items-center justify-center text-[var(--text-muted)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-hover)] disabled:opacity-40 cursor-pointer"
          >
            <X className="w-4 h-4" />
          </button>
        </div>

        <div className="flex items-center justify-end gap-2 px-5 py-3.5 bg-[var(--bg-elevated)] border-t border-[var(--border)]">
          <button
            type="button"
            disabled={busy}
            onClick={onCancel}
            className="px-3.5 h-8 rounded-lg text-[12.5px] font-medium text-[var(--text-secondary)] hover:text-[var(--text-primary)] bg-[var(--bg-surface)] hover:bg-[var(--bg-hover)] border border-[var(--border)] disabled:opacity-40 transition-colors cursor-pointer"
          >
            {cancelLabel}
          </button>
          <button
            type="button"
            disabled={busy}
            onClick={onConfirm}
            className={`px-4 h-8 rounded-lg text-[12.5px] font-semibold text-white flex items-center gap-1.5 disabled:opacity-50 transition-colors cursor-pointer ${
              variant === 'danger'
                ? 'bg-[var(--danger)] hover:opacity-90'
                : 'bg-[var(--accent)] hover:bg-[var(--accent-hover)]'
            }`}
          >
            {busy && <Loader2 className="w-3.5 h-3.5 animate-spin" />}
            {confirmLabel}
          </button>
        </div>
      </div>
    </div>
  );
};
