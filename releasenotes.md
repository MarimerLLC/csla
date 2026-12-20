# CSLA 10 releases

CSLA 10 is a substantial update to CSLA .NET, adding support for .NET 10 and including many enhancements and bug fixes.

For detailed migration guidance, see [Upgrading to CSLA 10](docs/Upgrading%20to%20CSLA%2010.md).

## CSLA .NET version 10.3.1 release

A maintenance release with business object fixes.

### Changes

**Business Objects**

* [#5217](https://github.com/MarimerLLC/csla/issues/5217) Two threads using a business type for the first time no longer deadlock when one thread runs the type's static initializer (which registers its properties) while the other creates an instance or reads the type's registered properties. CSLA now runs a type's static initializers before taking any of its own locks. `FieldDataManager.ForceStaticFieldInit` takes no lock and runs the static constructor of the type and each base type, including types with no static fields; open generic types are skipped instead of throwing ([#5219](https://github.com/MarimerLLC/csla/pull/5219))
* [#5218](https://github.com/MarimerLLC/csla/issues/5218) `WaitForIdle` no longer misses the last `BusyChanged` and then times out on an object that is already idle. Busy state changes and `BusyChanged` subscriptions are now ordered correctly across threads, and `WaitForIdle` re-checks `IsBusy` periodically as a backstop. Also fixed: the `BusyChanged` handler used by `WaitForIdle` could end the process with an unhandled exception when the caller changed a child list right after the wait returned ([#5221](https://github.com/MarimerLLC/csla/pull/5221))
* [#5223](https://github.com/MarimerLLC/csla/issues/5223) `PropertyInfoManager.GetRegisteredProperties` and `GetRegisteredProperty` no longer return a partial list while another thread is still running the type's static initializer. Until the type's property list is locked, they now run or wait for the type's static initializers before copying the list, without holding any CSLA lock ([#5225](https://github.com/MarimerLLC/csla/pull/5225))

## CSLA .NET version 10.3.0 release

A maintenance release with source generator, data portal, and business object fixes and security updates. Version 10.2.1 was planned as a security patch but was never published; its change is included here. The full list of changes in this release can be found in the [GitHub compare view](https://github.com/MarimerLLC/csla/compare/v10.2.0...v10.3.0).

### Upgrade Notes

To fix vulnerable transitive dependencies ([#5192](https://github.com/MarimerLLC/csla/issues/5192)), some CSLA packages now depend on newer patch versions of Microsoft packages:

| CSLA package | Target frameworks | Now requires |
|---|---|---|
| `Csla.Blazor` | net10.0 | `Microsoft.AspNetCore.Components`, `.Web` and `.Authorization` 10.0.16, and through them `Microsoft.Extensions.*` 10.0.16 (for example `Configuration`, `Configuration.Binder`, `DependencyInjection`, `Options`, `Logging.Abstractions`) |
| `Csla.Blazor.WebAssembly` | net10.0 | `Microsoft.AspNetCore.Components.WebAssembly` 10.0.16, and through it `Microsoft.Extensions.*` 10.0.16 (including `Configuration.Json`) |
| `Csla.Blazor.WebAssembly` | net8.0, net9.0, net10.0 | `System.Net.Http.Json` and `System.Text.Json` 10.0.16 |
| `Csla.Channels.Wcf` | net8.0, net9.0, net10.0 | `Microsoft.Bcl.Cryptography` 10.0.16; `Microsoft.AspNetCore.WebUtilities` 2.3.15 (net8.0, net9.0) or 10.0.16 (net10.0) |

If your project references one of these packages directly at a lower version, for example `Microsoft.Extensions.Configuration` 10.0.0, restore fails with `NU1605: Detected package downgrade`. To fix it, raise your reference to at least the version above, or remove it and let CSLA bring in the package. See [Upgrading to CSLA 10](docs/Upgrading%20to%20CSLA%2010.md#minimum-package-versions-from-1030-security-updates) for an example.

These advisories also cover the .NET and ASP.NET Core runtimes, so deploy server and desktop apps on the .NET 10.0.16 runtime or later. Updating the CSLA packages doesn't patch the runtime your app runs on.

### Changes

**Source Generators**

* [#5042](https://github.com/MarimerLLC/csla/issues/5042) `[CslaImplementProperties]` and `[CslaImplementPropertiesInterface<T>]` keep the type parameters of a generic class (`partial class PersonBase<T>`), so its partial properties are implemented, and properties typed as a type parameter (`T`, `T?`, `T[]`) get that type ([#5044](https://github.com/MarimerLLC/csla/pull/5044))
  * Generated file names include the namespace, the containing types and the generic arity (`Sales.Order.g.cs`, `Foo-1.g.cs`). Classes with the same name in different namespaces, or `Foo` and `Foo<T>`, no longer collide. Before, the collision made the generator fail and produce nothing for the whole project ([#5173](https://github.com/MarimerLLC/csla/discussions/5173))
  * Classes nested in other types are generated inside partial declarations of those types
  * The `GetProperty`/`SetProperty`/`LoadProperty`/`ReadProperty` methods are chosen from the nearest CSLA base class, found through any intermediate base classes, instead of only the direct base class's name. A class with no CSLA base class gets nothing generated
  * `[CslaImplementPropertiesInterface<T>]` works with an interface declared in another file
  * `[AutoSerializable]` keeps the type parameters of a generic type, or one nested in a generic type, and serializes members typed as a type parameter with that type

**Data Portal**

* [#5155](https://github.com/MarimerLLC/csla/issues/5155) Saving, deleting or executing an `[ObjectFactory]` object through a remote data portal no longer fails on the client with `Factory type or assembly could not be loaded` when the client doesn't reference the factory assembly. This regression shipped in 10.0.0 through 10.2.0. With the local data portal, a missing factory type on save, delete or execute now surfaces as a `DataPortalException`, the same as fetch and create ([#5160](https://github.com/MarimerLLC/csla/pull/5160))

**Business Objects**

* [#5188](https://github.com/MarimerLLC/csla/issues/5188) `SaveAndMergeAsync()` on a `BusinessDocumentBase<T, C>` (and view models saving a document) now merges the document's items into the caller's instance: inserted items get their saved values and identities, deleted items are removed from the deleted list, and the document is no longer dirty afterwards, so the next save no longer inserts a duplicate row or deletes a row that no longer exists ([#5194](https://github.com/MarimerLLC/csla/pull/5194))

**Testing**

* [#5196](https://github.com/MarimerLLC/csla/issues/5196) A `CslaTestHost` created inside an async method, such as an async test initialize method, `IAsyncLifetime.InitializeAsync` or an async helper, runs as the principal configured with `AsUser` or `AsPrincipal`. Before, the principal was lost when the method returned, so the host ran as an empty, unauthenticated user and data portal calls failed authorization with a `SecurityException`. `CslaTestContextManager` now seeds the configured principal into each async flow that has none; a user the test sets explicitly is still kept ([#5197](https://github.com/MarimerLLC/csla/pull/5197))

**Security and Dependencies**

* [#4982](https://github.com/MarimerLLC/csla/issues/4982) Reference patched `System.Security.Cryptography.Xml` versions in `Csla.Channels.Wcf` (8.0.5, 9.0.22 and 10.0.14) for CVE-2026-96958, CVE-2026-96959 and CVE-2026-96960, high severity .NET denial of service vulnerabilities ([#4984](https://github.com/MarimerLLC/csla/pull/4984))
* [#5192](https://github.com/MarimerLLC/csla/issues/5192) Update dependencies that had known vulnerabilities ([#5193](https://github.com/MarimerLLC/csla/pull/5193)); see [Upgrade Notes](#upgrade-notes) for the effect on your projects
  * `Csla.Blazor` and `Csla.Blazor.WebAssembly` (net10.0): `Microsoft.AspNetCore.Components*` 10.0.0 → 10.0.16, which removes `Microsoft.Extensions.Validation` 10.0.0 ([CVE-2026-136568](https://github.com/advisories/GHSA-rqwp-67g9-2w53), high severity ASP.NET Core denial of service)
  * `Csla.Blazor.WebAssembly`: `System.Net.Http.Json` 10.0.0 → 10.0.16, which removes `System.Text.Json` 10.0.0 on net8.0 and net9.0 ([CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), high severity .NET denial of service)
  * `Csla.Channels.Wcf`: reference patched `Microsoft.Bcl.Cryptography` 10.0.16 ([CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)) and `Microsoft.AspNetCore.WebUtilities` 2.3.15 / 10.0.16 ([CVE-2026-118750](https://github.com/advisories/GHSA-6527-9fp8-r4x6), moderate severity ASP.NET Core denial of service) directly, because the current CoreWCF and `Microsoft.IdentityModel.Tokens` releases still depend on the vulnerable versions

## CSLA .NET version 10.2.0 release

The full list of changes in this release can be found in the [GitHub compare view](https://github.com/MarimerLLC/csla/compare/v10.1.0...v10.2.0).

### Highlights

**New Csla.Avalonia package** ([#4880](https://github.com/MarimerLLC/csla/issues/4880), [#4887](https://github.com/MarimerLLC/csla/pull/4887))

New `Csla.Avalonia` NuGet package bringing the CSLA XAML UI helpers to [Avalonia](https://avaloniaui.net). The package builds from the same `Csla.Xaml.Shared` code used by the WPF and MAUI packages, so `PropertyInfo`, `PropertyStatus`, `ObjectStatus`, `CslaDataProvider`, `ViewModel<T>`, and the related converters and behaviors are available to an Avalonia app, including broken rule display and authorization-driven enable/disable. A new `Samples/AvaloniaExample` solution demonstrates the pattern end to end. `Csla.Avalonia` ships alongside the other framework packages as of [#4906](https://github.com/MarimerLLC/csla/pull/4906).

**New Csla.Testing package** ([#1225](https://github.com/MarimerLLC/csla/issues/1225), [#4882](https://github.com/MarimerLLC/csla/issues/4882))

New `Csla.Testing` NuGet package, a home for supporting code that helps people write unit tests against their CSLA business code: business classes, business rules, authorization rules, and related types. The package is intended for use in test projects only; it is not required by, and is not intended for use in, production application code. This change stands up the project, packaging, and documentation. The helper types themselves are being added on top of this foundation. See [Csla.Testing](docs/Csla-Testing.md) for details.

**Test host and `AddCslaTesting` API** ([#4883](https://github.com/MarimerLLC/csla/issues/4883))

`Csla.Testing` now provides a supported way to stand up CSLA in a unit test. `CslaTestHost` is a self-contained, disposable host that owns a configured service provider and hands back an `ApplicationContext`, an `IDataPortal<T>`, or an `IChildDataPortal<T>`; a fluent builder configures CSLA options, registers services such as fakes for your own dependencies, and sets the principal the test runs as. For a test that owns its own `IServiceCollection`, `AddCslaTesting` adds just the supporting services CSLA needs — a hosting environment, logging, and a context manager — and is purely additive, leaving the `AddCsla` call to you. The principal is configured declaratively, so it works through either entry point, and the context manager holds its state per async flow rather than in static fields, so tests are not forced to run serially. Neither API depends on a test framework. See [Csla.Testing](docs/Csla-Testing.md) for details.

**Rule testing helpers** ([#1225](https://github.com/MarimerLLC/csla/issues/1225))

The `Csla.Testing.Rules` namespace adds `BusinessRuleTester` and `AuthorizationRuleTester`, fluent helpers that execute a single rule in isolation and return a result object to assert against. A single `ExecuteAsync` method runs synchronous and asynchronous rules alike, so a test no longer has to branch on whether the rule implements `IBusinessRule` or `IBusinessRuleAsync` (or `IAuthorizationRule` or `IAuthorizationRuleAsync`), and no hand-written `ApplicationContext` bootstrap is needed. Input values, the target object, the execution context mode, the principal, and CSLA options or services the rule resolves can all be configured through the builder. Also makes the `AuthorizationContext` constructor that accepts criteria public, so a rule that reads `Criteria` can be tested. See [Csla.Testing](docs/Csla-Testing.md) for details.

### Changes

**Data Portal**

* [#4865](https://github.com/MarimerLLC/csla/issues/4865) Support custom serializers for data portal criteria objects ([#4890](https://github.com/MarimerLLC/csla/pull/4890))
* [#1707](https://github.com/MarimerLLC/csla/issues/1707) Support multiple criteria parameters and method-level `[Inject]` in the `ObjectFactory` data portal ([#4868](https://github.com/MarimerLLC/csla/pull/4868))

**Business Object Model**

* [#4861](https://github.com/MarimerLLC/csla/issues/4861) Allow a `null` key value in `NameValueListBase` ([#4862](https://github.com/MarimerLLC/csla/pull/4862))

**Performance**

* [#4272](https://github.com/MarimerLLC/csla/issues/4272) Improve `Clone` performance; adds `ISerializationCloner` and reduces allocations in `ObjectCloner` and `MobileFormatter` ([#4863](https://github.com/MarimerLLC/csla/pull/4863))

**Testing**

* [#4882](https://github.com/MarimerLLC/csla/issues/4882) Add `Csla.Testing.Rules.RuleCache` to reset the per-type business and authorization rule caches between tests ([#4886](https://github.com/MarimerLLC/csla/pull/4886))

**Bug Fixes**

* [#4879](https://github.com/MarimerLLC/csla/issues/4879) `ObjectAdapter` handles null property values and skips `[Browsable(false)]` properties ([#4889](https://github.com/MarimerLLC/csla/pull/4889))

**Security and Dependencies**

* [#4904](https://github.com/MarimerLLC/csla/pull/4904) Reference a patched `System.Security.Cryptography.Xml` in `Csla.Channels.Wcf`
* [#4907](https://github.com/MarimerLLC/csla/issues/4907) Remove the vulnerable `Microsoft.Build.Tasks.Git` reference from `Csla.Web.Mvc` ([#4908](https://github.com/MarimerLLC/csla/pull/4908))
* [#4870](https://github.com/MarimerLLC/csla/pull/4870) Bump `CoreWCF.Primitives` from 1.8.0 to 1.8.1
* [#4874](https://github.com/MarimerLLC/csla/pull/4874) Update `Microsoft.Extensions.DependencyInjection` package references for the netstandard and net4x targets

**Code Quality**

* [#4894](https://github.com/MarimerLLC/csla/issues/4894) Migrate the test suite off the `TestDIContext` shims ([#4895](https://github.com/MarimerLLC/csla/pull/4895)) and remove them ([#4896](https://github.com/MarimerLLC/csla/issues/4896), [#4897](https://github.com/MarimerLLC/csla/pull/4897))
* [#4898](https://github.com/MarimerLLC/csla/issues/4898) Clarify that `IMobileObjectMetastate` carries non-public state ([#4901](https://github.com/MarimerLLC/csla/pull/4901))
* [#4899](https://github.com/MarimerLLC/csla/issues/4899) Recover the orphaned `MobileObjectMetastate` tests ([#4900](https://github.com/MarimerLLC/csla/pull/4900))
* [#4856](https://github.com/MarimerLLC/csla/issues/4856) Add regression tests for the `Required` rule on value type properties ([#4892](https://github.com/MarimerLLC/csla/pull/4892))
* [#4902](https://github.com/MarimerLLC/csla/issues/4902) Remove orphaned `packages.config` files from the samples ([#4903](https://github.com/MarimerLLC/csla/pull/4903))
* [#4859](https://github.com/MarimerLLC/csla/pull/4859) ProjectTracker: lift `TimeStamp` into intermediate base classes
* [#4931](https://github.com/MarimerLLC/csla/pull/4931) Update the samples to the CSLA 10.2.0 packages

**Build and Release**

* [#4923](https://github.com/MarimerLLC/csla/issues/4923) Build and ship `Csla.Maui` for 10.2.0 ([#4926](https://github.com/MarimerLLC/csla/pull/4926), [#4927](https://github.com/MarimerLLC/csla/issues/4927), [#4928](https://github.com/MarimerLLC/csla/pull/4928))
* [#4909](https://github.com/MarimerLLC/csla/issues/4909) Publish NuGet packages using NuGet trusted publishing (OIDC) instead of a stored API key ([#4910](https://github.com/MarimerLLC/csla/pull/4910)), gated by an approval-required `nuget-release` environment ([#4919](https://github.com/MarimerLLC/csla/issues/4919), [#4921](https://github.com/MarimerLLC/csla/pull/4921))
* [#4914](https://github.com/MarimerLLC/csla/issues/4914) Add the `v10.x` maintenance branch to CI and to the public release branches ([#4916](https://github.com/MarimerLLC/csla/pull/4916))
* [#4911](https://github.com/MarimerLLC/csla/issues/4911) Add a script to unlist old prerelease packages on nuget.org ([#4912](https://github.com/MarimerLLC/csla/pull/4912))

### Contributors

* [@rockfordlhotka](https://github.com/rockfordlhotka)
* [@mjdingman](https://github.com/mjdingman)
* [@gem4511](https://github.com/gem4511)
* [@b-higginbotham](https://github.com/b-higginbotham)
* [@luizfbicalho](https://github.com/luizfbicalho)
* [@StefanOssendorf](https://github.com/StefanOssendorf)
* [@Bowman74](https://github.com/Bowman74)

## CSLA .NET version 10.1.0 release

The full list of changes in this release can be found in the [GitHub compare view](https://github.com/MarimerLLC/csla/compare/v10.0.0...v10.1.0).

### Highlights

**New BusinessDocumentBase type** ([#1830](https://github.com/MarimerLLC/csla/issues/1830))

New `BusinessDocumentBase<T,C>` class that combines the features of `BusinessBase` and `BusinessListBase` in a single type. This allows you to create an editable business object that has properties _and also_ contains a list of child objects, without needing a separate class for the child list. The `[CslaImplementProperties]` source generator has been updated to support this new base type. The ProjectTracker sample has been updated to demonstrate the new pattern.

**New WCF data portal channel** ([#4851](https://github.com/MarimerLLC/csla/pull/4851))

New `Csla.Channels.Wcf` NuGet package providing a WCF data portal channel. Uses classic WCF (`System.ServiceModel`) for .NET Framework applications and CoreWCF for modern .NET applications. Supports both client and server side, including routing tag-based operation dispatch. Similar in structure to the existing HTTP, gRPC, and RabbitMQ channels.

**Data portal source generator** ([#4359](https://github.com/MarimerLLC/csla/issues/4359), [#4816](https://github.com/MarimerLLC/csla/pull/4816))

New source generator for data portal operation dispatch, improving performance and trimming support.

### Changes

**Data Portal**

* [#4616](https://github.com/MarimerLLC/csla/issues/4616) Make legacy `DataPortal_XYZ` method resolution optional ([#4829](https://github.com/MarimerLLC/csla/pull/4829))
* [#4817](https://github.com/MarimerLLC/csla/pull/4817) Flow operation names from client to server
* [#4823](https://github.com/MarimerLLC/csla/pull/4823) Support keyed DI services in data portal parameter injection
* [#4825](https://github.com/MarimerLLC/csla/pull/4825) Refactor portal error handling, add integration tests
* [#4849](https://github.com/MarimerLLC/csla/pull/4849) Update gRPC and RabbitMQ deserialization
* [#4844](https://github.com/MarimerLLC/csla/pull/4844) Remove `DataPortalAsyncRequest`/`Result` nested classes

**Rules Engine**

* [#4649](https://github.com/MarimerLLC/csla/issues/4649) Thread-safe broken rules collection ([#4819](https://github.com/MarimerLLC/csla/pull/4819))

**Blazor**

* [#4565](https://github.com/MarimerLLC/csla/issues/4565) Abstract out session store from `SessionManager` ([#4832](https://github.com/MarimerLLC/csla/pull/4832))

**Bug Fixes**

* [#4852](https://github.com/MarimerLLC/csla/issues/4852) Fix task conversion for data portal operations ([#4854](https://github.com/MarimerLLC/csla/pull/4854))
* [#4841](https://github.com/MarimerLLC/csla/issues/4841) Fix `DataPortalServerRoutingTagAttribute` ([#4847](https://github.com/MarimerLLC/csla/pull/4847))
* [#4821](https://github.com/MarimerLLC/csla/pull/4821) Fix `EditLevelMismatch` when cloning object graphs during edit sessions

**Code Quality**

* [#3214](https://github.com/MarimerLLC/csla/issues/3214) Add `[StringSyntax]` attribute to `RegExMatch` for IDE regex highlighting ([#4827](https://github.com/MarimerLLC/csla/pull/4827))
* [#4842](https://github.com/MarimerLLC/csla/pull/4842) Replace duplicate dictionary lookups with `TryGetValue` and cached locals
* [#4843](https://github.com/MarimerLLC/csla/pull/4843) Null-coalescing assignment cleanup
* [#4845](https://github.com/MarimerLLC/csla/pull/4845) Update Polyfill and use char-based string join
* [#4812](https://github.com/MarimerLLC/csla/pull/4812) Fix documentation warnings and improve portability
* [#4822](https://github.com/MarimerLLC/csla/pull/4822) Clarify `MobileFormatter` collection type limitations in docs
* [#4820](https://github.com/MarimerLLC/csla/pull/4820) Migrate database tests from SQL Server to SQLite

### Contributors

* [@rockfordlhotka](https://github.com/rockfordlhotka)
* [@StefanOssendorf](https://github.com/StefanOssendorf)
* [@SimonCropp](https://github.com/SimonCropp)
* [@Bowman74](https://github.com/Bowman74)
* [@b-higginbotham](https://github.com/b-higginbotham)
* [@joshhanson314](https://github.com/joshhanson314)
* [@luizfbicalho](https://github.com/luizfbicalho)

## CSLA .NET version 10.0.0 release

CSLA 10 is a substantial update to CSLA .NET, adding support for .NET 10 and including many enhancements and bug fixes.

### Highlights

**Platform Updates**
* Add support for .NET 10
* Supports .NET Framework 4.6.2+

**Nullable Reference Types (NRT)**
* Full nullable reference type support throughout the entire codebase
* Improved API clarity with explicit nullability annotations
* Note: Assigning CSLA properties in constructors is no longer supported due to NRT changes

**Observability**
* New OpenTelemetry instrumentation for data portal operations
* Metrics for total calls, completed calls, failed calls, and call duration
* Integration with Prometheus, Grafana, Azure Monitor, and .NET Aspire dashboards

**Rules Engine Enhancements**
* New `IUnhandledAsyncRuleExceptionHandler` interface for handling exceptions in async rules
* New `RuleContextModes` enum for fine-grained control over when rules execute
* Option to disable DataAnnotations scanning for improved performance

**Data Portal Improvements**
* `IDataPortal` and `IChildDataPortal` now return `ICslaObject` for improved trimming support
* Binary serialization for metastate data (improved performance)
* New `IMobileObjectMetastate` interface for custom serializer implementations
* Principal caching removed for better multi-threaded behavior

**Extensibility**
* Virtual `Deserialized()` method for custom post-deserialization logic
* `IDataErrorInfo` and `INotifyDataErrorInfo` now provide virtual methods for customization
* `InjectAttribute.AllowNull` property for optional service injection
* `RevalidatingInterceptor` now supports skipping validation during Delete operations

**Other Enhancements**
* `TransactionIsolationLevel.Snapshot` support
* `FriendlyName` property on XAML `PropertyInfo` component
* `ViewModel<T>.SaveAsync` and `CslaDataProvider.Refresh` now return `Task` instead of `async void`

### Breaking Changes

This is a major release with several breaking changes. Please review the [Upgrading to CSLA 10](docs/Upgrading%20to%20CSLA%2010.md) document for detailed migration guidance.

Key breaking changes include:
* Cannot assign CSLA properties in constructors
* `IDataPortal`/`IChildDataPortal` interface changes
* `RevalidatingInterceptor` constructor changes
* Various API changes for nullable reference type support
* `Csla.Server.DataPortal` and `Csla.Rules.BusinessRules` constructor changes

### Supported Platforms

* .NET 8 through 10
* .NET Framework 4.6.2 through 4.8
* Blazor (Server, WebAssembly, Auto)
* MAUI
* ASP.NET Core MVC, Razor Pages, Web API
* Windows Forms, WPF
* ASP.NET MVC 5, WebForms

Also expected to work on:

* Uno Platform
* Avalonia

### Change List

* https://github.com/MarimerLLC/csla/compare/v9.1.1...v10.0.0

### Contributors

* [@rockfordlhotka](https://github.com/rockfordlhotka)
* [@StefanOssendorf](https://github.com/StefanOssendorf)
* [@SimonCropp](https://github.com/SimonCropp)
* [@Bowman74](https://github.com/Bowman74)
* [@xal1983](https://github.com/xal1983)
* [@Youssef1313](https://github.com/Youssef1313)

Thank you all for your contributions!
