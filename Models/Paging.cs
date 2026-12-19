namespace HospitalInformationSystem.Models;

// The "Per page" rule shared by every paginated list (patients, appointments, messages).
public static class Paging
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    // Reads ?pageSize= from the URL. The user may type any number, so we clamp it to 1..100:
    // any sensible size works, but pageSize=1000000 can't make one request load the whole table.
    // 0 or less becomes 1, more than 100 becomes 100, and something that isn't a number
    // (pageSize=abc) or is missing falls back to 10.
    // It takes a string, not an int, so that "abc" is clearly ours to handle instead of being
    // turned into a model-binding error.
    public static int ParsePageSize(string? value)
    {
        if (!int.TryParse(value, out var size))
        {
            return DefaultPageSize;
        }
        return Math.Clamp(size, 1, MaxPageSize);
    }
}
