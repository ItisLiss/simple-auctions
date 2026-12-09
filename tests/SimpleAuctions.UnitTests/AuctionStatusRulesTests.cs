using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.UnitTests;

public class AuctionStatusRulesTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void S1_Before_start_time_is_not_started()
    {
        DateTimeOffset now = Start.AddSeconds(-1);

        AuctionStatus status = AuctionStatusRules.GetStatus(Start, End, null, now);

        Assert.Equal(AuctionStatus.NotStarted, status);
    }
        [Fact]
    public void S4_Exactly_at_end_time_is_ended()
    {
        DateTimeOffset now = End;

        AuctionStatus status = AuctionStatusRules.GetStatus(Start, End, null, now);

        Assert.Equal(AuctionStatus.Ended, status);
    }
        [Fact]
    public void S5_Cancelled_auction_is_cancelled_even_if_active()
    {
        DateTimeOffset now = Start.AddDays(1);
        DateTimeOffset cancelledAt = Start.AddHours(2);

        AuctionStatus status = AuctionStatusRules.GetStatus(Start, End, cancelledAt, now);

        Assert.Equal(AuctionStatus.Cancelled, status);
    }
}