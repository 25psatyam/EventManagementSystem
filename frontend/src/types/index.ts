export type AppRole = 'Admin' | 'Organiser' | 'Participant';

export type EventCategory =
  | 'Conference'
  | 'Training'
  | 'Workshop'
  | 'Webinar'
  | 'Hackathon'
  | 'Cultural'
  | 'Other';

export const EVENT_CATEGORIES: EventCategory[] = [
  'Conference',
  'Training',
  'Workshop',
  'Webinar',
  'Hackathon',
  'Cultural',
  'Other'
];

export type EventStatus = 'Draft' | 'Published' | 'Cancelled' | 'Completed';

export type BookingStatus = 'Confirmed' | 'Waitlisted' | 'Cancelled' | 'Attended';

export type NotificationType =
  | 'BookingConfirmation'
  | 'WaitlistAdded'
  | 'WaitlistPromoted'
  | 'CancellationAlert'
  | 'EventReminder';

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  department?: string | null;
  phoneNumber?: string | null;
  isActive: boolean;
  roles: AppRole[];
  createdAt: string;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  user: UserProfile;
}

export interface EventItem {
  id: number;
  title: string;
  description: string;
  category: EventCategory;
  venue: string;
  isOnline: boolean;
  meetingLink?: string | null;
  startDateTime: string;
  endDateTime: string;
  capacity: number;
  confirmedCount: number;
  availableSeats: number;
  waitlistCount: number;
  status: EventStatus;
  organiserId: string;
  organiserName: string;
  createdAt: string;
  updatedAt?: string | null;
}

export interface CreateEventPayload {
  title: string;
  description: string;
  category: EventCategory;
  venue: string;
  isOnline: boolean;
  meetingLink?: string;
  startDateTime: string;
  endDateTime: string;
  capacity: number;
  publishImmediately: boolean;
}

export type UpdateEventPayload = Omit<CreateEventPayload, 'publishImmediately'>;

export interface BookingItem {
  id: number;
  eventId: number;
  eventTitle: string;
  eventStartDateTime: string;
  eventVenue: string;
  eventStatus: EventStatus;
  participantId: string;
  participantName: string;
  participantEmail: string;
  status: BookingStatus;
  waitlistPosition?: number | null;
  bookedAt: string;
  cancelledAt?: string | null;
  checkedInAt?: string | null;
  notes?: string | null;
}

export interface NotificationItem {
  id: number;
  eventId?: number | null;
  type: NotificationType;
  title: string;
  message: string;
  isRead: boolean;
  createdAt: string;
}

export interface CategoryCount {
  category: EventCategory;
  eventCount: number;
  confirmedBookings: number;
}

export interface DashboardReport {
  totalEvents: number;
  publishedEvents: number;
  draftEvents: number;
  cancelledEvents: number;
  completedEvents: number;
  upcomingEventsCount: number;
  totalBookings: number;
  confirmedBookings: number;
  waitlistedBookings: number;
  cancelledBookings: number;
  attendedBookings: number;
  totalActiveCapacity: number;
  capacityUtilizationPercent: number;
  categoryBreakdown: CategoryCount[];
}

export interface ParticipantAttendance {
  bookingId: number;
  participantId: string;
  fullName: string;
  email: string;
  department?: string | null;
  status: BookingStatus;
  bookedAt: string;
  checkedInAt?: string | null;
}

export interface EventAttendanceReport {
  eventId: number;
  eventTitle: string;
  category: EventCategory;
  startDateTime: string;
  status: EventStatus;
  capacity: number;
  confirmedCount: number;
  attendedCount: number;
  waitlistedCount: number;
  cancelledCount: number;
  attendanceRatePercent: number;
  participants: ParticipantAttendance[];
}
