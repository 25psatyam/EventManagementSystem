import type {
  AppRole,
  AuthResponse,
  BookingItem,
  CreateEventPayload,
  DashboardReport,
  EventAttendanceReport,
  EventCategory,
  EventItem,
  EventStatus,
  NotificationItem,
  UpdateEventPayload,
  UserProfile
} from '../types';

const API_BASE = import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '') ?? '';
const TOKEN_STORAGE_KEY = 'xyz_ems_token';

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY);
}

export function setStoredToken(token: string | null): void {
  if (token) {
    localStorage.setItem(TOKEN_STORAGE_KEY, token);
  } else {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
  }
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers = new Headers(options.headers);
  if (!headers.has('Content-Type') && options.body) {
    headers.set('Content-Type', 'application/json');
  }
  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers
  });

  if (!response.ok) {
    let message = `Request failed (${response.status})`;
    try {
      const payload = await response.json();
      if (payload?.message) {
        message = payload.message;
      } else if (payload?.errors) {
        message = Object.values(payload.errors).flat().join(' ');
      } else if (payload?.title) {
        message = payload.title;
      }
    } catch {
      // Ignore non-JSON error body
    }
    throw new Error(message);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}

export const authApi = {
  register: (payload: { fullName: string; email: string; password: string; department?: string }) =>
    request<AuthResponse>('/api/auth/register', { method: 'POST', body: JSON.stringify(payload) }),

  login: (payload: { email: string; password: string }) =>
    request<AuthResponse>('/api/auth/login', { method: 'POST', body: JSON.stringify(payload) }),

  getProfile: () => request<UserProfile>('/api/auth/profile'),

  updateProfile: (payload: { fullName: string; department?: string; phoneNumber?: string }) =>
    request<UserProfile>('/api/auth/profile', { method: 'PUT', body: JSON.stringify(payload) }),

  changePassword: (payload: { currentPassword: string; newPassword: string }) =>
    request<boolean>('/api/auth/change-password', { method: 'POST', body: JSON.stringify(payload) }),

  forgotPassword: (email: string) =>
    request<{ message: string; resetToken?: string }>('/api/auth/forgot-password', {
      method: 'POST',
      body: JSON.stringify({ email })
    }),

  resetPassword: (payload: { email: string; token: string; newPassword: string }) =>
    request<boolean>('/api/auth/reset-password', { method: 'POST', body: JSON.stringify(payload) })
};

export const eventsApi = {
  getAll: (params?: {
    search?: string;
    category?: EventCategory | '';
    status?: EventStatus | '';
    upcomingOnly?: boolean;
    myEventsOnly?: boolean;
  }) => {
    const query = new URLSearchParams();
    if (params?.search) query.set('search', params.search);
    if (params?.category) query.set('category', params.category);
    if (params?.status) query.set('status', params.status);
    if (params?.upcomingOnly) query.set('upcomingOnly', 'true');
    if (params?.myEventsOnly) query.set('myEventsOnly', 'true');
    const qs = query.toString();
    return request<EventItem[]>(`/api/events${qs ? `?${qs}` : ''}`);
  },

  getById: (id: number) => request<EventItem>(`/api/events/${id}`),

  create: (payload: CreateEventPayload) =>
    request<EventItem>('/api/events', { method: 'POST', body: JSON.stringify(payload) }),

  update: (id: number, payload: UpdateEventPayload) =>
    request<EventItem>(`/api/events/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),

  delete: (id: number) => request<boolean>(`/api/events/${id}`, { method: 'DELETE' }),

  publish: (id: number) => request<EventItem>(`/api/events/${id}/publish`, { method: 'PATCH' }),

  cancel: (id: number) => request<EventItem>(`/api/events/${id}/cancel`, { method: 'PATCH' }),

  complete: (id: number) => request<EventItem>(`/api/events/${id}/complete`, { method: 'PATCH' })
};

export const bookingsApi = {
  create: (eventId: number, notes?: string) =>
    request<BookingItem>('/api/bookings', { method: 'POST', body: JSON.stringify({ eventId, notes }) }),

  getMyBookings: () => request<BookingItem[]>('/api/bookings/my'),

  getEventBookings: (eventId: number) => request<BookingItem[]>(`/api/bookings/event/${eventId}`),

  cancel: (bookingId: number) =>
    request<BookingItem>(`/api/bookings/${bookingId}/cancel`, { method: 'POST' }),

  markAttended: (bookingId: number) =>
    request<BookingItem>(`/api/bookings/${bookingId}/attend`, { method: 'PATCH' })
};

export const notificationsApi = {
  getMy: (unreadOnly = false) =>
    request<NotificationItem[]>(`/api/notifications/my?unreadOnly=${unreadOnly}`),

  markAsRead: (id: number) =>
    request<NotificationItem>(`/api/notifications/${id}/read`, { method: 'PATCH' }),

  sendReminders: (eventId: number) =>
    request<{ eventId: number; notificationsSent: number }>(`/api/notifications/reminders/${eventId}`, {
      method: 'POST'
    })
};

export const reportsApi = {
  getDashboard: () => request<DashboardReport>('/api/reports/dashboard'),

  getAllAttendance: () => request<EventAttendanceReport[]>('/api/reports/attendance'),

  getEventAttendance: (eventId: number) =>
    request<EventAttendanceReport>(`/api/reports/attendance/${eventId}`)
};

export const usersApi = {
  getAll: () => request<UserProfile[]>('/api/users'),

  updateRole: (id: string, role: AppRole) =>
    request<UserProfile>(`/api/users/${id}/role`, { method: 'PATCH', body: JSON.stringify({ role }) }),

  updateStatus: (id: string, isActive: boolean) =>
    request<UserProfile>(`/api/users/${id}/status`, {
      method: 'PATCH',
      body: JSON.stringify({ isActive })
    })
};
