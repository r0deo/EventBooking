namespace EventBooking.Api.Services.SeatService;

// Natural order for seat labels such as "A2" and "B10": compare the row letters as text,
// then the seat number as a number, so A2 comes before A10 and A10 before B1.
public sealed class SeatLabelComparer : IComparer<string>
{
    public static readonly SeatLabelComparer Instance = new();

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        var (xRow, xNumber) = Split(x);
        var (yRow, yNumber) = Split(y);

        var byRow = string.Compare(xRow, yRow, StringComparison.OrdinalIgnoreCase);
        if (byRow != 0)
        {
            return byRow;
        }

        // A label without a number ("A") sorts before the numbered seats of the same row.
        if (xNumber is null || yNumber is null)
        {
            var byPresence = (xNumber is null ? 0 : 1).CompareTo(yNumber is null ? 0 : 1);
            if (byPresence != 0)
            {
                return byPresence;
            }
        }
        else
        {
            var byNumber = xNumber.Value.CompareTo(yNumber.Value);
            if (byNumber != 0)
            {
                return byNumber;
            }
        }

        // Same row and number ("A1" vs "A01" or "a1"): fall back to a stable ordinal comparison.
        return string.CompareOrdinal(x, y);
    }

    // Splits "B10" into ("B", 10). The number is the run of digits at the end of the label.
    private static (string Row, long? Number) Split(string label)
    {
        var start = label.Length;
        while (start > 0 && char.IsAsciiDigit(label[start - 1]))
        {
            start--;
        }

        long? number = start < label.Length && long.TryParse(label.AsSpan(start), out var parsed)
            ? parsed
            : null;

        return (label[..start], number);
    }
}
