namespace Employees.Application.Common;

public class PaginationQuery
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;

    /// <summary>
    /// Номер страницы (начинается с 1)
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Количество записей на странице
    /// </summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
    }
}
