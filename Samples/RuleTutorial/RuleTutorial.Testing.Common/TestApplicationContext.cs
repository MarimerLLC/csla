using Csla;
using Csla.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RuleTutorial.Testing.Common
{
  /// <summary>
  /// Creates the ApplicationContext used by the test base classes.
  /// MSTest needs a parameterless constructor on each test class,
  /// so the context can't be injected.
  /// </summary>
  public static class TestApplicationContext
  {
    public static ApplicationContext Create()
    {
      var services = new ServiceCollection();
      services.AddCsla();
      var provider = services.BuildServiceProvider();
      return provider.GetRequiredService<ApplicationContext>();
    }
  }
}
