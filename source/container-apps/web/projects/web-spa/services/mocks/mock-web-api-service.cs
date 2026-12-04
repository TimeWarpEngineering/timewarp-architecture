#region Purpose
// Decorator over the real IWebServerApiService that answers selected requests from contract-defined mock factories.
#endregion

#region Design
// Mock data lives with each contract (GetMockResponseFactory); the request-type -> factory
// registry is SOURCE-GENERATED from every contract exposing that method
// (MockResponseFactoryRegistryGenerator), so defining a factory IS registering it. To use the
// real server for a feature during UI development, add its request type to UseRealApi below.
// Enabled via the MOCK_WEB_API symbol in Program.
// Requests still run through their FluentValidation validators so mocks cannot mask inputs the
// real server would reject.
// Inner IApiService (constructor) is the fall-through when no factory matches:
//   host-present → real WebServerApiService (HTTP)
//   mock-first / no BFF → TimeWarp.Foundation.NullApiService (501 problem arm, no transport)
#endregion

namespace TimeWarp.Architecture.Services;

public class MockWebApiService : IWebServerApiService
{
  private readonly IApiService ApiService;
  private readonly ILogger<MockWebApiService> Logger;
  private readonly IServiceProvider ServiceProvider;
  public MockWebApiService
  (
    IApiService apiService,
    ILogger<MockWebApiService> logger,
    IServiceProvider serviceProvider
  )
  {
    ApiService = apiService;
    Logger = logger;
    ServiceProvider = serviceProvider;
  }

  private static readonly HashSet<Type> UseRealApi =
  [
  ];

  private readonly Dictionary<Type, Delegate> Factories = CreateFactories();

  private static Dictionary<Type, Delegate> CreateFactories()
  {
    Dictionary<Type, Delegate> factories = GeneratedMockResponseFactories.Create();
    foreach (Type type in UseRealApi) factories.Remove(type);
    return factories;
  }

  public async Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>
  (
    IApiRequest apiRequest,
    CancellationToken cancellationToken
  ) where TResponse : class
  {
    Type requestType = apiRequest.GetType();

    ValidateRequest(apiRequest, ServiceProvider);
    if (!Factories.TryGetValue(requestType, out Delegate? factoryDelegate))
    {
      Logger.LogDebug(message: "No mock response factory found for {RequestType}. Falling back to real API service.", requestType.FullName);
      return await ApiService.GetResponse<TResponse>(apiRequest, cancellationToken);
    }

    try
    {
      await Task.Delay(millisecondsDelay: 100, cancellationToken);
      Logger.LogDebug(message: "Mock Api Call, Request type: {RequestType} Url:{Url}", requestType.FullName, apiRequest.GetRoute());

      if (factoryDelegate is MockResponseFactory<TResponse> mockResponseFactory)
      {
        TResponse response = mockResponseFactory(apiRequest);
        return response;
      }

      throw new InvalidOperationException($"Factory for {requestType} is not a MockResponseFactory<{typeof(TResponse)}>");
    }
    catch (Exception exception)
    {
      Logger.LogError(exception, message: "Error occurred while invoking mock factory for {RequestType}", requestType);
      throw;
    }
  }

  private static void ValidateRequest(object request, IServiceProvider serviceProvider)
  {
    Type requestType = request.GetType();

    Type validatorType = typeof(IValidator<>).MakeGenericType(requestType);

    object? validator = serviceProvider.GetService(validatorType);

    if (validator == null) return;
    MethodInfo? validateMethodInfo = validatorType.GetMethod(nameof(IValidator<>.Validate), [requestType]);

    if (validateMethodInfo == null) return;
    object? validationResult = validateMethodInfo.Invoke(validator, [request]);

    if (validationResult is ValidationResult { IsValid: false } resultValidationResult)
    {
      throw new ValidationException(resultValidationResult.Errors);
    }
  }
}
