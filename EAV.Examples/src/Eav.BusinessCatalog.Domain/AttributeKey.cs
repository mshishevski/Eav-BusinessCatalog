using System.Text.RegularExpressions;

namespace Eav.BusinessCatalog.Domain;

public static partial class AttributeKey
{
    public static bool IsValid(string? key) => !string.IsNullOrWhiteSpace(key) && KeyRegex().IsMatch(key);

    public static void EnsureValid(string key)
    {
        if (!IsValid(key))
        {
            throw new DomainException("Attribute key must be camelCase and contain only letters and digits.");
        }
    }

    [GeneratedRegex("^[a-z][a-zA-Z0-9]*$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyRegex();
}
