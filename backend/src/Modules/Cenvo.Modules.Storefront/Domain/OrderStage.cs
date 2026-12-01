using Cenvo.Modules.Cafe.Contracts;

namespace Cenvo.Modules.Storefront.Domain;

/// <summary>What the customer is told about their order, in the order things happen.</summary>
public enum OrderStage
{
    AwaitingTransfer = 1, AwaitingConfirmation = 2, Preparing = 3, Ready = 4, Collected = 5, Rejected = 6, Cancelled = 7,
}

public static class OrderStages
{
    /// <param name="progress">Kitchen progress of the café order once confirmed; null before that.</param>
    public static OrderStage Of(OnlineOrderStatus status, CafeOrderProgress? progress) => status switch
    {
        OnlineOrderStatus.AwaitingTransfer => OrderStage.AwaitingTransfer,
        OnlineOrderStatus.Pending => OrderStage.AwaitingConfirmation,
        OnlineOrderStatus.Rejected => OrderStage.Rejected,
        OnlineOrderStatus.Cancelled => OrderStage.Cancelled,
        _ => progress switch
        {
            CafeOrderProgress.Ready => OrderStage.Ready,
            CafeOrderProgress.Collected => OrderStage.Collected,
            CafeOrderProgress.Cancelled => OrderStage.Cancelled, // cancelled at the counter after confirmation
            _ => OrderStage.Preparing,
        },
    };
}
