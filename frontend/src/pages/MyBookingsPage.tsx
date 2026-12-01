import React, { useCallback, useEffect, useState } from 'react';
import { bookingsApi } from '../api/client';
import { StatusBadge } from '../components/StatusBadge';
import type { BookingItem } from '../types';

export const MyBookingsPage: React.FC = () => {
  const [bookings, setBookings] = useState<BookingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const loadBookings = useCallback(async () => {
    setLoading(true);
    try {
      const data = await bookingsApi.getMyBookings();
      setBookings(data);
    } catch (err) {
      setMessage({ type: 'error', text: err instanceof Error ? err.message : 'Failed to load bookings' });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadBookings();
  }, [loadBookings]);

  const handleCancel = async (booking: BookingItem) => {
    setMessage(null);
    try {
      await bookingsApi.cancel(booking.id);
      setMessage({
        type: 'success',
        text: `Cancelled booking for "${booking.eventTitle}". Waitlist (if any) has been updated automatically.`
      });
      await loadBookings();
    } catch (err) {
      setMessage({ type: 'error', text: err instanceof Error ? err.message : 'Cancellation failed' });
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">My Bookings</h1>
        <p className="text-sm text-slate-500">Track confirmed seats, waitlist positions, attendance, and cancellations.</p>
      </div>

      {message && (
        <div
          className={`rounded-xl border px-4 py-3 text-sm ${
            message.type === 'success'
              ? 'border-emerald-200 bg-emerald-50 text-emerald-800'
              : 'border-rose-200 bg-rose-50 text-rose-700'
          }`}
        >
          {message.text}
        </div>
      )}

      {loading ? (
        <div className="py-12 text-center text-sm text-slate-500">Loading your bookings...</div>
      ) : bookings.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white p-12 text-center text-sm text-slate-500">
          You have not registered for any events yet.
        </div>
      ) : (
        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <table className="min-w-full divide-y divide-slate-200 text-sm">
            <thead className="bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3">Event</th>
                <th className="px-4 py-3">Schedule & Venue</th>
                <th className="px-4 py-3">Booking Status</th>
                <th className="px-4 py-3">Booked On</th>
                <th className="px-4 py-3 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {bookings.map((b) => {
                const canCancel = b.status === 'Confirmed' || b.status === 'Waitlisted';
                return (
                  <tr key={b.id} className="hover:bg-slate-50">
                    <td className="px-4 py-3 font-medium text-slate-900">{b.eventTitle}</td>
                    <td className="px-4 py-3 text-slate-600">
                      <div>{new Date(b.eventStartDateTime).toLocaleString()}</div>
                      <div className="text-xs text-slate-400">{b.eventVenue}</div>
                    </td>
                    <td className="px-4 py-3">
                      <StatusBadge
                        status={b.status}
                        suffix={b.waitlistPosition ? `(#${b.waitlistPosition})` : undefined}
                      />
                    </td>
                    <td className="px-4 py-3 text-slate-600">{new Date(b.bookedAt).toLocaleDateString()}</td>
                    <td className="px-4 py-3 text-right">
                      {canCancel ? (
                        <button
                          type="button"
                          onClick={() => void handleCancel(b)}
                          className="rounded-lg border border-rose-200 px-3 py-1.5 text-xs font-semibold text-rose-700 hover:bg-rose-50"
                        >
                          Cancel
                        </button>
                      ) : (
                        <span className="text-xs text-slate-400">—</span>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
