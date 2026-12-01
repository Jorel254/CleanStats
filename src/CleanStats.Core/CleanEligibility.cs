using CleanStats.Core.Model;

namespace CleanStats.Core;

public static class CleanEligibility
{
    /// <summary>
    /// Candidatos preferidos a basura: se auto-seleccionan tras el escaneo.
    /// </summary>
    public static bool IsPreferredJunk(ClassificationCategory category, ClassificationStatus status)
    {
        if (status != ClassificationStatus.Classified)
        {
            return false;
        }

        return category is ClassificationCategory.Temporary
            or ClassificationCategory.Cache
            or ClassificationCategory.Log
            or ClassificationCategory.Dump;
    }

    public static bool IsPreferredJunk(FileScanRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return IsPreferredJunk(row.Category, row.Status);
    }

    /// <summary>
    /// Cualquier archivo de la lista puede enviarse a la Papelera si el usuario lo marca.
    /// </summary>
    public static bool IsCleanable(FileScanRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return !string.IsNullOrWhiteSpace(row.FilePath);
    }
}
