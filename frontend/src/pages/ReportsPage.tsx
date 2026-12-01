import React, { useEffect, useState } from 'react';
import { reportsApi } from '../api/client';
import { StatusBadge } from '../components/StatusBadge';
import type { DashboardReport, EventAttendanceReport } from '../types';

export const ReportsPage: React.FC = () => {
  const [dashboard, setDashboard] = useState<DashboardReport | null>(null);
  const [attendance, setAttendance] = useState<EventAttendanceReport[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    Promise.all([reportsApi.getDashboard(), reportsApi.getAllAttendance()])
      .then(([dash, att]) => {
        setDashboard(dash);
        setAttendance(att);
      })
      .catch((err) => setError(err instanceof Error ? err.message : 'Failed to load reports'))
      .finally(() => setLoading(false));
  }, []);

  if (loading) {
    return <div className="py-12 text-center text-sm text-slate-500">Loading analytics...</div>;
  }

  if (error) {
    return (
      <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-700">{error}</div>
    );
  }

  return (
    <div className="space-y-8">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">Dashboard & Attendance Reports</h1>
        <p className="text-sm text-slate-500">Live capacity utilization, category breakdown, and check-in attendance rates.</p>
      </div>

      {dashboard && (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <p className="text-xs font-medium uppercase text-slate-500">Total Events</p>
              <p className="mt-2 text-3xl font-bold text-slate-900">{dashboard.totalEvents}</p>
              <p className="mt-1 text-xs text-slate-500">
                {dashboard.publishedEvents} published • {dashboard.upcomingEventsCount} upcoming
              </p>
            </div>
            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <p className="text-xs font-medium uppercase text-slate-500">Confirmed + Attended</p>
              <p className="mt-2 text-3xl font-bold text-emerald-700">
                {dashboard.confirmedBookings + dashboard.attendedBookings}
              </p>
              <p className="mt-1 text-xs text-slate-500">
                {dashboard.attendedBookings} checked in • {dashboard.waitlistedBookings} waitlisted
              </p>
            </div>
            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <p className="text-xs font-medium uppercase text-slate-500">Capacity Utilization</p>
              <p className="mt-2 text-3xl font-bold text-brand-600">
                {dashboard.capacityUtilizationPercent}%
              </p>
              <p className="mt-1 text-xs text-slate-500">
                Across {dashboard.totalActiveCapacity} total active seats
              </p>
            </div>
            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <p className="text-xs font-medium uppercase text-slate-500">Cancellations</p>
              <p className="mt-2 text-3xl font-bold text-rose-600">{dashboard.cancelledBookings}</p>
              <p className="mt-1 text-xs text-slate-500">
                {dashboard.cancelledEvents} cancelled events
              </p>
            </div>
          </div>

          {dashboard.categoryBreakdown.length > 0 && (
            <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
              <h2 className="text-base font-semibold text-slate-900">Category Breakdown</h2>
              <div className="mt-3 grid gap-3 sm:grid-cols-3 lg:grid-cols-4">
                {dashboard.categoryBreakdown.map((item) => (
                  <div key={item.category} className="rounded-lg bg-slate-50 p-3 text-xs">
                    <div className="font-semibold text-slate-800">{item.category}</div>
                    <div className="mt-1 text-slate-600">
                      {item.eventCount} events • {item.confirmedBookings} confirmed seats
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}
        </>
      )}

      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
        <div className="border-b border-slate-200 px-5 py-4">
          <h2 className="text-base font-semibold text-slate-900">Event Attendance Summary</h2>
        </div>
        <table className="min-w-full divide-y divide-slate-200 text-sm">
          <thead className="bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
            <tr>
              <th className="px-4 py-3">Event</th>
              <th className="px-4 py-3">Status</th>
              <th className="px-4 py-3">Confirmed / Cap</th>
              <th className="px-4 py-3">Attended</th>
              <th className="px-4 py-3">Waitlist</th>
              <th className="px-4 py-3">Attendance Rate</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {attendance.map((row) => (
              <tr key={row.eventId} className="hover:bg-slate-50">
                <td className="px-4 py-3">
                  <div className="font-medium text-slate-900">{row.eventTitle}</div>
                  <div className="text-xs text-slate-500">{row.category}</div>
                </td>
                <td className="px-4 py-3">
                  <StatusBadge status={row.status} />
                </td>
                <td className="px-4 py-3 text-slate-700">
                  {row.confirmedCount} / {row.capacity}
                </td>
                <td className="px-4 py-3 text-slate-700">{row.attendedCount}</td>
                <td className="px-4 py-3 text-slate-700">{row.waitlistedCount}</td>
                <td className="px-4 py-3 font-semibold text-brand-700">{row.attendanceRatePercent}%</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
};
