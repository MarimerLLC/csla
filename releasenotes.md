# CSLA 11 releases

CSLA 11 is the next major version of CSLA .NET, adding support for .NET 11 and removing support for .NET 8 and .NET 9. It is currently in development on the `main` branch.

Release notes for CSLA 10 are maintained on the [v10.x branch](https://github.com/MarimerLLC/csla/blob/v10.x/releasenotes.md), which is the maintenance branch for version 10.

## CSLA .NET version 11.0.0 release

CSLA 11 includes all of the changes released in CSLA 10.2.0. The full list of changes made since that release can be found in the [GitHub compare view](https://github.com/MarimerLLC/csla/compare/v10.2.0...main).

### Highlights

**Platform Updates** ([#4699](https://github.com/MarimerLLC/csla/issues/4699), [#4348](https://github.com/MarimerLLC/csla/issues/4348), [#4581](https://github.com/MarimerLLC/csla/issues/4581), [#4922](https://github.com/MarimerLLC/csla/pull/4922))

* Add support for .NET 11
* Remove support for .NET 8 and .NET 9, which Microsoft stops supporting in November 2026
* `netstandard2.0` and .NET Framework 4.6.2 through 4.8 targets are unchanged
* `Csla.Maui` targets `net11.0-android`, `net11.0-ios`, `net11.0-maccatalyst`, and `net11.0-windows` alongside the .NET 10 targets

**Source generators bundled in the Csla package** ([#4359](https://github.com/MarimerLLC/csla/issues/4359), [#4925](https://github.com/MarimerLLC/csla/pull/4925))

The CSLA source generators now ship inside the `Csla` NuGet package and run automatically in any C# project that references `Csla`. There is no separate generator package to install.

* The `[CslaImplementProperties]`, `[CslaImplementPropertiesInterface<T>]` and `[CslaIgnoreProperty]` attributes are now part of `Csla.dll`.
* For every `partial` class that declares data portal operation methods (`[Create]`, `[Fetch]`, `[Insert]`, `[Update]`, `[Execute]`, `[Delete]`, `[DeleteSelf]` and the child equivalents), the generator emits an internal nested `IDataPortalOperations` interface that names each operation method, plus implementations of `IDataPortalOperationMapping` and `IDataPortalOperationNamedMapping` for concrete classes. The data portal then calls operation methods directly instead of using reflection, and IDEs, analyzers and the trimmer see private operation methods as used.
* Business classes with data portal operation methods should be declared `partial`. Analyzer **CSLA0024** reports classes (or containing types) that are not partial and provides a code fix that adds the `partial` modifier. Non-partial classes continue to work through reflection.

**Strongly typed data portal extension methods** ([#4359](https://github.com/MarimerLLC/csla/issues/4359), [#4925](https://github.com/MarimerLLC/csla/pull/4925))

Add `[DataPortalExtensions]` to a business class to generate strongly typed extension methods on `IDataPortal<T>` and `IChildDataPortal<T>` for its `[Create]`, `[Fetch]`, `[Execute]`, `[Delete]`, `[CreateChild]` and `[FetchChild]` methods, in both async and sync forms:

```csharp
[DataPortalExtensions(Prefix = "Portal")]
public partial class PersonEdit : BusinessBase<PersonEdit>
{
  [Fetch]
  private async Task Fetch(int id, [Inject] IPersonDal dal) { ... }
}

var person = await portal.PortalFetchAsync(42);
```

* Generated methods take only the criteria parameters (`[Inject]` parameters are omitted), and pass the pre-computed operation name and `[RunLocal]` setting to the data portal, so the client no longer searches for the operation method using reflection.
* Because `IDataPortal<T>` instance methods such as `FetchAsync` take precedence over extension methods, a generated name that matches one is not generated and is reported as a warning. Use `Prefix` to give the generated methods distinct names.
* Add `[assembly: DataPortalExtensions]` to generate extension methods for every business class in the assembly that can have them (non-abstract, non-generic classes that implement `ICslaObject` and are accessible outside their containing type). A `Prefix` on a class attribute takes precedence over the assembly `Prefix`.
* Use `[NoDataPortalExtension]` to exclude a class or an operation method.
* MSBuild properties control the generated names and forms:

  ```xml
  <PropertyGroup>
    <!-- Generate extensions for sync methods (default true) -->
    <CslaGenerateSyncDataPortalExtensions>false</CslaGenerateSyncDataPortalExtensions>
    <!-- Suffix of the async method names (default Async); none for no suffix -->
    <CslaDataPortalExtensionsAsyncSuffix>none</CslaDataPortalExtensionsAsyncSuffix>
  </PropertyGroup>
  ```

  With no async suffix, the sync methods would have the same names as the async methods, so they are not generated.
* The `CSLADP002` to `CSLADP011` diagnostics, about operation methods that share an operation name and about extension methods that are not generated, are reported by analyzers rather than by the source generators, so they can be suppressed in source. They are described in the [analyzer documentation](docs/analyzers/index.md#data-portal-generator-diagnostics).
* Custom or mock `IDataPortal<T>` implementations continue to work; the generated methods fall back to the existing `params object[]` methods.
* Analyzer **CSLA0025** suggests using the generated extension methods instead of calling `IDataPortal<T>` methods with untyped criteria, including calls in Razor (`.razor`, `.cshtml`) files and calls for business classes declared in a referenced assembly, and provides a code fix that replaces the call.

The data portal extension generator and the CSLA0025 analyzer are adapted from [Csla.DataPortalExtensions](https://github.com/StefanOssendorf/Csla.DataPortalExtensions) by [Stefan Ossendorf](https://github.com/StefanOssendorf), used under the MIT License. Thank you, Stefan!

**Attribute-only data portal operations** ([#4828](https://github.com/MarimerLLC/csla/issues/4828), [#4943](https://github.com/MarimerLLC/csla/pull/4943))

The data portal no longer finds operation methods by name (`DataPortal_Fetch`, `Child_Update`, and so on). Only methods marked with an operation attribute are invoked. Matching by name could call an unrelated method that happened to have an operation name ([#4595](https://github.com/MarimerLLC/csla/issues/4595)). See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md) for migration guidance.

**Not-null managed properties** ([#5047](https://github.com/MarimerLLC/csla/issues/5047), [#5049](https://github.com/MarimerLLC/csla/pull/5049), [#5050](https://github.com/MarimerLLC/csla/pull/5050), [#5051](https://github.com/MarimerLLC/csla/pull/5051), [#5052](https://github.com/MarimerLLC/csla/pull/5052), [#5053](https://github.com/MarimerLLC/csla/pull/5053), [#5067](https://github.com/MarimerLLC/csla/pull/5067))

A property registered with `RegisterNotNullProperty` has a `NotNullPropertyInfo<T>`, and its typed `GetProperty` and `ReadProperty` return `T` instead of `T?`, so getters need no `!`. CSLA makes sure the property holds a value: a null write throws `ArgumentNullException` (a `string` stores `string.Empty` instead), and the data portal checks the property when it completes an object.

```csharp
public static readonly NotNullPropertyInfo<LineItemList> LineItemsProperty =
  RegisterNotNullProperty<LineItemList>(nameof(LineItems));
public LineItemList LineItems => GetProperty(LineItemsProperty);

[Create]
private void Create([Inject] IChildDataPortal<LineItemList> itemsPortal)
{
  LoadProperty(LineItemsProperty, itemsPortal.CreateChild());
  BusinessRules.CheckRules();
}
```

* In projects with nullable annotations enabled, `[CslaImplementProperties]` and `[CslaImplementPropertiesInterface<T>]` register non-nullable properties as not-null properties. Set the `CslaGenerateNotNullProperties` build property to `false` to keep the CSLA 10 output.
* Analyzers **CSLA0032** to **CSLA0036** report mistakes at build time, such as an operation that doesn't load a not-null property. **CSLA0037** and **CSLA0038** suggest migrating `PropertyInfo<T>` registrations, with code fixes.
* `NotNullInvariant.GetUnsatisfiedProperties` and `NotNullInvariant.Verify` check any object, and `ObjectFactory.VerifyNotNullInvariant` checks the objects a factory builds by hand.
* See [Nullable reference types and CSLA properties](docs/Nullable-Reference-Types.md) for the rules, the guarantee and its scope, and when to declare a property nullable instead, and [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#not-null-managed-properties) for what changes when you upgrade.

Proposed by [Stefan Ossendorf](https://github.com/StefanOssendorf). Thank you, Stefan!

**Common view model base type** ([#1766](https://github.com/MarimerLLC/csla/issues/1766))

The new `Csla.Mvvm.ViewModel<T>` in the `Csla` package has the view model behavior that was implemented separately for Blazor, WPF, MAUI and Avalonia. The existing `Csla.Blazor.ViewModel<T>` and `Csla.Xaml.ViewModelBase<T>` types build on it, so all view models handle errors, object lifetime and authorization the same way. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#common-cslamvvmviewmodelt-base-type).

### Changes

**Data Portal**

* [#4359](https://github.com/MarimerLLC/csla/issues/4359) Call data portal operation methods explicitly instead of through reflection, using source generators bundled in the `Csla` package ([#4925](https://github.com/MarimerLLC/csla/pull/4925))
* [#4828](https://github.com/MarimerLLC/csla/issues/4828) Remove the data portal's fallback of finding operation methods by name; only methods with an operation attribute are invoked ([#4943](https://github.com/MarimerLLC/csla/pull/4943))
* [#4780](https://github.com/MarimerLLC/csla/issues/4780) Resolve transaction settings when the transaction is created, and add `ITransactionScopeFactory` to control how the data portal creates `TransactionScope` instances ([#4949](https://github.com/MarimerLLC/csla/pull/4949))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) The data portal checks not-null properties at the end of Create, Fetch, Execute and Update and at the start of Update, for root objects and for objects that go through the child data portal, and throws `InvalidOperationException` naming the type and every property that is still null. A command's Create isn't checked. Add `NotNullInvariant.GetUnsatisfiedProperties`, `NotNullInvariant.Verify` and `ObjectFactory.VerifyNotNullInvariant` to check objects the data portal doesn't see ([#5049](https://github.com/MarimerLLC/csla/pull/5049))

**Data Access**

* [#4975](https://github.com/MarimerLLC/csla/issues/4975) `SafeDataReader` has async members: `ReadAsync`, `NextResultAsync`, `CloseAsync`, `IsDBNullAsync`, `GetFieldValueAsync<T>`, null-safe getters such as `GetStringAsync` and `GetInt32Async`, and `DisposeAsync` ([#4976](https://github.com/MarimerLLC/csla/pull/4976))
* `Csla.Data.SqlClient` references `Microsoft.Data.SqlClient` 8.0.0 (was 5.2.2) and no longer references `Azure.Identity` ([#5096](https://github.com/MarimerLLC/csla/pull/5096), [#5138](https://github.com/MarimerLLC/csla/pull/5138))
* The .NET 11 targets use the .NET 11 versions of their package dependencies, and the .NET 10 targets use the latest .NET 10 servicing versions (10.0.15; 10.0.130 for MAUI). `Csla` no longer references the `System.Text.Json`, `System.Text.RegularExpressions` and `System.ComponentModel.Annotations` packages on .NET 10 and 11, which include them, and `Csla.Channels.Wcf` references the `Microsoft.AspNetCore.WebUtilities` and `System.Security.Cryptography.Xml` versions that match each target framework ([#5147](https://github.com/MarimerLLC/csla/pull/5147), [#5148](https://github.com/MarimerLLC/csla/pull/5148))
* Package dependency updates: `RabbitMQ.Client` 7.3.0 (`Csla.Channels.RabbitMq`), `Google.Protobuf` 3.36.2 and `Grpc.Net.Client` 2.85.0 (`Csla.Channels.Grpc`), `Avalonia` 12.2.0 (`Csla.Xaml.Avalonia`), `System.ServiceModel.Http` and `System.ServiceModel.Primitives` 10.1.0 (`Csla.Channels.Wcf`), `System.Data.SqlClient` 4.9.1 (`Csla.Data.SqlClient.Fx`), `Newtonsoft.Json` 13.0.4 (`Csla.Web.Mvc5`), and `System.Text.Json` 8.0.6 and `System.Diagnostics.DiagnosticSource` 8.0.1 for the `netstandard2.0` and .NET Framework targets of `Csla` ([#5068](https://github.com/MarimerLLC/csla/pull/5068), [#5081](https://github.com/MarimerLLC/csla/pull/5081), [#5107](https://github.com/MarimerLLC/csla/pull/5107), [#5116](https://github.com/MarimerLLC/csla/pull/5116), [#5127](https://github.com/MarimerLLC/csla/pull/5127), [#5128](https://github.com/MarimerLLC/csla/pull/5128), [#5133](https://github.com/MarimerLLC/csla/pull/5133), [#5139](https://github.com/MarimerLLC/csla/pull/5139), [#5146](https://github.com/MarimerLLC/csla/pull/5146))

**Properties**

* [#4201](https://github.com/MarimerLLC/csla/issues/4201) Add `[CalculatedProperty]` for managed properties whose value is calculated by business rules: the value is not serialized, changing it never marks the object dirty, and its rules run again after deserialization. Analyzers **CSLA0026** (calculated properties should have no setter or a private setter) and **CSLA0027** (calculated properties are only supported in `BusinessBase` types) check its use. A `[DoNotSerialize]` property that holds an object value (such as a `MobileList<T>` or a child object) is no longer serialized; before, only values of native types were skipped. `[DoNotSerialize]` values also stay excluded after `CancelEdit`, which used to make them serializable again ([#4994](https://github.com/MarimerLLC/csla/pull/4994))
* [#5019](https://github.com/MarimerLLC/csla/issues/5019) Properties generated for `[CslaImplementProperties]` and `[CslaImplementPropertiesInterface<T>]` are no longer wrapped in `#pragma warning disable CSLA0007`, so CSLA0007 checks them like hand-written properties ([#5022](https://github.com/MarimerLLC/csla/pull/5022))
* [#5025](https://github.com/MarimerLLC/csla/issues/5025) `[CslaImplementProperties]` and `[CslaImplementPropertiesInterface<T>]` generate properties for classes that inherit `BusinessBase`, `BusinessDocumentBase`, `ReadOnlyBase` or `CommandBase` through an intermediate base class; before, nothing was generated unless the direct base class's name contained one of those names. A class that doesn't inherit one of them gets no properties generated, even if its base class has a similar name, and analyzer CSLA0030 now reports this for both attributes. Generated getters no longer apply the null-forgiving operator (`!`) to value types ([#5028](https://github.com/MarimerLLC/csla/pull/5028))
* [#5018](https://github.com/MarimerLLC/csla/issues/5018) Add `LazyGetPropertyAsync` and `LazyReadPropertyAsync` overloads to `BusinessBase` and `ReadOnlyBase` that take a `Func<Task<P>>`. The factory only runs when the value isn't loaded and isn't already loading, so a getter such as `=> LazyGetPropertyAsync(ShipmentProperty, () => portal.FetchChildAsync(Id))` no longer starts a load on every read, and needs no CSLA0007 suppression. A factory that throws, returns `null` or returns a failed task is reported through `UnhandledAsyncException`, and the next read tries again. The overloads that take a `Task<P>` are obsolete ([#5027](https://github.com/MarimerLLC/csla/pull/5027))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) Add not-null managed properties: `NotNullPropertyInfo<T>`, `INotNullPropertyInfo` and `RegisterNotNullProperty` on `BusinessBase`, `ReadOnlyBase`, `CommandBase` and `ManagedObjectBase`. Their typed `GetProperty` and `ReadProperty` return `T`. Writing null to one of a non-`string` reference type throws `ArgumentNullException`; a not-null `string` stores null as `string.Empty` on every write path (`RuleContext.AddOutValue(property, null)` substitutes the property's default value first, so only a value still null after that becomes `string.Empty`). The delayed-load methods (`LazyGetProperty`, `LazyReadProperty`, their async forms and `LoadPropertyAsync`) throw `NotSupportedException` for a not-null property. `IPropertyInfoFactory` has three `CreateNotNull<T>` members ([#5049](https://github.com/MarimerLLC/csla/pull/5049))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) In projects with nullable annotations enabled, `[CslaImplementProperties]` and `[CslaImplementPropertiesInterface<T>]` register each non-nullable property with `RegisterNotNullProperty` (a `string` with the `string.Empty` default) and generate getters without `!`. Properties declared `T?`, with `[AllowNull]` or `[MaybeNull]`, or of an unconstrained generic type keep `RegisterProperty`. Set `CslaGenerateNotNullProperties` to `false` to keep the CSLA 10 output ([#5050](https://github.com/MarimerLLC/csla/pull/5050))

**Business Rules**

* [#3736](https://github.com/MarimerLLC/csla/issues/3736) `CheckRules()` runs each rule once as a batch, then reruns only the rules whose input values changed through rule output values. With `CascadeOnDirtyProperties`, rules that never settle throw an `InvalidOperationException` after `MaxRerunPasses` passes (default 100) instead of crashing with a `StackOverflowException`. Configure it with `AddCsla(o => o.Rules(r => r.UseBatchCheckRules(...)))`, or use `UseLegacyCheckRules()` for the CSLA 10 behavior, which is temporary ([#4990](https://github.com/MarimerLLC/csla/pull/4990))
* [#4235](https://github.com/MarimerLLC/csla/issues/4235) `CheckRules()` runs property rules in priority order across all properties, not only within each property ([#4990](https://github.com/MarimerLLC/csla/pull/4990))
* [#5014](https://github.com/MarimerLLC/csla/issues/5014) Add `IsSequential` to business rules. Set `IsSequential = true` on a `BusinessRuleAsync` (such as a rule that is async only because it reads a database) and the rules after it, for every property, wait until it completes; its result short-circuits them (`ProcessThroughPriority`, `StopProcessing`) and its output values feed the `CheckRules()` rerun, like a sync rule. Applies to `CheckRules()`, `CheckRules(property)` and `CheckObjectRules()` with the batch runner. `CheckRulesAsync()` now also returns the properties affected by the async rules it started and by the rules that ran after a sequential rule. Custom `IBusinessRuleBase` implementations must add the `IsSequential` property ([#5029](https://github.com/MarimerLLC/csla/pull/5029))
* [#4991](https://github.com/MarimerLLC/csla/issues/4991) When an async rule completes, the object reports itself idle as the last step, after `PropertyChanged`, the `IsValid` and `IsSavable` changes and `ValidationComplete`, so code after `await WaitForIdle()` or `await CheckRulesAsync()` (such as disposing a DI scope) no longer runs while completion notifications are still to come. Those continuations always run asynchronously. `IHostRules` has a new `PropertyIdle` method, and after a create, fetch or execute the data portal waits until the objects a `CommandBase` holds in managed properties are idle ([#5002](https://github.com/MarimerLLC/csla/pull/5002))
* [#5036](https://github.com/MarimerLLC/csla/issues/5036) Add `[AddsToRuleContext]` (namespace `Csla.Rules`) for helper methods that call the `Add` methods of an `IRuleContext`, such as an extension method like `context.SetOutValue(...)`. Analyzer CSLA0017 treats a call to such a method in `Execute` or `ExecuteAsync` like a call to an `Add` method, so rules that use the helper are no longer reported. New analyzer **CSLA0031** reports a method with the attribute that has no `IRuleContext` parameter, or that calls neither an `Add` method on that context nor another `[AddsToRuleContext]` method that it passes the context to ([#5037](https://github.com/MarimerLLC/csla/pull/5037))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) A rule output value of null for a not-null property of a non-`string` reference type isn't stored, and the rule gets an Error result. `RuleContext.AddOutValue(value)` throws `ArgumentNullException` for such a null, and `AddOutValue(property, null)` substitutes the property's default value, so it throws only for a property without one. A not-null `string` gets its default value from `AddOutValue(property, null)` (for example `"unknown"`), and `string.Empty` when the value is still null ([#5049](https://github.com/MarimerLLC/csla/pull/5049))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) `IRuleContext` has `GetInputValue`, `TryGetInputValue` and `AddOutValue` overloads that take a `NotNullPropertyInfo<T>`. `GetInputValue` returns `T`, `TryGetInputValue(property, out var value)` returns `true` only for a non-null value, and `AddOutValue` takes a `T`, so a rule needs no `!` or `object` casts ([#5067](https://github.com/MarimerLLC/csla/pull/5067))

**Authorization**

* [#4707](https://github.com/MarimerLLC/csla/issues/4707) XAML and Blazor view models support async authorization rules, and `HasPermission` reports a still-running async rule with an `InvalidOperationException` that points to `HasPermissionAsync` ([#4948](https://github.com/MarimerLLC/csla/pull/4948))
* [#4947](https://github.com/MarimerLLC/csla/issues/4947) `IsSavable` supports async per-type authorization rules: the object is busy while the rule runs, and the result is cached per action and user ([#4948](https://github.com/MarimerLLC/csla/pull/4948))

**View Models**

* [#1766](https://github.com/MarimerLLC/csla/issues/1766) Add `Csla.Mvvm.ViewModel<T>` as the common base for the Blazor and XAML view models

**Blazor**

* [#4977](https://github.com/MarimerLLC/csla/issues/4977) With Blazor state management on, `AddServerSideBlazor` registers a hosted background service that periodically purges expired sessions from any `ISessionStore`, configured with `PurgeExpiredSessions`, `SessionPurgeInterval` and `SessionExpiration` ([#4988](https://github.com/MarimerLLC/csla/pull/4988))
* [#4867](https://github.com/MarimerLLC/csla/issues/4867) Add the `Csla.Blazor.State.AzureTableStorage` package, an `ISessionStore` that keeps Blazor session state in Azure Table Storage. Call `UseAzureTableStorageSessionStore` after `AddServerSideBlazor` ([#4957](https://github.com/MarimerLLC/csla/pull/4957))
* [#4979](https://github.com/MarimerLLC/csla/issues/4979) Business objects restored from Blazor session state, directly in `Session` or inside `LocalContext` or `ClientContext`, are re-attached to the caller's `ApplicationContext` when their original scope is gone, so `SaveAsync` no longer throws `ObjectDisposedException` or runs in another scope ([#4993](https://github.com/MarimerLLC/csla/pull/4993))

**ASP.NET Core**

* [#4858](https://github.com/MarimerLLC/csla/issues/4858) `CslaModelBinder` binds whole editable object graphs (child objects and child lists at any depth), binds into the object passed to `TryUpdateModelAsync`, and honors `[BindNever]`, `[Bind]` and the `TryUpdateModelAsync` include list ([#4995](https://github.com/MarimerLLC/csla/pull/4995))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) `CslaModelBinder`, in ASP.NET Core and ASP.NET MVC 5, doesn't store a posted null in a not-null property of a non-`string` type; the property keeps its value, or stays unloaded on a new object, so validate such input with a business rule ([#5049](https://github.com/MarimerLLC/csla/pull/5049))

**Analyzers**

* [#4638](https://github.com/MarimerLLC/csla/issues/4638) The code fixes move from `Csla.Analyzers.dll` into a new `Csla.Analyzers.CodeFixes.dll`, and both ship in the `Csla` package. Diagnostic IDs, severities and code fixes are unchanged ([#4992](https://github.com/MarimerLLC/csla/pull/4992))
* [#4428](https://github.com/MarimerLLC/csla/issues/4428) Declare `MobileFormatter` custom serializers with `[MobileSerializer]` on a type, `[MobileSerializerFor]` on a serializer, or `[assembly: MobileSerializerRegistration]`, and register them with `MobileFormatterOptions.AddCustomSerializers(assemblies)`. CSLA0010 no longer reports operation arguments whose types have a declared custom serializer (including `ClaimsPrincipal`); new analyzers report invalid declarations (CSLA0028) and types with more than one serializer (CSLA0029) ([#5008](https://github.com/MarimerLLC/csla/pull/5008))
* [#4878](https://github.com/MarimerLLC/csla/issues/4878) Diagnostic suppressors hide false positives from .NET code style and quality rules on CSLA code: `IDE0051` on data portal operations and object authorization rules methods (CSLA1001), and `CA1822` and `IDE0060` on data portal operations (CSLA1002, CSLA1003), and `IDE0058` on CSLA fluent configuration calls such as `AddCsla(...)` (CSLA1004) ([#5009](https://github.com/MarimerLLC/csla/pull/5009))
* [#5016](https://github.com/MarimerLLC/csla/issues/5016) CSLA0007 no longer reports getters that apply the null-forgiving operator to a property method call, such as `get => GetProperty(NameProperty)!;`. A new doc page, [Nullable reference types and CSLA properties](docs/Nullable-Reference-Types.md), and the `NullablePropertiesExample` sample show when to use `!` and when to declare a property nullable ([#5017](https://github.com/MarimerLLC/csla/pull/5017))
* [#5020](https://github.com/MarimerLLC/csla/issues/5020) CSLA0007 now reports expression-bodied properties that call a property method inside another call, such as `=> GetProperty(NameProperty).ToUpper()`. Existing code with these getters gets new warnings. For `get =>`, `get { ... }` and `set { ... }` accessors that call a property method inside another call, the warning moves from the whole accessor to its expression or body ([#5021](https://github.com/MarimerLLC/csla/pull/5021))
* [#5040](https://github.com/MarimerLLC/csla/issues/5040) CSLA0025 also reports untyped data portal calls in Razor (`.razor`, `.cshtml`) files, and calls for business classes declared in a referenced assembly that has generated extension methods ([#5041](https://github.com/MarimerLLC/csla/pull/5041))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) New analyzers for not-null properties: **CSLA0032** (error: a not-null property without a default value that isn't serialized), **CSLA0033** (warning: a data portal operation that doesn't load a not-null property without a default value, or a child without its own `[CreateChild]`), **CSLA0034** (warning: a read authorization rule on a not-null property without a default value), **CSLA0035** (warning: an empty friendly name that registers a `string` with no default) and **CSLA0036** (error: a not-null property used with a delayed-load method) ([#5051](https://github.com/MarimerLLC/csla/pull/5051))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) New info analyzers **CSLA0037** and **CSLA0038** suggest moving `PropertyInfo<T>` registrations to `RegisterNotNullProperty`, with code fixes. CSLA0037 covers value types, `string` (the fix adds the `string.Empty` default) and properties with a non-null default value, and offers Fix All. CSLA0038 covers other reference types without a default value, one property at a time after review. Properties declared `T?` aren't reported ([#5052](https://github.com/MarimerLLC/csla/pull/5052))

**Bug Fixes**

* [#4891](https://github.com/MarimerLLC/csla/issues/4891) Remove the unusable parameterless constructor of `LazySingleton<T>` ([#4944](https://github.com/MarimerLLC/csla/pull/4944))
* [#4996](https://github.com/MarimerLLC/csla/issues/4996) A create or fetch with a single `null` criteria value works with a remote data portal; the `NullCriteria` constructor is now public so the server can deserialize it ([#4997](https://github.com/MarimerLLC/csla/pull/4997))
* [#5024](https://github.com/MarimerLLC/csla/issues/5024) `[CslaImplementPropertiesInterface<T>]` generates properties when the attribute name is namespace-qualified (`Csla.`, `global::Csla.`) or aliased; before, it generated an empty class. The interface can be declared in a different file from the class; before, that made the generator fail. When the attribute isn't on a partial class or struct, or `T` isn't an interface declared in the same project, nothing is generated and the new analyzer CSLA0030 reports it. Attributes on the interface's properties are copied with their type and the names in their arguments fully qualified, so namespace-qualified, aliased, nested and generic attribute types and arguments such as `typeof(Strings)` that rely on the interface file's `using` directives work; before, a namespace-qualified attribute was emitted with its namespace twice ([#5026](https://github.com/MarimerLLC/csla/pull/5026))
* [#4970](https://github.com/MarimerLLC/csla/issues/4970) `Csla.Maui` no longer causes an `IL2112` trim warning in apps that use `csla:PropertyInfo` ([#4973](https://github.com/MarimerLLC/csla/pull/4973))
* [#5046](https://github.com/MarimerLLC/csla/issues/5046) The generated data portal dispatch of a concrete class also calls the operation methods it inherits from base classes, including `BusinessBase.Child_Create` and the editable lists' `Child_UpdateAsync`. Before, calling an inherited operation threw `DataPortalOperationNotSupportedException` from the generated code (caught by the data portal, which then used reflection), so the debugger could break on nearly every data portal call in a project that keeps its operations on a base class. CSLADP002 and CSLADP009 also report a declared method that shares an operation with an inherited one. An operation method taking a private or protected nested type no longer makes the generated code fail to compile (CS0051); it is called through reflection ([#5048](https://github.com/MarimerLLC/csla/pull/5048))
* [#5163](https://github.com/MarimerLLC/csla/issues/5163) The generated data portal dispatch passes `null` criteria values to a reference type or `Nullable<T>` parameter when no other operation method could take them, and calls a generic base class's operation methods whose criteria use its type parameter, such as `Create(MyCriteria<T>)`, by an operation name it computes at run time, also for subclasses that aren't `partial` or whose base class is in another assembly. Before, both threw `DataPortalOperationNotSupportedException` from the generated code (caught by the data portal, which then used reflection). A subclass that isn't `partial` and declares operation methods of its own, other than overrides, is now dispatched through reflection: before, its base class's generated code could call a base class method that the subclass hides, such as `Fetch(int)` next to the subclass's `new Fetch(int)`. Generated code implements the new `Csla.Server.IDataPortalOperationMappingScope` interface for this ([#5164](https://github.com/MarimerLLC/csla/pull/5164))
* [#5042](https://github.com/MarimerLLC/csla/issues/5042) `[CslaImplementProperties]`, `[CslaImplementPropertiesInterface<T>]` and `[AutoSerializable]` keep the type parameters of a generic class, and of a class nested in a generic class, and generate properties and serialized members whose type is a type parameter (`T`, `T?`, `T[]`). Before, the generated partial declared a separate non-generic class, so the project didn't compile. Same-named classes in different namespaces no longer make the generator fail for the whole project ([#5043](https://github.com/MarimerLLC/csla/pull/5043))
* [#5157](https://github.com/MarimerLLC/csla/issues/5157) The Razor Pages `PageModel` reports a property's broken rule under the bound `Item.<Property>` key when ModelState has no entry for the property, instead of as a model-level error, so a `ModelOnly` validation summary no longer shows the error a second time
* [#5157](https://github.com/MarimerLLC/csla/issues/5157) After `SaveAsync` stops because the model is invalid, a view model's `ViewModelErrorText` follows the model's validation errors as it changes, and becomes empty once the model is valid. Before, the text stayed until the next save or refresh. Error text from an exception is unchanged

**Security**

* [#4982](https://github.com/MarimerLLC/csla/issues/4982) Update `System.Security.Cryptography.Xml` in `Csla.Channels.Wcf` to patched versions for CVE-2026-96958, CVE-2026-96959 and CVE-2026-96960 ([#4983](https://github.com/MarimerLLC/csla/pull/4983))
* [#5069](https://github.com/MarimerLLC/csla/issues/5069) `Csla.Channels.Wcf` references a patched `Microsoft.AspNetCore.WebUtilities` instead of the 2.3.10 version that CoreWCF brings in, which has a moderate-severity advisory (GHSA-6527-9fp8-r4x6) ([#5070](https://github.com/MarimerLLC/csla/pull/5070))
* [#5054](https://github.com/MarimerLLC/csla/issues/5054) The ASP.NET Core `CslaModelBinder` no longer stores a posted value with `LoadProperty` when the property setter rejects it. Before, a value denied by a write authorization rule (or rejected by setter logic) was stored anyway and could be saved. The value is now dropped and a localized ModelState error is added, and properties without a public setter aren't bound ([#5066](https://github.com/MarimerLLC/csla/pull/5066))

**Collections**

* [#4848](https://github.com/MarimerLLC/csla/issues/4848) Editable lists enforce `AllowNew` and `AllowRemove`: adding or removing items when the matching property is `false` throws `NotSupportedException` ([#4945](https://github.com/MarimerLLC/csla/pull/4945))
* [#4266](https://github.com/MarimerLLC/csla/issues/4266) `BusinessListBase`, `BusinessBindingListBase` and `BusinessDocumentBase` no longer serialize an empty deleted list, which reduces MobileFormatter payloads by about 44 bytes per list (156 bytes for the first list of a type) ([#4963](https://github.com/MarimerLLC/csla/pull/4963))

**N-level Undo**

* [#4582](https://github.com/MarimerLLC/csla/issues/4582) Add `OnGetState(SerializationInfo)` and `OnSetState(SerializationInfo)` overloads and mark `StateMode` and the overloads that take it obsolete, because n-level undo no longer calls them. `CancelEdit` restores a field that held a serializable object (such as a `MobileList<T>`) even when the field was set to `null` during the edit; this used to throw ([#4974](https://github.com/MarimerLLC/csla/pull/4974))

**Build and Release**

* [#4917](https://github.com/MarimerLLC/csla/issues/4917) Set the `main` version to 11.0.0 and start the CSLA 11 release notes ([#4918](https://github.com/MarimerLLC/csla/pull/4918))
* [#5000](https://github.com/MarimerLLC/csla/issues/5000) Remove the unmaintained `dotnet new` templates (`Support/Templates`) and the Visual Studio template installer (`Support/TemplateInstaller`) ([#5001](https://github.com/MarimerLLC/csla/pull/5001))
* [#4998](https://github.com/MarimerLLC/csla/issues/4998) [#4999](https://github.com/MarimerLLC/csla/issues/4999) Build with the released .NET 11 SDK (11.0.100) and reference the released .NET 11 and MAUI 11.0.0 packages ([#5004](https://github.com/MarimerLLC/csla/pull/5004))
* Convert the solution files from `.sln` to `.slnx` ([#4989](https://github.com/MarimerLLC/csla/pull/4989))
* [#5005](https://github.com/MarimerLLC/csla/issues/5005) Release 11.0.0-alpha.2 ([#5006](https://github.com/MarimerLLC/csla/pull/5006), [#5007](https://github.com/MarimerLLC/csla/pull/5007))
* [#5030](https://github.com/MarimerLLC/csla/issues/5030) Release 11.0.0-alpha.3 ([#5031](https://github.com/MarimerLLC/csla/pull/5031), [#5032](https://github.com/MarimerLLC/csla/pull/5032))
* [#5149](https://github.com/MarimerLLC/csla/issues/5149) Release 11.0.0-alpha.4

**Samples**

* [#5010](https://github.com/MarimerLLC/csla/issues/5010) [#4961](https://github.com/MarimerLLC/csla/issues/4961) Update the samples to the CSLA 11.0.0-alpha.2 packages: remove the retired generator package, make classes with data portal operations `partial`, add missing operation attributes and methods, and update the XAML view model code for the new `SaveAsync` and `RefreshAsync` behavior ([#5011](https://github.com/MarimerLLC/csla/pull/5011))
* [#4970](https://github.com/MarimerLLC/csla/issues/4970) Update the MAUI sample to CSLA 11, publishing with full trimming on Android and NativeAOT on iOS and Mac Catalyst ([#4973](https://github.com/MarimerLLC/csla/pull/4973))
* [#5012](https://github.com/MarimerLLC/csla/issues/5012) ProjectTracker: new project assignments default to the first role and are validated against the role list ([#5013](https://github.com/MarimerLLC/csla/pull/5013))
* [#5023](https://github.com/MarimerLLC/csla/issues/5023) Move the samples to the CSLA 11.0.0-alpha.3 packages and remove their `#pragma warning disable CSLA0007` pairs ([#5033](https://github.com/MarimerLLC/csla/pull/5033))
* [#5034](https://github.com/MarimerLLC/csla/issues/5034) Use `[CalculatedProperty]` for the rule-calculated properties in the RuleTutorial, BusinessRuleDemo and BlazorExample samples, and fix BlazorExample's fetched `PersonEdit` being dirty before any edit ([#5038](https://github.com/MarimerLLC/csla/pull/5038))
* [#5035](https://github.com/MarimerLLC/csla/issues/5035) ProjectTracker and BlazorExample use the generated data portal extension methods (`[assembly: DataPortalExtensions(Prefix = "Portal")]`) instead of untyped data portal calls, in their business libraries and Razor pages ([#5039](https://github.com/MarimerLLC/csla/pull/5039))
* [#5047](https://github.com/MarimerLLC/csla/issues/5047) `NullablePropertiesExample` uses not-null properties for values that are always there, and nullable properties for a child with a read authorization rule and an async lazy-loaded child ([#5053](https://github.com/MarimerLLC/csla/pull/5053))
* [#5157](https://github.com/MarimerLLC/csla/issues/5157) Fix sample bugs found while testing the samples on 11.0.0-alpha.4: SimpleNTier's WPF UI loads data (it now calls `AddXaml()`) and uses `Microsoft.Xaml.Behaviors.Wpf` instead of the old Blend interactivity package; the RoutedDataPortal client is a Blazor app that picks the route for each call (and the sample has a readme); CustomErrorHandling shows the server's error over a remote data portal; MvcExample returns 404 for an unknown person; the ProjectTracker readme describes how to run the Blazor app; the RuleTutorial unit tests run again, and TransformationRules.Test is an SDK-style MSTest project in the solution

### Breaking Changes

* CSLA 11 no longer targets .NET 8 or .NET 9. Applications must target .NET 10 or later (or continue to use .NET Framework 4.6.2 through 4.8, or a `netstandard2.0`-compatible runtime).
* On .NET 11, Android apps using `Csla.Maui` require Android API level 24 or later, because .NET 11 for Android requires it. The `net10.0-android` target still supports API level 21.
* The `Csla.Generator.AutoImplementProperties.CSharp` package is retired because its generators are now included in the `Csla` package. Remove any `PackageReference` (and `PackageVersion`) for it; a build error (`CSLABUILD001`) is reported while the reference remains. Business classes with data portal operation methods should be `partial`; the new `CSLA0024` analyzer warns for classes that aren't. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#source-generators-bundled-in-the-csla-package).
* In projects with nullable annotations enabled, `[CslaImplementProperties]` and `[CslaImplementPropertiesInterface<T>]` register non-nullable properties with `RegisterNotNullProperty`. A `string` gets `string.Empty` as its default and value types are never null, but **any other non-nullable reference type, typically a child object, must now be loaded in every `[Create]`, `[Fetch]`, `[CreateChild]` and `[FetchChild]` (and `[Execute]` for a command), or the data portal throws**. Load it, declare it `T?`, or set `CslaGenerateNotNullProperties` to `false` to keep the CSLA 10 output. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#not-null-managed-properties) ([#5047](https://github.com/MarimerLLC/csla/issues/5047)).
  * New exceptions for not-null properties: `ArgumentNullException` for a null write to a non-`string` property, including through `RuleContext.AddOutValue(value)`; `InvalidOperationException` from the data portal check, which callers of `IDataPortal<T>` get wrapped in `DataPortalException`; an Error broken rule when a rule outputs null; and `NotSupportedException` from the delayed-load methods.
  * A not-null `string`, generated ones included, stores null as `string.Empty` on every write path, so it never throws. `RuleContext.AddOutValue(property, null)` substitutes the property's default value first, so a property with a default such as `"unknown"` receives that default instead. Before, only `SetProperty` did; `LoadProperty`, the untyped and `*Convert` writes and rule output values stored null. A hand-written `RegisterNotNullProperty<string>(nameof(Name))` has no default value: it reads null until it's loaded, must be loaded like a child object, and setting `""` on an unloaded property counts as a change.
  * A generated property used with `LazyGetProperty`, `LazyGetPropertyAsync`, `LazyReadProperty`, `LazyReadPropertyAsync` or `LoadPropertyAsync`, value types included, gets the build error CSLA0036. Declare it `T?`.
  * A generated non-`string` reference property with `[DoNotSerialize]` or `[CalculatedProperty]` gets the build error CSLA0032, and at run time its type throws `InvalidOperationException` as soon as an instance's properties are used. Declare it `T?`, or give it a default value.
  * A type whose static property registration is broken (for example a property registered twice) now fails in the data portal's Create or Fetch, wrapped in `DataPortalException`, even when the operation never touches a property. Before, it failed at the first property access, if there was one.
  * A type whose fetch operations don't all load a not-null property no longer works for that property. Load it anyway, declare it `T?`, or split the type.
  * In `Manual` transaction mode (the default), a root object's failed check at the end of Update or Execute is reported after the operation's own commit.
  * The inputs of a command sent with `ExecuteAsync(command)` aren't checked before `[Execute]` runs; pass required inputs as criteria, or declare them `T?`.
  * The root object an `ObjectFactory` returns is checked like any other root. Child objects and list items the factory builds by hand, without the child data portal, are only checked if the factory calls `VerifyNotNullInvariant` on each one.
  * `IPropertyInfoFactory` has three new `CreateNotNull<T>` members, so custom property info factories must implement them.
  * `IRuleContext` has three new members for not-null properties, so custom `IRuleContext` implementations must add them. Rule code that passes a not-null property and a value that may be null (such as a `string?`) to `AddOutValue` now gets a nullable warning; pass a non-null value, or cast the property to `IPropertyInfo`.
  * `CslaModelBinder` no longer stores a posted null in a not-null property of a non-`string` type.
* The data portal no longer finds operation methods by name. Only methods with an operation attribute (such as `[Fetch]`, `[Update]`, or `[UpdateChild]`) are invoked, and the `DataPortalOptions.UseLegacyOperationMethods` option is removed. Add the matching attribute to any `DataPortal_XYZ` or `Child_XYZ` method that doesn't have one. The `CSLA0014` analyzer is now a warning and its code fix adds the attribute for you. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md) ([#4828](https://github.com/MarimerLLC/csla/issues/4828)).
  * The default `Child_Create()` methods on `BusinessBase`, `BusinessListBase`, and `BusinessBindingListBase` are now marked with `[CreateChild]`, so a child with no create method of its own still gets its business rules checked.
  * The private "not supported" `DataPortal_XYZ` methods on `CommandBase`, `ReadOnlyBase`, and the read-only, name/value, and dynamic list base classes are removed. Unsupported operations now fail with the data portal's normal "method not found" error.
  * Creating a child of an `[ObjectFactory]` type no longer looks for a method named `Child_Create`. It calls the business class's `[CreateChild]` method.
* The parameterless constructor of `LazySingleton<T>` is removed, and `LazySingleton<T>` no longer implements `IUseApplicationContext`. Pass a factory delegate to `LazySingleton(Func<T>)`, or use `System.Lazy<T>`. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md) ([#4891](https://github.com/MarimerLLC/csla/issues/4891)).
* `BusinessListBase`, `BusinessBindingListBase`, `DynamicListBase` and `DynamicBindingListBase` throw `NotSupportedException` when items are added while `AllowNew` is `false`, or removed while `AllowRemove` is `false`. `AllowRemove` now defaults to `true` for `BusinessListBase` and `DynamicListBase`. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#allownew-and-allowremove-are-enforced).
* With async authorization rules, view model permission properties (such as `CanCreateObject`) start out `false` and update when the rules complete. Reading `IsSavable` while an async `CreateObject`, `EditObject` or `DeleteObject` rule is running marks the object busy and returns `false`, and calling `Save` before the rule completes throws. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#async-authorization-rules-in-view-models-and-issavable) ([#4707](https://github.com/MarimerLLC/csla/issues/4707), [#4947](https://github.com/MarimerLLC/csla/issues/4947)).
* `TransactionalAttribute` no longer copies defaults from `DataOptions`: `TimeoutInSeconds` is now `int?` and `AsyncFlowOption` is now `TransactionScopeAsyncFlowOption?`, and the `TransactionalDataPortal` constructor takes an `ITransactionScopeFactory` and `TransactionScopeFactoryContext`. The `DataOptions` transaction defaults are now per-instance instead of static. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#transaction-settings-resolved-at-runtime-and-itransactionscopefactory) ([#4780](https://github.com/MarimerLLC/csla/issues/4780)).
* The XAML view model's `SaveAsync` and `RefreshAsync` capture exceptions in `Exception` and `ViewModelErrorText`, and raise `Error`, instead of throwing. An exception from an authorization rule during the status calculation is reported the same way on every view model. `SaveAsync` returns `Task<T?>` on all view models. On MAUI and Avalonia, `ManageObjectLifetime` defaults to `true` and the public `ManageObjectLifetimeProperty` field is removed. The Blazor `OnModelChanged()` override is replaced by `OnModelChanged(T? oldValue, T? newValue)`. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#common-cslamvvmviewmodelt-base-type) ([#1766](https://github.com/MarimerLLC/csla/issues/1766)).
* `SafeSqlDataReader` gets `ReadAsync`, `NextResultAsync` and `GetFieldValueAsync<T>` from `SafeDataReader` instead of declaring them, so code compiled against an earlier version must be recompiled. They no longer throw `NotSupportedException` when the reader isn't a `SqlDataReader`. `IsDbNullAsync` is obsolete; use `IsDBNullAsync`. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#async-safedatareader) ([#4975](https://github.com/MarimerLLC/csla/issues/4975)).
* `Csla.Data.SqlClient` requires `Microsoft.Data.SqlClient` 8.0.0 or later. SqlClient 8 changes some connection defaults: `MultiSubnetFailover` defaults to `true`, and the time spent waiting for a pooled connection now counts against the connection timeout. It also removes SQL Server 2005 support. SqlClient 7 moved Microsoft Entra ID (Azure AD) authentication into the separate `Microsoft.Data.SqlClient.Extensions.Azure` package. Applications whose connection strings use an `Active Directory` authentication method (such as `Active Directory Default` or `Active Directory Managed Identity`) must add a reference to that package, or opening the connection fails at run time. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#microsoftdatasqlclient-8-and-entra-id-authentication).
* `Csla.Channels.RabbitMq` works with RabbitMQ 4. The data portal queue and the named reply queue (`?reply=name`) are now declared durable by default, because RabbitMQ 4 denies transient non-exclusive queues. Choose the type with the new `RabbitMqPortalOptions.QueueType` and `RabbitMqProxyOptions.ReplyQueueType` (`Durable`, `Quorum` or `Transient`). On a RabbitMQ 3.x broker that still has a transient queue of the same name, the server fails to start with `PRECONDITION_FAILED` (406) until the queue is deleted, unless you set the type to `Transient`. A port in the data portal URI is now used instead of being ignored, and a percent-encoded user name and password are decoded. Concurrent data portal calls no longer time out when another call finishes first and closes the shared reply listener. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#rabbitmq-channel-declares-durable-queues) ([#5154](https://github.com/MarimerLLC/csla/issues/5154)).
* With Blazor state management on (`UseInMemoryApplicationContextManager = false`), sessions that haven't been touched for 1 hour are now removed by a background service. Raise `SessionExpiration`, or set `PurgeExpiredSessions = false`, to keep them longer. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#expired-blazor-sessions-are-purged-automatically) ([#4977](https://github.com/MarimerLLC/csla/issues/4977)).
* `IPropertyInfo` has a new `IsCalculated` member, so custom `IPropertyInfo` implementations must add it. A `[DoNotSerialize]` property that holds an object value is no longer serialized. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#calculated-properties-and-donotserialize) ([#4201](https://github.com/MarimerLLC/csla/issues/4201)).
* `CheckRules()` runs property rules in priority order across all properties, and the order and number of times each rule runs change. A rule that changes a property other than through output values no longer reruns the rules that depend on it, the rules of affected properties don't rerun unless a value changed, and `CascadeIfDirty` has no effect in `CheckRules()`. Call `UseLegacyCheckRules()` to keep the CSLA 10 behavior for now. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#checkrules-runs-each-rule-once-then-reruns-only-what-changed) ([#3736](https://github.com/MarimerLLC/csla/issues/3736), [#4235](https://github.com/MarimerLLC/csla/issues/4235)).
* `IBusinessRuleBase` has a new `IsSequential` member, so custom rule implementations that don't inherit `BusinessRuleBase` must add it (`true` for a sync rule, `false` for an async rule). With the batch runner, `CheckRulesAsync()` and `CheckRulesAsync(property)` also return the properties affected by the async rules they started. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#sequential-async-rules) ([#5014](https://github.com/MarimerLLC/csla/issues/5014)).
* When an async rule completes, `PropertyChanged`, the `IsValid` and `IsSavable` changes and `ValidationComplete` are raised before `BusyChanged`, so their handlers see the object as busy. Code after `await WaitForIdle()` or `await CheckRulesAsync()` always continues asynchronously. `IHostRules.RuleComplete` no longer raises `BusyChanged`; custom `IHostRules` implementations must add `PropertyIdle`. A `CommandBase` returned by the data portal waits for async rules on the objects in its managed properties. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#async-rule-completion-reports-idle-last) ([#4991](https://github.com/MarimerLLC/csla/issues/4991)).
* The ASP.NET Core `CslaModelBinder` binds into the object passed to `TryUpdateModelAsync`, honors `[BindNever]` and `[Bind]`, waits for async rules, no longer sets unposted child properties to `null`, and binds a request that isn't a form post to a new object instead of throwing. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#aspnet-core-cslamodelbinder-binds-whole-object-graphs) ([#4858](https://github.com/MarimerLLC/csla/issues/4858)).
* The ASP.NET Core `CslaModelBinder` binds only properties with a public setter, so properties with a `private`, `protected` or `init` setter, get-only properties and registered properties with no public property are no longer bound. When a setter throws for a posted value, including a write authorization failure, or a posted value can't be converted to the property's type, the value isn't stored and a ModelState error is added, so `ModelState.IsValid` and `TryUpdateModelAsync` return `false`. A conversion failure no longer throws. Fields listed in `__Invariant`, such as `<input type="number">`, are parsed with the invariant culture. See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#aspnet-core-cslamodelbinder-binds-whole-object-graphs) ([#5054](https://github.com/MarimerLLC/csla/issues/5054)).
* The `LazyGetPropertyAsync` and `LazyReadPropertyAsync` overloads that take a `Task<P>` are obsolete, so calls to them report `CS0618`; pass a `Func<Task<P>>` instead. A call that passes `null` as the factory no longer compiles (`CS0121`). See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#lazygetpropertyasync-and-lazyreadpropertyasync-take-a-factory) ([#5018](https://github.com/MarimerLLC/csla/issues/5018)).
* CSLA0007 reports expression-bodied properties and accessors that call a property method inside another call, such as `=> GetProperty(NameProperty).ToUpper()`, so existing code can get new warnings (errors with `TreatWarningsAsErrors`). See [Upgrading to CSLA 11](docs/Upgrading%20to%20CSLA%2011.md#csla0007-reports-more-property-getters) ([#5020](https://github.com/MarimerLLC/csla/issues/5020)).
* The code fixes are in `Csla.Analyzers.CodeFixes.dll`. This only affects projects that reference `Csla.Analyzers.dll` directly by path, which need to add the new assembly to keep the code fixes ([#4638](https://github.com/MarimerLLC/csla/issues/4638)).
* The `dotnet new` templates and the Visual Studio template installer are removed ([#5000](https://github.com/MarimerLLC/csla/issues/5000)).

### Supported Platforms

* .NET 10 and 11
* .NET Framework 4.6.2 through 4.8
* Blazor (Server, WebAssembly, Auto)
* MAUI
* ASP.NET Core MVC, Razor Pages, Web API
* Windows Forms, WPF
* Avalonia
* ASP.NET MVC 5, WebForms

Also expected to work on:

* Uno Platform

### Contributors

* [@joshhanson314](https://github.com/joshhanson314)
* [@rockfordlhotka](https://github.com/rockfordlhotka)
* [@StefanOssendorf](https://github.com/StefanOssendorf)

### Third-party notices

* Portions of the data portal extension generator and analyzers are adapted from [Csla.DataPortalExtensions](https://github.com/StefanOssendorf/Csla.DataPortalExtensions), Copyright (c) 2023 Stefan Ossendorf, licensed under the [MIT License](https://github.com/StefanOssendorf/Csla.DataPortalExtensions/blob/main/LICENSE).

Thank you all for your contributions!
