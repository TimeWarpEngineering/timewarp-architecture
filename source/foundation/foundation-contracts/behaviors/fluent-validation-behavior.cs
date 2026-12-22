#region Purpose
// Mediator pipeline step that turns FluentValidation failures into a SharedProblemDetails result.
#endregion

#region Design
// Validation failures are returned as the OneOf error arm, not thrown — handlers assume
// requests are valid and callers get the same problem shape whether the server or this
// client-side pipeline rejected them.
// The problem payload deliberately mimics ASP.NET Core's ValidationProblemDetails (status 400,
// "errors" dictionary keyed by lower-cased property) so client error handling has one format.
// TResponse is only known as a generic parameter here, so the OneOf<TSuccess, SharedProblemDetails>
// is built via reflection (FromT1); this requires every response type in the pipeline to be that
// two-arm OneOf shape.
// Handle: Construct SharedProblemDetails matching ASP.NET Core's ValidationProblemDetails format
#endregion

namespace TimeWarp.Foundation.Behaviors;

public class FluentValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
  private readonly IValidator<TRequest>[] Validators;

  public FluentValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
  {
    Validators = validators.ToArray();
  }

  public async ValueTask<TResponse> Handle
  (
      TRequest request,
      MessageHandlerDelegate<TRequest, TResponse> next,
      CancellationToken cancellationToken
  )
  {
    if (Validators.Length == 0)
      return await next(request, cancellationToken);

    ValidationResult[] validationResults = await Task.WhenAll
    (
        Validators.Select(validator => validator.ValidateAsync(request, cancellationToken))
    );

    var validationFailures = validationResults
        .SelectMany(validationResult => validationResult.Errors)
        .ToList();

    if (validationFailures.Count == 0)
      return await next(request, cancellationToken);

    var errors = validationFailures
        .GroupBy(validationFailure => validationFailure.PropertyName.ToLower())
        .ToDictionary(
            grouping => grouping.Key,
            grouping => grouping.Select(validationFailure => validationFailure.ErrorMessage).ToArray()
        );

    SharedProblemDetails sharedProblemDetails = new()
    {
      Title = "One or more validation errors occurred",
      Status = 400,
      Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
      Detail = string.Join("; ", validationFailures.Select(validationFailure => validationFailure.ErrorMessage)),
      Extensions = new Dictionary<string, object?>
      {
        ["errors"] = errors
      }
    };

    Type successType = typeof(TResponse).GetGenericArguments()[0];
    Type oneOfType = typeof(OneOf<,>).MakeGenericType(successType, typeof(SharedProblemDetails));
    return (TResponse)oneOfType.GetMethod("FromT1")!.Invoke(null, new object[] { sharedProblemDetails })!;
  }
}
