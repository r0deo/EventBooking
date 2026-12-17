using EventBooking.Api.Services.SeatService;

namespace EventBooking.Api.Tests.Seats;

// Pure unit tests: no database, no container, they run in milliseconds.
public class SeatLabelComparerTests
{
    [Theory]
    [InlineData("A2", "A10")]   // number compared as a number, not as text
    [InlineData("A9", "A10")]
    [InlineData("A10", "B1")]   // row first, then number
    [InlineData("A", "A1")]     // a label without a number comes first in its row
    [InlineData("A", "B")]
    [InlineData("A10", "AA1")]  // row "A" comes before row "AA"
    public void Compare_FirstLabelSortsBeforeSecond(string first, string second)
    {
        Assert.True(SeatLabelComparer.Instance.Compare(first, second) < 0, $"{first} should sort before {second}");
        Assert.True(SeatLabelComparer.Instance.Compare(second, first) > 0, $"{second} should sort after {first}");
    }

    [Fact]
    public void Compare_SameLabel_ReturnsZero()
    {
        Assert.Equal(0, SeatLabelComparer.Instance.Compare("B7", "B7"));
    }

    [Fact]
    public void Compare_RowIgnoresCase_ButOrderStaysStable()
    {
        // "a" and "A" are the same row, so the number decides.
        Assert.True(SeatLabelComparer.Instance.Compare("a1", "A2") < 0);
        // Same row and number: the ordinal fallback keeps the order deterministic instead of calling them equal.
        Assert.NotEqual(0, SeatLabelComparer.Instance.Compare("A1", "a1"));
    }

    [Fact]
    public void Compare_LeadingZeros_AreTheSameNumber()
    {
        // A01 and A1 are both seat 1, so A01 still sorts before A2.
        Assert.True(SeatLabelComparer.Instance.Compare("A01", "A2") < 0);
    }

    [Fact]
    public void Compare_Nulls_SortFirst()
    {
        Assert.True(SeatLabelComparer.Instance.Compare(null, "A1") < 0);
        Assert.True(SeatLabelComparer.Instance.Compare("A1", null) > 0);
        Assert.Equal(0, SeatLabelComparer.Instance.Compare(null, null));
    }

    [Fact]
    public void OrderBy_SortsAWholeSeatMapNaturally()
    {
        string[] labels = ["B10", "A10", "B2", "A2", "A1", "B1"];

        var sorted = labels.Order(SeatLabelComparer.Instance).ToArray();

        Assert.Equal(["A1", "A2", "A10", "B1", "B2", "B10"], sorted);
    }
}
