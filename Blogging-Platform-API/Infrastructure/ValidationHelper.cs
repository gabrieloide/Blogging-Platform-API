using System.ComponentModel.DataAnnotations;

namespace Blogging_Platform_API.Infrastructure;

public static class ValidationHelper
{
    public static Dictionary<string, string[]> Validate<T>(T model) where T : notnull
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(model);
        Validator.TryValidateObject(model, context, results, validateAllProperties: true);

        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var result in results)
        {
            var errorMessage = result.ErrorMessage ?? "Validation error.";
            var memberNames = result.MemberNames.Any() ? result.MemberNames : [string.Empty];

            foreach (var memberName in memberNames)
            {
                if (!errors.TryGetValue(memberName, out var list))
                {
                    list = [];
                    errors[memberName] = list;
                }
                list.Add(errorMessage);
            }
        }

        // Also treat whitespace-only required string properties as invalid
        foreach (var prop in typeof(T).GetProperties())
        {
            if (prop.PropertyType == typeof(string) &&
                Attribute.IsDefined(prop, typeof(RequiredAttribute)))
            {
                var value = prop.GetValue(model) as string;
                if (value is not null && string.IsNullOrWhiteSpace(value))
                {
                    if (!errors.TryGetValue(prop.Name, out var list))
                    {
                        list = [];
                        errors[prop.Name] = list;
                    }
                    if (list.Count == 0)
                    {
                        list.Add($"{prop.Name} cannot be empty or whitespace.");
                    }
                }
            }
        }

        return errors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ToArray());
    }
}
