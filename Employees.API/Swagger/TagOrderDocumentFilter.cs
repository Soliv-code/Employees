using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Employees.API.Swagger;

/// <summary>
/// Задаёт желаемый порядок секций (тегов) в Swagger UI.
/// Работает в связке с tagsSorter='none' в UseSwaggerUI.
/// </summary>
public class TagOrderDocumentFilter : IDocumentFilter
{
    private static readonly string[] TagOrder =
    {
        "Employees",
        "Titles",
        "Salaries",
        "Departments",
        "EmployeeDepartments",
        "DepartmentManagers",
        "🛠 Dev Tools"           //,
        //"Health" на будущее
    };

    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        // SortedSet реализует ISet<OpenApiTag> (тип свойства Tags)
        // и при итерации выдаёт элементы в порядке компаратора →
        // сериализатор кладёт их в JSON в нужном порядке.
        var orderedTags = new SortedSet<OpenApiTag>(new TagOrderComparer(TagOrder));

        foreach (var tag in swaggerDoc.Tags)
            orderedTags.Add(tag);

        swaggerDoc.Tags = orderedTags;
    }

    private sealed class TagOrderComparer : IComparer<OpenApiTag>
    {
        private readonly string[] _order;

        public TagOrderComparer(string[] order) => _order = order;

        public int Compare(OpenApiTag? x, OpenApiTag? y)
        {
            var xi = Array.IndexOf(_order, x?.Name);
            var yi = Array.IndexOf(_order, y?.Name);
            if (xi == -1) xi = _order.Length;
            if (yi == -1) yi = _order.Length;

            if (xi != yi) return xi.CompareTo(yi);
            // стабильный тай-брейк по имени (уникальны → дубликаты не схлопнутся)
            return string.Compare(x?.Name, y?.Name, StringComparison.OrdinalIgnoreCase);
        }
    }
}