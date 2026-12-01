namespace EventManagementSystem.Models
{
    /// <summary>
    /// Built-in application role names used for RBAC authorization.
    /// </summary>
    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Organiser = "Organiser";
        public const string Participant = "Participant";

        public static readonly string[] All = [Admin, Organiser, Participant];
    }

    public enum EventCategory
    {
        Conference = 0,
        Training = 1,
        Workshop = 2,
        Webinar = 3,
        Hackathon = 4,
        Cultural = 5,
        Other = 6
    }

    public enum EventStatus
    {
        Draft = 0,
        Published = 1,
        Cancelled = 2,
        Completed = 3
    }

    public enum BookingStatus
    {
        Confirmed = 0,
        Waitlisted = 1,
        Cancelled = 2,
        Attended = 3
    }

    public enum NotificationType
    {
        BookingConfirmation = 0,
        WaitlistAdded = 1,
        WaitlistPromoted = 2,
        CancellationAlert = 3,
        EventReminder = 4
    }
}
