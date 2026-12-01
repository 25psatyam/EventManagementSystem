import React from 'react';
import type { BookingStatus, EventStatus } from '../types';

const STATUS_STYLES: Record<string, string> = {
  Published: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
  Draft: 'bg-slate-100 text-slate-700 ring-slate-500/20',
  Cancelled: 'bg-rose-50 text-rose-700 ring-rose-600/20',
  Completed: 'bg-indigo-50 text-indigo-700 ring-indigo-600/20',
  Confirmed: 'bg-emerald-50 text-emerald-700 ring-emerald-600/20',
  Waitlisted: 'bg-amber-50 text-amber-700 ring-amber-600/20',
  Attended: 'bg-sky-50 text-sky-700 ring-sky-600/20'
};

export const StatusBadge: React.FC<{ status: EventStatus | BookingStatus; suffix?: string }> = ({
  status,
  suffix
}) => {
  const classes = STATUS_STYLES[status] ?? 'bg-slate-100 text-slate-700 ring-slate-500/20';
  return (
    <span
      className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset ${classes}`}
    >
      {status}
      {suffix ? ` ${suffix}` : ''}
    </span>
  );
};
