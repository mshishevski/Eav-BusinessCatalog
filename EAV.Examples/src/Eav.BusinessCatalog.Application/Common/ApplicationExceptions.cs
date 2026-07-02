using FluentValidation.Results;

namespace Eav.BusinessCatalog.Application.Common;

public sealed class NotFoundException(string message) : Exception(message);

public sealed class ConflictException(string message) : Exception(message);

public sealed class AppValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;

    public static AppValidationException From(string propertyName, string message) =>
        new(new Dictionary<string, string[]> { [propertyName] = [message] });

    public static AppValidationException FromFailures(IEnumerable<ValidationFailure> failures) =>
        new(failures
            .GroupBy(f => f.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).ToArray()));
}
