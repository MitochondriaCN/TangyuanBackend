namespace TangyuanBackend.Dtos.Category;

public record CategoryStatsResponse(
    long CategoryId,
    long TotalPostCount,
    long Last24HoursPostCount,
    long Last7DaysPostCount);
