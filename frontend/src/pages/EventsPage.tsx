import React, { useCallback, useEffect, useState } from 'react';
import { Calendar, Globe, MapPin, Search, Users } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { bookingsApi, eventsApi } from '../api/client';
import { StatusBadge } from '../components/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { EVENT_CATEGORIES, type EventCategory, type EventItem } from '../types';

export const EventsPage: React.FC = () => {
  const { user } = useAuth();
  const navigate = useNavigate();

  const [events, setEvents] = useState<EventItem[]>([]);
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState<EventCategory | ''>('');
  const [upcomingOnly, setUpcomingOnly] = useState(true);
  const [loading, setLoading] = useState(true);
  const [bookingIdInFlight, setBookingIdInFlight] = useState<number | null>(null);
  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(null);
  const [selectedEvent, setSelectedEvent] = useState<EventItem | null>(null);

  const loadEvents = useCallback(async () => {
    setLoading(true);
    try {
      const data = await eventsApi.getAll({
        search: search || undefined,
        category: category || undefined,
        upcomingOnly
      });
      setEvents(data.filter((e) => e.status === 'Published'));
    } catch (err) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Failed to load events' });
    } finally {
      setLoading(false);
    }
  }, [search, category, upcomingOnly]);

  useEffect(() => {
    void loadEvents();
  }, [loadEvents]);

  const handleBook = async (ev: EventItem) => {
    if (!user) {
      navigate('/login');
      return;
    }

    setBookingIdInFlight(ev.id);
    setFeedback(null);
    try {
      const booking = await bookingsApi.create(ev.id);
      const statusText =
        booking.status === 'Waitlisted'
          ? `Event is full — added to waitlist at position #${booking.waitlistPosition}.`
          : `Seat confirmed for "${ev.title}"!`;
      setFeedback({ type: 'success', text: statusText });
      setSelectedEvent(null);
      await loadEvents();
    } catch (err) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Booking failed' });
    } finally {
      setBookingIdInFlight(null);
    }
  };

  return (
    <div className="space-y-6">
      <div className="rounded-2xl bg-gradient-to-r from-brand-700 via-brand-600 to-indigo-500 p-6 text-white shadow-sm sm:p-8">
        <h1 className="text-2xl font-bold sm:text-3xl">Explore XYZ Events</h1>
        <p className="mt-2 max-w-2xl text-sm text-indigo-100">
          Discover upcoming conferences, technical workshops, training sessions, webinars, and hackathons across XYZ Events Pvt Ltd.
        </p>
      </div>

      <div className="flex flex-wrap items-center gap-3 rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
        <div className="relative min-w-[220px] flex-1">
          <Search className="absolute left-3 top-2.5 h-4 w-4 text-slate-400" />
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search by title, description, or venue..."
            className="w-full rounded-lg border border-slate-300 py-2 pl-9 pr-3 text-sm focus:border-brand-500 focus:outline-none"
          />
        </div>

        <select
          value={category}
          onChange={(e) => setCategory(e.target.value as EventCategory | '')}
          className="rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-brand-500 focus:outline-none"
        >
          <option value="">All Categories</option>
          {EVENT_CATEGORIES.map((cat) => (
            <option key={cat} value={cat}>
              {cat}
            </option>
          ))}
        </select>

        <label className="flex items-center gap-2 text-sm text-slate-700">
          <input
            type="checkbox"
            checked={upcomingOnly}
            onChange={(e) => setUpcomingOnly(e.target.checked)}
            className="h-4 w-4 rounded border-slate-300 text-brand-600"
          />
          Upcoming only
        </label>
      </div>

      {feedback && (
        <div
          className={`rounded-xl border px-4 py-3 text-sm ${
            feedback.type === 'success'
              ? 'border-emerald-200 bg-emerald-50 text-emerald-800'
              : 'border-rose-200 bg-rose-50 text-rose-700'
          }`}
        >
          {feedback.text}
        </div>
      )}

      {loading ? (
        <div className="py-12 text-center text-sm text-slate-500">Loading events...</div>
      ) : events.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white p-12 text-center text-sm text-slate-500">
          No published events match your filter criteria.
        </div>
      ) : (
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {events.map((ev) => {
            const isFull = ev.availableSeats <= 0;
            return (
              <div
                key={ev.id}
                className="flex flex-col justify-between rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:shadow-md"
              >
                <div>
                  <div className="flex items-center justify-between gap-2">
                    <span className="rounded-md bg-indigo-50 px-2.5 py-0.5 text-xs font-semibold text-indigo-700">
                      {ev.category}
                    </span>
                    <StatusBadge status={ev.status} />
                  </div>

                  <h2 className="mt-3 text-lg font-semibold text-slate-900">{ev.title}</h2>
                  <p className="mt-1.5 line-clamp-2 text-sm text-slate-600">{ev.description}</p>

                  <div className="mt-4 space-y-1.5 text-xs text-slate-600">
                    <div className="flex items-center gap-2">
                      <Calendar className="h-4 w-4 text-slate-400" />
                      <span>{new Date(ev.startDateTime).toLocaleString()}</span>
                    </div>
                    <div className="flex items-center gap-2">
                      {ev.isOnline ? (
                        <Globe className="h-4 w-4 text-slate-400" />
                      ) : (
                        <MapPin className="h-4 w-4 text-slate-400" />
                      )}
                      <span>{ev.isOnline ? `Online • ${ev.venue}` : ev.venue}</span>
                    </div>
                    <div className="flex items-center gap-2">
                      <Users className="h-4 w-4 text-slate-400" />
                      <span>
                        {ev.confirmedCount}/{ev.capacity} seats filled
                        {isFull
                          ? ` • Waitlist: ${ev.waitlistCount}`
                          : ` • ${ev.availableSeats} left`}
                      </span>
                    </div>
                  </div>
                </div>

                <div className="mt-5 flex items-center gap-2 pt-3 border-t border-slate-100">
                  <button
                    type="button"
                    onClick={() => setSelectedEvent(ev)}
                    className="flex-1 rounded-lg border border-slate-200 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                  >
                    Details
                  </button>
                  <button
                    type="button"
                    disabled={bookingIdInFlight === ev.id}
                    onClick={() => void handleBook(ev)}
                    className={`flex-1 rounded-lg px-3 py-2 text-xs font-semibold text-white disabled:opacity-60 ${
                      isFull ? 'bg-amber-600 hover:bg-amber-700' : 'bg-brand-600 hover:bg-brand-700'
                    }`}
                  >
                    {bookingIdInFlight === ev.id
                      ? 'Booking...'
                      : isFull
                        ? 'Join Waitlist'
                        : 'Book Seat'}
                  </button>
                </div>
              </div>
            );
          })}
        </div>
      )}

      {selectedEvent && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4">
          <div className="w-full max-w-lg rounded-2xl bg-white p-6 shadow-xl">
            <div className="flex items-start justify-between gap-4">
              <div>
                <span className="rounded bg-indigo-50 px-2 py-0.5 text-xs font-semibold text-indigo-700">
                  {selectedEvent.category}
                </span>
                <h2 className="mt-2 text-xl font-bold text-slate-900">{selectedEvent.title}</h2>
                <p className="text-xs text-slate-500">Organised by {selectedEvent.organiserName || 'XYZ Events'}</p>
              </div>
              <button
                type="button"
                onClick={() => setSelectedEvent(null)}
                className="rounded-lg px-2 py-1 text-sm text-slate-500 hover:bg-slate-100"
              >
                ✕
              </button>
            </div>

            <p className="mt-4 whitespace-pre-line text-sm text-slate-700">{selectedEvent.description}</p>

            <dl className="mt-4 grid grid-cols-2 gap-3 rounded-xl bg-slate-50 p-4 text-xs">
              <div>
                <dt className="text-slate-500">Starts</dt>
                <dd className="font-medium text-slate-900">
                  {new Date(selectedEvent.startDateTime).toLocaleString()}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Ends</dt>
                <dd className="font-medium text-slate-900">
                  {new Date(selectedEvent.endDateTime).toLocaleString()}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Venue</dt>
                <dd className="font-medium text-slate-900">{selectedEvent.venue}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Capacity</dt>
                <dd className="font-medium text-slate-900">
                  {selectedEvent.confirmedCount}/{selectedEvent.capacity} (Waitlist: {selectedEvent.waitlistCount})
                </dd>
              </div>
            </dl>

            <div className="mt-6 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setSelectedEvent(null)}
                className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
              >
                Close
              </button>
              <button
                type="button"
                disabled={bookingIdInFlight === selectedEvent.id}
                onClick={() => void handleBook(selectedEvent)}
                className="rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700 disabled:opacity-60"
              >
                {selectedEvent.availableSeats <= 0 ? 'Join Waitlist' : 'Confirm Booking'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
