namespace ClientApp
{
  /// <summary>
  /// The data portal URL and version routing tag the user picked.
  /// Scoped, so each user (Blazor circuit) has their own selection.
  /// </summary>
  public class RouteSelection
  {
    public string ServerUrl { get; set; } = "http://localhost:64877/api/DataPortal";

    /// <summary>
    /// Version routing tag, such as v1 or v2. Empty means no version.
    /// </summary>
    public string Version { get; set; } = string.Empty;
  }
}
