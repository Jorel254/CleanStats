using CleanStats.Core.Model;

namespace CleanStats.Core;

public static class CleanEligibility
{
    public static bool IsCleanable(ClassificationCategory category, ClassificationStatus status)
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

    public static bool IsCleanable(FileScanRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return IsCleanable(row.Category, row.Status);
    }
}
