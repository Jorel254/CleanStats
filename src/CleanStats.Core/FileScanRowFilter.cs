using CleanStats.Core.Model;

namespace CleanStats.Core;

public static class FileScanRowFilter
{
    public const string AllCategoriesLabel = "Todas las categorías";
    public const string AllStatusesLabel = "Todos los estados";

    public static bool Matches(
        FileScanRow row,
        string? searchText,
        string? categoryFilter,
        string? statusFilter)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            string term = searchText.Trim();
            bool nameMatch = row.FileName.Contains(term, StringComparison.OrdinalIgnoreCase);
            bool pathMatch = row.FilePath.Contains(term, StringComparison.OrdinalIgnoreCase);
            if (!nameMatch && !pathMatch)
            {
                return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(categoryFilter) &&
            !string.Equals(categoryFilter, AllCategoriesLabel, StringComparison.Ordinal) &&
            !string.Equals(row.ReadableCategory, categoryFilter, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(statusFilter) &&
            !string.Equals(statusFilter, AllStatusesLabel, StringComparison.Ordinal) &&
            !string.Equals(row.ReadableStatus, statusFilter, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }
}
