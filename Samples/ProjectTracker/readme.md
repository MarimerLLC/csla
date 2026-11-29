# ProjectTracker Reference App

[ProjectTracker](https://github.com/MarimerLLC/csla/tree/main/Samples/ProjectTracker) is the primary reference app for CSLA .NET. 

The `/Samples` directory contains numerous other samples, many of which are much simpler and more targeted at demonstrating specific deployment models or features of CSLA .NET.

## How to run the Blazor UI

Set `ProjectTracker.Blazor` as the startup project and run it. It hosts the Blazor UI and its own data portal endpoint (`/api/dataportal`), which the WebAssembly client (`ProjectTracker.Blazor.Client`) calls, so no other project needs to be running.

`ProjectTracker.AppServer` is a standalone data portal host for other kinds of client. The Blazor UI doesn't use it.