//-----------------------------------------------------------------------
// <copyright file="DataPortalExtensionsGeneratorTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
//-----------------------------------------------------------------------
using Csla.Generator.AutoImplementProperties.CSharp.DataPortalExtensions;
using Csla.Generator.AutoImplementProperties.CSharp.DataPortalOperations;
using Csla.Generator.AutoImplementProperties.CSharp.Tests.DataPortalOperations;

namespace Csla.Generator.AutoImplementProperties.CSharp.Tests.DataPortalExtensions
{
  [TestClass]
  public class DataPortalExtensionsGeneratorTests : VerifyBase
  {
    [TestMethod(DisplayName = "Async and sync extensions for root operations")]
    public async Task RootOperations()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public interface IDal { }

          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Create]
            private void New() { }

            [Fetch]
            private async Task GetById(int id, [Inject] IDal dal) { await Task.CompletedTask; }

            [Delete]
            private Task RemoveAsync(int id) => Task.CompletedTask;

            [RunLocal]
            [Fetch]
            private void GetLocal([Inject] IDal dal, string code) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Extensions for child operations")]
    public async Task ChildOperations()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class LineItem : BusinessBase<LineItem>
          {
            [CreateChild]
            private void NewChild() { }

            [FetchChild]
            private void LoadChild(int id, string name) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Inherited operation methods get no extensions")]
    public async Task InheritedOperations()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract class PersonBase<T> : BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            protected void Load(int id) { }

            [Fetch]
            protected virtual void Find(string name) { }
          }

          [DataPortalExtensions]
          public partial class PersonEdit : PersonBase<PersonEdit>
          {
            [Create]
            private void New() { }

            // Overrides without the attribute are still inherited operations.
            protected override void Find(string name) { }

            protected override void Child_Create() { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Execute operation on a command object")]
    public async Task ExecuteCommand()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public class RecalculateCommand : CommandBase<RecalculateCommand>
          {
            [Execute]
            private void Run(int count) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Prefix gives extensions distinct names")]
    public async Task Prefix()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions(Prefix = "Portal")]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Create]
            private void Create() { }

            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Names that would be hidden by data portal instance methods are reported")]
    public async Task HiddenNames()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id) { }

            [Fetch]
            private Task FetchAsync(string name) => Task.CompletedTask;

            [Fetch]
            private void GetByCode(string code, int version) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "Hidden names are checked against the receiving portal interface only")]
    public async Task ReceiverSpecificHiddenNames()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Create]
            private void CreateChild(int id) { }

            [FetchChild]
            private void Fetch(int id) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Keyword method names and parameters colliding with generated names")]
    public async Task KeywordAndCollidingNames()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void @class(int portal, int __portal, int __invoker) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "A prefix that is not a valid identifier is reported")]
    public async Task InvalidPrefix()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions(Prefix = "My-")]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "NoDataPortalExtension excludes a method")]
    public async Task NoDataPortalExtension()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id) { }

            [NoDataPortalExtension]
            [Fetch]
            private void GetByName(string name) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Internal parameter types make the extension internal and private types are reported")]
    public async Task ParameterAccessibility()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          internal class InternalCriteria { }

          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            private class PrivateCriteria { }

            [Fetch]
            private void GetByInternal(InternalCriteria criteria) { }

            [Fetch]
            private void GetByPrivate(PrivateCriteria criteria) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "Default parameter values including enums")]
    public async Task DefaultValues()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public enum Color { Red, Green = 5 }

          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id = 5, string? name = "x\"y", Color color = Color.Green, decimal amount = 1.5m, double? ratio = null, float scale = 2.25f, long big = -3, bool active = true, char marker = 'a') { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Array and params criteria")]
    public async Task ArrayCriteria()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetByNames(string[] names) { }

            [Create]
            private void NewWith(params int[] values) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Nested business type")]
    public async Task NestedType()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class Outer
          {
            [DataPortalExtensions]
            public partial class PersonEdit : BusinessBase<PersonEdit>
            {
              [Fetch]
              private void GetById(int id) { }
            }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Business types mapping to the same extension class name merge into one partial class")]
    public async Task ExtensionClassNameCollision()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class Outer_Inner : BusinessBase<Outer_Inner>
          {
            [Fetch]
            private void GetById(int id) { }
          }

          internal partial class Outer
          {
            [DataPortalExtensions]
            public partial class Inner : BusinessBase<Inner>
            {
              [Fetch]
              private void GetById(int id) { }
            }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Internal business type generates an internal extension class")]
    public async Task InternalType()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          internal partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id) { }
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Generic business type is skipped")]
    public async Task GenericTypeSkipped()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class Lookup<TKey> : ReadOnlyBase<Lookup<TKey>>
          {
            [Fetch]
            private void GetByKey(TKey key) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "Abstract and non-CSLA types are reported")]
    public async Task InvalidTargets()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public abstract partial class PersonBase : BusinessBase<PersonBase>
          {
            [Fetch]
            private void GetById(int id) { }
          }

          [DataPortalExtensions]
          public class NotABusinessObject
          {
            [Fetch]
            private void GetById(int id) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "Operations producing the same extension signature are reported")]
    public async Task DuplicateExtension()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Get(int id) { }

            [Create]
            private void Get(int id, [Inject] System.IServiceProvider services) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "Pipeline stages are cached when the compilation does not change")]
    public void StageCaching()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions(Prefix = "Portal")]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Create]
            private void Create() { }

            [FetchChild]
            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      StageCachingTester.VerifyStageCaching<IncrementalDataPortalExtensionsGenerator>(source, typeof(TrackingNames));
    }

    [TestMethod(DisplayName = "Only async extensions are generated when CslaGenerateSyncDataPortalExtensions is false")]
    public async Task AsyncOnly()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Create]
            private void Create() { }

            [Fetch]
            private void GetById(int id) { }

            [Delete]
            private void Remove(int id) { }

            [FetchChild]
            private void LoadChild(int id) { }

            [Fetch]
            private void Fetch(string name) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source, SyncDisabled);
    }

    [TestMethod(DisplayName = "The assembly attribute requests extensions for every eligible type")]
    public async Task AssemblyAttribute()
    {
      var source = """
        using Csla;

        [assembly: DataPortalExtensions(Prefix = "Portal")]

        namespace TestApp
        {
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id) { }
          }

          [DataPortalExtensions(Prefix = "My")]
          public partial class OrderEdit : BusinessBase<OrderEdit>
          {
            [Create]
            private void Create() { }
          }

          [DataPortalExtensions]
          public partial class CustomerEdit : BusinessBase<CustomerEdit>
          {
            [Fetch]
            private void GetById(int id) { }
          }

          [NoDataPortalExtension]
          public partial class Excluded : BusinessBase<Excluded>
          {
            [Fetch]
            private void Fetch(int id) { }
          }

          public abstract partial class PersonBase : BusinessBase<PersonBase>
          {
            [Fetch]
            private void Fetch(int id) { }
          }

          public partial class Lookup<TKey> : ReadOnlyBase<Lookup<TKey>>
          {
            [Fetch]
            private void Fetch(TKey key) { }
          }

          public class NotABusinessObject
          {
            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "A command executed without criteria gets a command overload and create-and-execute methods")]
    public async Task CreatedCommand()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public interface IDal { }
          internal class InternalCriteria { }

          [DataPortalExtensions(Prefix = "Typed")]
          public partial class OrderExistsCommand : CommandBase<OrderExistsCommand>
          {
            [Create, RunLocal]
            private void Create() { }

            [Create, RunLocal]
            private void Create(string orderNumber, bool strict = true) { }

            [Create]
            private Task CreateAsync(int portal, int __invoker, int __command, [Inject] IDal dal) => Task.CompletedTask;

            [Create]
            private void Create(InternalCriteria criteria) { }

            [Create]
            [NoDataPortalExtension]
            private void Create(long id) { }

            [Execute]
            private Task Execute([Inject] IDal dal) => Task.CompletedTask;
          }
        }
        """;

      await Verify(source);
    }

    [TestMethod(DisplayName = "Create-and-execute methods are generated when the execute extensions would be hidden")]
    public async Task CreatedCommandHiddenExecute()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class OrderExistsCommand : CommandBase<OrderExistsCommand>
          {
            [Create]
            private void CreateFor(string orderNumber) { }

            [Execute]
            private void Execute() { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "The command methods follow the async suffix and sync settings")]
    public async Task CreatedCommandAsyncOnly()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions(Prefix = "Typed")]
          public partial class OrderExistsCommand : CommandBase<OrderExistsCommand>
          {
            [Create]
            private void Create(string orderNumber) { }

            [Execute]
            private void Execute() { }
          }
        }
        """;

      await VerifyWithDiagnostics(source, Options(("CslaDataPortalExtensionsAsyncSuffix", "none"), ("CslaGenerateSyncDataPortalExtensions", "false")));
    }

    [TestMethod(DisplayName = "Command methods are not generated without an eligible execute method, or when an operation already has the signature")]
    public async Task CommandMethodsNotGenerated()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class CriteriaCommand : CommandBase<CriteriaCommand>
          {
            [Create]
            private void New(int id) { }

            [Execute]
            private void Run(int id) { }
          }

          [DataPortalExtensions]
          public partial class ExcludedCommand : CommandBase<ExcludedCommand>
          {
            [Create]
            private void New(int id) { }

            [Execute]
            [NoDataPortalExtension]
            private void Run() { }
          }

          [DataPortalExtensions]
          public partial class NotACommand : BusinessBase<NotACommand>
          {
            [Create]
            private void New(int id) { }

            [Execute]
            private void Run() { }
          }

          [DataPortalExtensions]
          public partial class ConflictingCommand : CommandBase<ConflictingCommand>
          {
            [Create]
            private void New(int id) { }

            [Execute]
            private void Run() { }

            [Execute]
            private void Run(ConflictingCommand other) { }

            [Execute]
            private void CreateAndExecute(int id) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "An invalid assembly prefix is reported on the assembly attribute")]
    public async Task AssemblyAttributeInvalidPrefix()
    {
      var source = """
        using Csla;

        [assembly: DataPortalExtensions(Prefix = "My-")]

        namespace TestApp
        {
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id) { }
          }

          public partial class OrderEdit : BusinessBase<OrderEdit>
          {
            [Fetch]
            private void GetById(int id) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "CslaDataPortalExtensionsAsyncSuffix sets the async method name suffix")]
    public async Task CustomAsyncSuffix()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source, Options(("CslaDataPortalExtensionsAsyncSuffix", "Task")));
    }

    [TestMethod(DisplayName = "With no async suffix and sync methods turned off, async methods have no suffix")]
    public async Task NoAsyncSuffix()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id) { }

            [FetchChild]
            private System.Threading.Tasks.Task LoadAsync(int id) => System.Threading.Tasks.Task.CompletedTask;
          }
        }
        """;

      await VerifyWithDiagnostics(source, Options(("CslaDataPortalExtensionsAsyncSuffix", "none"), ("CslaGenerateSyncDataPortalExtensions", "false")));
    }

    [TestMethod(DisplayName = "With no async suffix, sync methods are not generated and a warning is reported")]
    public async Task NoAsyncSuffixWithSync()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source, Options(("CslaDataPortalExtensionsAsyncSuffix", "none")));
    }

    [TestMethod(DisplayName = "An invalid async suffix is reported and the Async suffix is used")]
    public async Task InvalidAsyncSuffix()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          [DataPortalExtensions]
          public partial class PersonEdit : BusinessBase<PersonEdit>
          {
            [Fetch]
            private void GetById(int id) { }
          }
        }
        """;

      await VerifyWithDiagnostics(source, Options(("CslaDataPortalExtensionsAsyncSuffix", "As-ync")));
    }

    private static TestAnalyzerConfigOptionsProvider Options(params (string Name, string Value)[] properties)
      => new(properties.ToDictionary(p => "build_property." + p.Name, p => p.Value));

    private static TestAnalyzerConfigOptionsProvider SyncDisabled { get; } =
      new(new Dictionary<string, string> { ["build_property.CslaGenerateSyncDataPortalExtensions"] = "false" });

    private static Task Verify(string source, [System.Runtime.CompilerServices.CallerFilePath] string sourceFile = "")
      => DataPortalOperationsTestHelper<IncrementalDataPortalExtensionsGenerator>.Verify(source, sourceFile: sourceFile);

    private static Task VerifyWithDiagnostics(string source, TestAnalyzerConfigOptionsProvider? optionsProvider = null,
      [System.Runtime.CompilerServices.CallerFilePath] string sourceFile = "")
      => DataPortalOperationsTestHelper<IncrementalDataPortalExtensionsGenerator>.VerifyWithDiagnostics(source, optionsProvider: optionsProvider, sourceFile: sourceFile);
  }
}
