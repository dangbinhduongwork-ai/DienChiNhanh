import React from 'react';
import { ChevronLeft, ChevronRight, Calendar } from 'lucide-react';

interface PeriodPickerProps {
  year: number;
  month: number;
  onChange: (year: number, month: number) => void;
  disabled?: boolean;
}

const MONTHS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
const YEARS = [2024, 2025, 2026, 2027, 2028, 2029];

export const PeriodPicker: React.FC<PeriodPickerProps> = ({
  year,
  month,
  onChange,
  disabled = false,
}) => {
  const stepMonth = (delta: number) => {
    let nextMonth = month + delta;
    let nextYear = year;
    if (nextMonth < 1) {
      nextMonth = 12;
      nextYear -= 1;
    } else if (nextMonth > 12) {
      nextMonth = 1;
      nextYear += 1;
    }
    if (nextYear < YEARS[0] || nextYear > YEARS[YEARS.length - 1]) return;
    onChange(nextYear, nextMonth);
  };

  return (
    <div className="inline-flex items-center h-8 rounded-lg bg-[var(--bg-surface)] border border-[var(--border)] overflow-hidden">
      <button
        type="button"
        disabled={disabled}
        onClick={() => stepMonth(-1)}
        title="Kỳ trước"
        className="w-7 h-full flex items-center justify-center text-[var(--text-secondary)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-hover)] border-r border-[var(--border)] disabled:opacity-40 transition-colors cursor-pointer"
      >
        <ChevronLeft className="w-3.5 h-3.5" />
      </button>

      <div className="flex items-center gap-1 px-2">
        <Calendar className="w-3.5 h-3.5 text-[var(--accent-text)] mr-0.5" />
        <select
          disabled={disabled}
          value={month}
          onChange={(e) => onChange(year, Number(e.target.value))}
          aria-label="Chọn tháng"
          className="bg-transparent text-[12.5px] font-medium text-[var(--text-primary)] outline-none cursor-pointer tabular-nums"
        >
          {MONTHS.map((m) => (
            <option key={m} value={m} className="bg-[var(--bg-surface)] text-[var(--text-primary)]">
              Tháng {String(m).padStart(2, '0')}
            </option>
          ))}
        </select>
        <span className="text-[var(--text-muted)]">/</span>
        <select
          disabled={disabled}
          value={year}
          onChange={(e) => onChange(Number(e.target.value), month)}
          aria-label="Chọn năm"
          className="bg-transparent text-[12.5px] font-medium text-[var(--text-primary)] outline-none cursor-pointer tabular-nums"
        >
          {YEARS.map((y) => (
            <option key={y} value={y} className="bg-[var(--bg-surface)] text-[var(--text-primary)]">
              {y}
            </option>
          ))}
        </select>
      </div>

      <button
        type="button"
        disabled={disabled}
        onClick={() => stepMonth(1)}
        title="Kỳ sau"
        className="w-7 h-full flex items-center justify-center text-[var(--text-secondary)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-hover)] border-l border-[var(--border)] disabled:opacity-40 transition-colors cursor-pointer"
      >
        <ChevronRight className="w-3.5 h-3.5" />
      </button>
    </div>
  );
};
