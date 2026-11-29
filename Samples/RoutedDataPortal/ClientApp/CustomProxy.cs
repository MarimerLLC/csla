using Csla;
using Csla.Channels.Http;
using Csla.Configuration;

namespace ClientApp
{
  /// <summary>
  /// HttpProxy that calls the URL and version routing tag in the
  /// user's RouteSelection.
  /// </summary>
  /// <remarks>
  /// HttpProxy reads the URL and the routing tag in its constructor,
  /// and DataPortal&lt;T&gt; gets its proxy when it's created. So the proxy
  /// is registered as transient and the page resolves a new
  /// IDataPortal&lt;T&gt; for each call. Normally the version
  /// routing tag is set once, at startup, with the fluent API. This
  /// sample picks it per call so you can try each route.
  /// </remarks>
  public class CustomProxy : HttpProxy
  {
    public CustomProxy(ApplicationContext applicationContext, HttpClient httpClient, RouteSelection route, CslaOptions cslaOptions)
      : base(
          applicationContext,
          httpClient,
          new HttpProxyOptions { DataPortalUrl = route.ServerUrl },
          new DataPortalOptions(cslaOptions) { VersionRoutingTag = route.Version })
    {
    }
  }
}
