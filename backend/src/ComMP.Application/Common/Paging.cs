namespace ComMP.Application.Common;

public static class Paging
{
    public static int Clamp(int? take, int defaultValue = 50, int max = 200) =>
        take is null or < 1 ? defaultValue : Math.Min(take.Value, max);
}
