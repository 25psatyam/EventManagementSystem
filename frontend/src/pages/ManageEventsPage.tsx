import React, { useCallback, useEffect, useState } from 'react';
import { BellRing, Plus, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { eventsApi, notificationsApi } from '../api/client';
import { StatusBadge } from '../components/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { EVENT_CATEGORIES, type EventCategory, type EventItem } from '../types';

function toInputDateTime(iso?: string): string {
  const date = iso ? new Date(iso) : new Date(Date.now() + 24 * 60 * 60 * 1000);
  const offset = date.getTimezoneOffset();
  const local = new Date(date.getTime() - offset * 60 * 1000);
  return local.toISOString().slice(0, 16);
}

export const ManageEventsPage: React.FC = () => {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('Admin');

  const [events, setEvents] = useState<EventItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [message, setMessage] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<EventItem | null>(null);

  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [category, setCategory] = useState<EventCategory>('Workshop');
  const [venue, setVenue] = useState('');
  const [isOnline, setIsOnline] = useState(false);
  const [meetingLink, setMeetingLink] = useState('');
  const [startDateTime, setStartDateTime] = useState(toInputDateTime());
  const [endDateTime, setEndDateTime] = useState(toInputDateTime(new Date(Date.now() + 26 * 3600 * 1000).toISOString()));
  const [capacity, setCapacity] = useState(50);
  const [publishImmediately, setPublishImmediately] = useState(true);

  const loadEvents = useCallback(async () => {
    setLoading(true);
    try {
      const data = await eventsApi.getAll({ myEventsOnly: !isAdmin });
      setEvents(data);
    } catch (err) {
      setMessage({ type: 'error', text: err instanceof Error ? err.message : 'Failed to load events' });
    } finally {
      setLoading(false);
    }
  }, [isAdmin]);

  useEffect(() => {
    void loadEvents();
  }, [loadEvents]);

  const openCreateModal = () => {
    setEditing(null);
    setTitle('');
    setDescription('');
    setCategory('Workshop');
    setVenue('');
    setIsOnline(false);
    setMeetingLink('');
    setStartDateTime(toInputDateTime());
    setEndDateTime(toInputDateTime(new Date(Date.now() + 26 * 3600 * 1000).toISOString()));
    setCapacity(50);
    setPublishImmediately(true);
    setModalOpen(true);
  };

  const openEditModal = (ev: EventItem) => {
    setEditing(ev);
    setTitle(ev.title);
    setDescription(ev.description);
    setCategory(ev.category);
    setVenue(ev.venue);
    setIsOnline(ev.isOnline);
    setMeetingLink(ev.meetingLink ?? '');
    setStartDateTime(toInputDateTime(ev.startDateTime));
    setEndDateTime(toInputDateTime(ev.endDateTime));
    setCapacity(ev.capacity);
    setModalOpen(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setMessage(null);
    try {
      const payload = {
        title,
        description,
        category,
        venue,
        isOnline,
        meetingLink: meetingLink || undefined,
        startDateTime: new Date(startDateTime).toISOString(),
        endDateTime: new Date(endDateTime).toISOString(),
        capacity: Number(capacity)
      };

      if (editing) {
        await eventsApi.update(editing.id, payload);
        setMessage({ type: 'success', text: `Updated "${title}".` });
      } else {
        await eventsApi.create({ ...payload, publishImmediately });
        setMessage({ type: 'success', text: `Created "${title}".` });
      }
      setModalOpen(false);
      await loadEvents();
    } catch (err) {
      setMessage({ type: 'error', text: err instanceof Error ? err.message : 'Save failed' });
    }
  };

  const runAction = async (fn: () => Promise<unknown>, successText: string) => {
    setMessage(null);
    try {
      await fn();
      setMessage({ type: 'success', text: successText });
      await loadEvents();
    } catch (err) {
      setMessage({ type: 'error', text: err instanceof Error ? err.message : 'Action failed' });
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Manage Events</h1>
          <p className="text-sm text-slate-500">
            Create, publish, update capacity, send reminders, or cancel events.
          </p>
        </div>
        <button
          type="button"
          onClick={openCreateModal}
          className="inline-flex items-center gap-2 rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700"
        >
          <Plus className="h-4 w-4" />
          New Event
        </button>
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
        <div className="py-12 text-center text-sm text-slate-500">Loading events...</div>
      ) : events.length === 0 ? (
        <div className="rounded-xl border border-dashed border-slate-300 bg-white p-12 text-center text-sm text-slate-500">
          No events found. Click &ldquo;New Event&rdquo; to create your first event.
        </div>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white shadow-sm">
          <table className="min-w-full divide-y divide-slate-200 text-sm">
            <thead className="bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-3">Title & Category</th>
                <th className="px-4 py-3">Start</th>
                <th className="px-4 py-3">Seats</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {events.map((ev) => (
                <tr key={ev.id} className="hover:bg-slate-50">
                  <td className="px-4 py-3">
                    <div className="font-semibold text-slate-900">{ev.title}</div>
                    <div className="text-xs text-slate-500">
                      {ev.category} • {ev.venue}
                    </div>
                  </td>
                  <td className="px-4 py-3 text-xs text-slate-600">
                    {new Date(ev.startDateTime).toLocaleString()}
                  </td>
                  <td className="px-4 py-3 text-xs text-slate-700">
                    {ev.confirmedCount}/{ev.capacity}
                    {ev.waitlistCount > 0 && (
                      <span className="ml-1 text-amber-700">(+{ev.waitlistCount} WL)</span>
                    )}
                  </td>
                  <td className="px-4 py-3">
                    <StatusBadge status={ev.status} />
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex flex-wrap justify-end gap-1.5">
                      <Link
                        to={`/manage-events/${ev.id}/bookings`}
                        className="inline-flex items-center gap-1 rounded-md border border-slate-200 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-100"
                      >
                        <Users className="h-3.5 w-3.5" />
                        Bookings
                      </Link>

                      {ev.status === 'Draft' && (
                        <button
                          type="button"
                          onClick={() => void runAction(() => eventsApi.publish(ev.id), `Published "${ev.title}".`)}
                          className="rounded-md bg-emerald-600 px-2.5 py-1 text-xs font-medium text-white hover:bg-emerald-700"
                        >
                          Publish
                        </button>
                      )}

                      {ev.status === 'Published' && (
                        <>
                          <button
                            type="button"
                            onClick={() =>
                              void runAction(async () => {
                                const res = await notificationsApi.sendReminders(ev.id);
                                return res;
                              }, `Reminders queued for "${ev.title}".`)
                            }
                            className="inline-flex items-center gap-1 rounded-md border border-indigo-200 px-2.5 py-1 text-xs font-medium text-indigo-700 hover:bg-indigo-50"
                          >
                            <BellRing className="h-3.5 w-3.5" />
                            Remind
                          </button>
                          <button
                            type="button"
                            onClick={() =>
                              void runAction(() => eventsApi.complete(ev.id), `Marked "${ev.title}" completed.`)
                            }
                            className="rounded-md border border-slate-200 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-100"
                          >
                            Complete
                          </button>
                        </>
                      )}

                      {(ev.status === 'Draft' || ev.status === 'Published') && (
                        <>
                          <button
                            type="button"
                            onClick={() => openEditModal(ev)}
                            className="rounded-md border border-slate-200 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-100"
                          >
                            Edit
                          </button>
                          <button
                            type="button"
                            onClick={() =>
                              void runAction(() => eventsApi.cancel(ev.id), `Cancelled "${ev.title}".`)
                            }
                            className="rounded-md border border-rose-200 px-2.5 py-1 text-xs font-medium text-rose-700 hover:bg-rose-50"
                          >
                            Cancel
                          </button>
                        </>
                      )}

                      <button
                        type="button"
                        onClick={() =>
                          void runAction(() => eventsApi.delete(ev.id), `Deleted "${ev.title}".`)
                        }
                        className="rounded-md px-2 py-1 text-xs font-medium text-slate-500 hover:bg-rose-50 hover:text-rose-700"
                      >
                        Delete
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {modalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4">
          <form
            onSubmit={handleSave}
            className="max-h-[90vh] w-full max-w-xl overflow-y-auto rounded-2xl bg-white p-6 shadow-xl"
          >
            <h2 className="text-xl font-bold text-slate-900">
              {editing ? `Edit Event: ${editing.title}` : 'Create New Event'}
            </h2>

            <div className="mt-4 space-y-4">
              <div>
                <label className="block text-sm font-medium text-slate-700">Title</label>
                <input
                  type="text"
                  required
                  value={title}
                  onChange={(e) => setTitle(e.target.value)}
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                />
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700">Description</label>
                <textarea
                  required
                  rows={3}
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                />
              </div>

              <div className="grid gap-4 sm:grid-cols-2">
                <div>
                  <label className="block text-sm font-medium text-slate-700">Category</label>
                  <select
                    value={category}
                    onChange={(e) => setCategory(e.target.value as EventCategory)}
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  >
                    {EVENT_CATEGORIES.map((cat) => (
                      <option key={cat} value={cat}>
                        {cat}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-sm font-medium text-slate-700">Capacity</label>
                  <input
                    type="number"
                    min={1}
                    required
                    value={capacity}
                    onChange={(e) => setCapacity(Number(e.target.value))}
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  />
                </div>
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700">Venue</label>
                <input
                  type="text"
                  required
                  value={venue}
                  onChange={(e) => setVenue(e.target.value)}
                  placeholder="Bengaluru Auditorium / Microsoft Teams"
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                />
              </div>

              <div className="flex items-center gap-2">
                <input
                  id="isOnline"
                  type="checkbox"
                  checked={isOnline}
                  onChange={(e) => setIsOnline(e.target.checked)}
                  className="h-4 w-4 rounded border-slate-300"
                />
                <label htmlFor="isOnline" className="text-sm text-slate-700">
                  Online / Hybrid Event
                </label>
              </div>

              {isOnline && (
                <div>
                  <label className="block text-sm font-medium text-slate-700">Meeting Link</label>
                  <input
                    type="url"
                    value={meetingLink}
                    onChange={(e) => setMeetingLink(e.target.value)}
                    placeholder="https://teams.microsoft.com/..."
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  />
                </div>
              )}

              <div className="grid gap-4 sm:grid-cols-2">
                <div>
                  <label className="block text-sm font-medium text-slate-700">Start Date & Time</label>
                  <input
                    type="datetime-local"
                    required
                    value={startDateTime}
                    onChange={(e) => setStartDateTime(e.target.value)}
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  />
                </div>
                <div>
                  <label className="block text-sm font-medium text-slate-700">End Date & Time</label>
                  <input
                    type="datetime-local"
                    required
                    value={endDateTime}
                    onChange={(e) => setEndDateTime(e.target.value)}
                    className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                  />
                </div>
              </div>

              {!editing && (
                <div className="flex items-center gap-2">
                  <input
                    id="publishImmediately"
                    type="checkbox"
                    checked={publishImmediately}
                    onChange={(e) => setPublishImmediately(e.target.checked)}
                    className="h-4 w-4 rounded border-slate-300"
                  />
                  <label htmlFor="publishImmediately" className="text-sm text-slate-700">
                    Publish immediately so participants can book
                  </label>
                </div>
              )}
            </div>

            <div className="mt-6 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setModalOpen(false)}
                className="rounded-lg border border-slate-200 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
              >
                Cancel
              </button>
              <button
                type="submit"
                className="rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700"
              >
                {editing ? 'Save Changes' : 'Create Event'}
              </button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
};
