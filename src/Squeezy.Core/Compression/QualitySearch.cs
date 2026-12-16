// The search behind "Compress to size": the highest quality whose result fits a limit, found by halving the range
// rather than stepping down, so a JPEG is fitted in about seven encodes whatever its quality ends up at. A file's size
// grows with the quality almost everywhere; where an encoder breaks that by a few bytes the search still returns a
// result that fits, at most a step below the best.

namespace Squeezy.Core.Compression;

public static class QualitySearch
{
    /// <summary>A result that fits, with the quality it was made at.</summary>
    public readonly record struct Found<T>(int Quality, T Result, int Attempts);

    /// <summary>
    /// The highest quality in <paramref name="lowest"/>–<paramref name="highest"/> at which <paramref name="encode"/>
    /// gives a result no larger than <paramref name="limit"/>, with that result (never encoded twice). Null when even
    /// <paramref name="lowest"/> doesn't fit; <paramref name="attempts"/> then says how many encodes that took.
    /// </summary>
    public static Found<T>? Highest<T>(int lowest, int highest, long limit, Func<int, T> encode, Func<T, long> sizeOf, out int attempts)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(lowest, highest);
        attempts = 0;
        Found<T>? best = null;
        var low = lowest;
        var high = highest;
        while (low <= high)
        {
            // Upper middle: the first try sits near the top, where most pictures already fit.
            var quality = low + (high - low + 1) / 2;
            var result = encode(quality);
            attempts++;
            if (sizeOf(result) <= limit)
            {
                best = new Found<T>(quality, result, attempts);
                low = quality + 1;
            }
            else
            {
                high = quality - 1;
            }
        }
        return best is { } found ? found with { Attempts = attempts } : null;
    }

    /// <summary>
    /// How much to scale a picture's sides by next when even its lowest quality is <paramref name="size"/> bytes over a
    /// <paramref name="limit"/>: the file shrinks about as the pixel count does, so aim a little under the limit, but
    /// never more than halve the sides at once nor take less than 10% off.
    /// </summary>
    public static double NextScale(long size, long limit) =>
        size <= 0 || limit <= 0 ? 0.9 : Math.Clamp(Math.Sqrt((double)limit / size) * 0.95, 0.5, 0.9);
}
