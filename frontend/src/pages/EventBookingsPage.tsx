import React, { useCallback, useEffect, useState } from 'react';
import { ArrowLeft, CheckCircle2 } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { bookingsApi, eventsApi } from '../api/client';
import { StatusBadge } from '../components/StatusBadge';
import type { BookingItem, EventItem } from '../types';

export const EventBookingsPage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const eventId = Number(id);

  const [eventInfo, setEventInfo] = useState<EventItem | null>(null);
  const [bookings, setBookings] = useState<BookingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const [ev, list] = await Promise.all([
        eventsApi.getById(eventId),
        bookingsApi.getEventBookings(eventId)
      ]);
      setEventInfo(ev);
      setBookings(list);
    } catch (err) {
      setMessage({ type: 'error', text: err instanceof Error ? err.message : 'Failed to load bookings' });
    } finally {
      setLoading(false);
    }
  }, [eventId]);

  useEffect(() => {
    if (!Number.isNaN(eventId)) {
      void loadData();
    }
  }, [eventId, loadData]);

  const handleAttend = async (bookingId: number) => {
    setMessage(null);
    try {
      await bookingsApi.markAttended(bookingId);
      setMessage({ type: 'success', text: 'Participant checked in as Attended.' });
      await loadData();
    } catch (err) {
      setMessage({ type: 'error', text: err instanceof Error ? err.message : 'Check-in failed' });
    }
  };

  const handleCancel = async (bookingId: number) => {
    setMessage(null);
    try {
      await bookingsApi.cancel(bookingId);
      setMessage({ type: 'success', text: 'Booking cancelled and waitlist updated.' });
      await loadData();
    } catch (err) {
      setMessage({ type: 'error', text: err instanceof Error ? err.message : 'Cancel failed' });
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <Link
            to="/manage-events"
            className="inline-flex items-center gap-1 text-xs font-medium text-brand-600 hover:text-brand-700"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            Back to Manage Events
          </Link>
          <h1 className="mt-1 text-2xl font-bold text-slate-900">
            {eventInfo ? `Bookings: ${eventInfo.title}` : 'Event Bookings'}
          </h1>
          {eventInfo && (
            <p className="text-sm text-slate-500">
              Capacity: {eventInfo.confirmedCount}/{eventInfo.capacity} confirmed • {eventInfo.waitlistCount} waitlisted
            </p>
          )}
        </div>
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
        <div className="py-12 text-center text-sm text-slate-500">Loading bookings...</div>
      ) : bookings.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white p-12 text-center text-sm text-slate-500">
          No registrations yet for this event.
        </div>
      ) : (
        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
          <table className="min-w-full divide-y divide-slate-200 text-sm">
            <thead className="bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3">Participant</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3">Booked At</th>
                <th className="px-4 py-3 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {bookings.map((b) => (
                <tr key={b.id} className="hover:bg-slate-50">
                  <td className="px-4 py-3">
                    <div className="font-medium text-slate-900">{b.participantName}</div>
                    <div className="text-xs text-slate-500">{b.participantEmail}</div>
                  </td>
                  <td className="px-4 py-3">
                    <StatusBadge
                      status={b.status}
                      suffix={b.waitlistPosition ? `(#${b.waitlistPosition})` : undefined}
                    />
                  </td>
                  <td className="px-4 py-3 text-xs text-slate-600">
                    {new Date(b.bookedAt).toLocaleString()}
                  </td>
                  <td className="px-4 py-3 text-right">
                    <div className="flex justify-end gap-2">
                      {b.status === 'Confirmed' && (
                        <button
                          type="button"
                          onClick={() => void handleAttend(b.id)}
                          className="inline-flex items-center gap-1 rounded-md bg-sky-600 px-2.5 py-1 text-xs font-medium text-white hover:bg-sky-700"
                        >
                          <CheckCircle2 className="h-3.5 w-3.5" />
                          Check In
                        </button>
                      )}
                      {(b.status === 'Confirmed' || b.status === 'Waitlisted') && (
                        <button
                          type="button"
                          onClick={() => void handleCancel(b.id)}
                          className="rounded-md border border-rose-200 px-2.5 py-1 text-xs font-medium text-rose-700 hover:bg-rose-50"
                        >
                          Cancel
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
