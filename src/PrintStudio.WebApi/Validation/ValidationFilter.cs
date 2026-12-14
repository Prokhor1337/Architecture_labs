using FluentValidation;
namespace PrintStudio.WebApi.Validation;

public static class ValidationFilter
{
    public static EndpointFilterDelegate Create(EndpointFilterFactoryContext context, EndpointFilterDelegate next)
    {
        var checkers = context.MethodInfo.GetParameters()
            .Select((parameter, index) => (Index: index, Validator: typeof(IValidator<>).MakeGenericType(parameter.ParameterType)))
            .Where(p => context.ApplicationServices.GetService<IServiceProviderIsService>()?.IsService(p.Validator) == true)
            .ToArray();

        if (checkers.Length == 0)
            return next;

        return async invocation =>
        {
            var errors = new Dictionary<string, List<string>>();
            foreach (var (index, validatorType) in checkers)
            {
                if (invocation.Arguments[index] is not { } argument)
                    continue;
                var validator = (IValidator)invocation.HttpContext.RequestServices.GetRequiredService(validatorType);
                var result = await validator.ValidateAsync(new ValidationContext<object>(argument), invocation.HttpContext.RequestAborted);
                foreach (var failure in result.Errors)
                {
                    var key = ToJsonPath(failure.PropertyName);
                    if (!errors.TryGetValue(key, out var list))
                        errors[key] = list = [];
                    list.Add(failure.ErrorMessage);
                }
            }

            return errors.Count == 0
                ? await next(invocation)
                : Results.ValidationProblem(errors.ToDictionary(e => e.Key, e => e.Value.ToArray()),
                    title: "Дані запиту містять помилки");
        };
    }

    private static string ToJsonPath(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(part => part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
}
