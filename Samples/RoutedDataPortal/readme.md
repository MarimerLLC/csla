# Routed data portal

Shows data portal routing by application version. A client sends a version routing tag with each call. The router sends the call to the app server that runs that version.

| Project | Role | URL |
|---|---|---|
| `RoutedDataPortal` | Router. Sends `v1` calls to AppServer1 and `v2` calls to AppServer2 (`RoutingTagUrls` in its `DataPortalController`), and handles calls with no version or an unknown version itself | http://localhost:64877 |
| `AppServer1` | App server for `v1` | http://localhost:64897 |
| `AppServer2` | App server for `v2` | http://localhost:64903 |
| `ClientApp` | Blazor (interactive server) client | http://localhost:64870 |
| `BusinessLibrary` | `TestClass`, whose `CreatedFrom` names the machine and the server that ran the fetch (`v0` is the router) | |

## How to run

Start all four web projects. In Visual Studio, set multiple startup projects. From the command line, run each in its own terminal:

```
dotnet run --project RoutedDataPortal
dotnet run --project AppServer1
dotnet run --project AppServer2
dotnet run --project ClientApp
```

Open http://localhost:64870, enter a version (`v1`, `v2`, or nothing) and select **Call server**. You can also point the URL at an app server directly, such as `http://localhost:64903/api/DataPortal`.

## How the client picks the route

An app normally sets its version once, at startup:

```csharp
services.AddCsla(o => o
  .DataPortal(dp => dp.VersionRoutingTag = "v1"));
```

This sample lets each user pick the URL and version for every call, so you can try each route:

* `RouteSelection` is a scoped service that holds the user's choice.
* `CustomProxy` is an `HttpProxy` that reads the selection in its constructor. It's registered as transient, before `AddCsla`.
* `DataPortal<T>` gets its proxy when it's created, so the page resolves a new `IDataPortal<TestClass>` for each call instead of injecting one.
