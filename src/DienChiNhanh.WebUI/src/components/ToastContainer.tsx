import React from 'react';
import { CheckCircle2, AlertCircle, Info, X } from 'lucide-react';
import { ToastItem } from '../lib/types';

interface ToastContainerProps {
  toasts: ToastItem[];
  onDismiss: (id: string) => void;
}

export const ToastContainer: React.FC<ToastContainerProps> = ({
  toasts,
  onDismiss,
}) => {
  if (toasts.length === 0) return null;

  return (
    <div className="fixed bottom-4 right-4 z-50 flex flex-col gap-2 w-[360px] max-w-[calc(100vw-2rem)] pointer-events-none">
      {toasts.map((t) => {
        const isError = t.kind === 'error';
        const isSuccess = t.kind === 'success';
        return (
          <div
            key={t.id}
            className="animate-fade-in pointer-events-auto flex items-start gap-2.5 p-3 rounded-xl bg-[var(--bg-surface)] border border-[var(--border-strong)] shadow-[var(--shadow-modal)]"
          >
            {isSuccess && (
              <CheckCircle2 className="w-4 h-4 text-[var(--success-text)] shrink-0 mt-0.5" />
            )}
            {isError && (
              <AlertCircle className="w-4 h-4 text-[var(--danger-text)] shrink-0 mt-0.5" />
            )}
            {!isSuccess && !isError && (
              <Info className="w-4 h-4 text-[var(--accent-text)] shrink-0 mt-0.5" />
            )}
            <div className="flex-1 min-w-0">
              {t.title && (
                <div className="text-[12.5px] font-semibold text-[var(--text-primary)]">
                  {t.title}
                </div>
              )}
              <div className="text-[12.5px] text-[var(--text-secondary)] break-words">
                {t.message}
              </div>
            </div>
            <button
              type="button"
              onClick={() => onDismiss(t.id)}
              className="w-6 h-6 rounded flex items-center justify-center text-[var(--text-muted)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-hover)] cursor-pointer"
            >
              <X className="w-3.5 h-3.5" />
            </button>
          </div>
        );
      })}
    </div>
  );
};
