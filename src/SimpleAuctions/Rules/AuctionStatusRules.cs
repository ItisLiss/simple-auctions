using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public static class AuctionStatusRules
{
    public static AuctionStatus GetStatus(DateTimeOffset startTime, DateTimeOffset endTime, DateTimeOffset? cancelledAt, DateTimeOffset now)
    {
        if (cancelledAt is not null)
            return AuctionStatus.Cancelled;

        if (now < startTime)
            return AuctionStatus.NotStarted;

        if (now >= endTime)
            return AuctionStatus.Ended;

        return AuctionStatus.Active;
    }
}