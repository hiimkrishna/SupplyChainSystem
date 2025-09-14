namespace SupplyChainSystem.Services
{
    public interface INotificationService
    {
        Task SendNotificationAsync(string userId, string message, NotificationType type);
        Task SendCapacityAlertAsync(int currentCapacity, int maxCapacity);
    }

    public enum NotificationType
    {
        Info,
        Warning,
        Error,
        Success
    }
}
