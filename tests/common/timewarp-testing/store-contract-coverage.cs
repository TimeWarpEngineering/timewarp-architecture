#region Purpose
// Fail if a backend omits a public instance case from its static Jaribu wrappers.
#endregion

namespace TimeWarp.Architecture.Testing;

public static class StoreContractCoverage
{
  public static void AssertPrincipalCases(Type fixtureType)
  {
    ArgumentNullException.ThrowIfNull(fixtureType);
    Type contractType = typeof(PrincipalStoreContract_.Principals);
    foreach (Type groupType in contractType.Assembly.GetTypes().Where(type =>
      type.Namespace == contractType.Namespace && type.IsClass && type.IsAbstract && !type.IsSealed))
    {
      Type wrapperType = fixtureType.Assembly.GetType($"{fixtureType.Namespace}.{groupType.Name}", throwOnError: true)!;
      AssertCases(groupType, wrapperType);
    }
  }

  public static void AssertCases(Type groupType, Type wrapperType)
  {
    ArgumentNullException.ThrowIfNull(groupType);
    ArgumentNullException.ThrowIfNull(wrapperType);
    string[] cases = [.. groupType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
      .Where(methodInfo => methodInfo.ReturnType == typeof(Task) && methodInfo.GetParameters().Length == 0)
      .Select(methodInfo => methodInfo.Name)];
    cases.ShouldNotBeEmpty();
    string[] wrappers = [.. wrapperType.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
      .Where(methodInfo => methodInfo.ReturnType == typeof(Task) && !methodInfo.IsGenericMethod && methodInfo.GetParameters().Length == 0)
      .Select(methodInfo => methodInfo.Name)];
    cases.Except(wrappers, StringComparer.Ordinal).ShouldBeEmpty($"Missing Jaribu wrappers on {wrapperType.FullName}");
  }
}
