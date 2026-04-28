namespace NaviDeals.AdminAPI.Models.Enums;

public enum NotificationType
{
    OfferAlert,
    RouteUpdate,
    Redemption,
    LoyaltyReward,
    SystemMessage,
    Chat,
    Review,
    Promotion,
    PromoAnnouncement,
    AccountUpdate,
    JourneyUpdate
}

public enum NotificationPriority
{
    Low,
    Normal,
    High,
    Critical
}

public enum NotificationStatus
{
    Draft,
    Scheduled,
    Sent,
    Cancelled
}
