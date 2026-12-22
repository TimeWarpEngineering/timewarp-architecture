#region Purpose
// Operations an in-proc test server exposes: send an API request and confirm a validation error.
#endregion

namespace TimeWarp.Architecture.Testing;

public interface IWebApiTestService
{
  Task ConfirmEndpointValidationError<TResponse>
  (
    IApiRequest apiRequest,
    string attributeName
  );

  public Task<OneOf.OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>(IApiRequest apiRequest, CancellationToken cancellationToken) where TResponse : class;
}
