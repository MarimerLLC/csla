using Csla;
using Csla.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http;
using System.Windows;

namespace ClientApp
{
  /// <summary>
  /// Interaction logic for App.xaml
  /// </summary>
  public partial class App : Application
  {
    public App()
    {
      var services = new ServiceCollection();
      services.AddTransient<HttpClient>();

      // configure to use the custom proxy
      services.AddScoped<Csla.Channels.Http.HttpProxyOptions>();
      CustomProxy.ServerUrl = "";
      // transient: the proxy reads ServerUrl and the routing tag in its
      // constructor, so each call needs a new instance to pick up changes
      services.AddTransient(typeof(Csla.DataPortalClient.IDataPortalProxy), typeof(CustomProxy));

      services.AddCsla();
      var provider = services.BuildServiceProvider();
      ApplicationContext = provider.GetRequiredService<ApplicationContext>();
    }

    public static ApplicationContext ApplicationContext { get; private set; } = null!;
  }
}
