namespace MeetSync.Contracts.Messaging;

public static class MeetSyncMessagingTopology
{
    public const string EventsExchange = "meetsync.events";
    public const string DeadLetterExchange = "meetsync.dlx";

    public static class RoutingKeys
    {
        public const string ReservationConfirmed = "booking.reservation.confirmed";
        public const string ReservationCancelled = "booking.reservation.cancelled";
        public const string RoomBlocked = "booking.room.blocked";
        public const string RoomRetired = "booking.room.retired";

        public const string CleaningCompletedEarly = "cleaning.task.completed-early";
        public const string AccessGrantRequested = "cleaning.access-grant.requested";
        public const string AccessGrantRevoked = "cleaning.access-grant.revoked";

        public const string CleanerAvailabilityChanged = "access.cleaner.availability-changed";
        public const string UserContactSynced = "access.user.contact-synced";
    }

    public static class Queues
    {
        public const string BookingEvents = "meetsync.booking.events";
        public const string AccessEvents = "meetsync.access.events";
        public const string CleaningEvents = "meetsync.cleaning.events";
    }
}
