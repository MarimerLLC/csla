//-----------------------------------------------------------------------
// <copyright file="GeneratedDispatchFallbackTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Generated dispatch of null criteria and of criteria using a type parameter</summary>
//-----------------------------------------------------------------------
using System.Runtime.ExceptionServices;
using Csla.Server;
using Csla.Testing;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Test.DataPortal
{
  /// <summary>
  /// Generated dispatch handles null criteria, and criteria using a type
  /// parameter of a base class whose mapping a subclass uses, so the data
  /// portal does not throw
  /// DataPortalOperationNotSupportedException before falling back to
  /// reflection, and calls the method reflection would select.
  /// </summary>
  [TestClass]
  public class GeneratedDispatchFallbackTests
  {
    private static CslaTestHost _testHost = default!;
    private int _notSupportedCount;

    [ClassInitialize]
    public static void ClassSetup(TestContext context)
    {
      _ = context;
      _testHost = CslaTestHost.Create();
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
      _testHost?.Dispose();
    }

    [TestInitialize]
    public void Setup()
    {
      GeneratedDispatchLog.Calls.Clear();
      _notSupportedCount = 0;
      AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
    }

    [TestCleanup]
    public void Cleanup()
    {
      AppDomain.CurrentDomain.FirstChanceException -= OnFirstChanceException;
    }

    private void OnFirstChanceException(object sender, FirstChanceExceptionEventArgs e)
    {
      if (e.Exception is DataPortalOperationNotSupportedException)
        Interlocked.Increment(ref _notSupportedCount);
    }

    [TestMethod]
    public void CreateChildWithNullCriteriaWithoutFallback()
    {
      var portal = _testHost.GetChildDataPortal<NullCriteriaChild>();

      portal.CreateChild(new NullCriteriaParent(), null);

      GeneratedDispatchLog.Calls.Should().Equal("Child.CreateChild(parent, null)");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void CreateChildWithNullCriteriaCallsMethodReflectionSelects()
    {
      var portal = _testHost.GetChildDataPortal<NullCriteriaOverlapChild>();

      // Reflection scores null higher for object than for string; generated
      // dispatch must not call CreateChild(string).
      portal.CreateChild((object)null);
      portal.CreateChild("name");

      GeneratedDispatchLog.Calls.Should().Equal("Overlap.CreateChild(object)", "Overlap.CreateChild(string)");
    }

    [TestMethod]
    public void FetchWithNullCriteriaCallsMethodReflectionSelects()
    {
      var portal = _testHost.GetDataPortal<NullCriteriaOverlapRoot>();

      portal.Fetch([null]);

      GeneratedDispatchLog.Calls.Should().Equal("Root.Fetch(object)");
    }

    [TestMethod]
    public void SubclassWithoutOperationsCreatesWithoutFallback()
    {
      var portal = _testHost.GetDataPortal<GeneratedDispatchCustomer>();

      portal.Create(new GeneratedDispatchCriteria<GeneratedDispatchCustomer>());

      GeneratedDispatchLog.Calls.Should().Equal("AppBase.Create");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void SubclassWithoutOperationsFetchesWithoutFallback()
    {
      var portal = _testHost.GetDataPortal<GeneratedDispatchCustomer>();

      portal.Fetch(42);

      GeneratedDispatchLog.Calls.Should().Equal("AppBase.Fetch(42)");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void SubclassWithoutOperationsFetchesWithTypeParameterCriteriaBetweenOthers()
    {
      var portal = _testHost.GetDataPortal<GeneratedDispatchCustomer>();

      portal.Fetch(7, new GeneratedDispatchCriteria<GeneratedDispatchCustomer>(), "name");

      GeneratedDispatchLog.Calls.Should().Equal("AppBase.Fetch(7, criteria, name)");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void SubclassWithoutOperationsFetchesWithTypeParameterArrayCriteria()
    {
      var portal = _testHost.GetDataPortal<GeneratedDispatchCustomer>();

      // A lone array of a reference type would be taken as the criteria array itself.
      portal.Fetch("tag", new GeneratedDispatchCriteria<GeneratedDispatchCustomer>[2]);

      GeneratedDispatchLog.Calls.Should().Equal("AppBase.Fetch(tag, 2 criteria)");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void NonPartialSubclassCreatesWithoutFallback()
    {
      // A subclass that is not partial, like one whose base class is in
      // another assembly, has no generated code of its own; the data portal
      // uses the base class's mapping.
      var portal = _testHost.GetDataPortal<GeneratedDispatchNonPartialCustomer>();

      portal.Create(new GeneratedDispatchCriteria<GeneratedDispatchNonPartialCustomer>());
      portal.Fetch(42);

      GeneratedDispatchLog.Calls.Should().Equal("AppBase.Create", "AppBase.Fetch(42)");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void NullCriteriaLeftToReflectionForNonPartialSubclassWithOperations()
    {
      // The subclass declares Fetch(object), which the base class's generated
      // mapping does not know; reflection prefers it for a null value.
      var portal = _testHost.GetDataPortal<NullCaptureCustomer>();

      portal.Fetch([null]);
      portal.Fetch("name");

      GeneratedDispatchLog.Calls.Should().Equal("NullCaptureCustomer.Fetch(object)", "NullCaptureBase.Fetch(string)");
    }

    [TestMethod]
    public void NonPartialSubclassWithOverrideCreatesWithoutFallback()
    {
      // The override is not an operation the base class's mapping lacks: the
      // mapping calls the virtual method, which runs the override.
      var portal = _testHost.GetDataPortal<OverrideOpsCustomer>();

      portal.Create(new GeneratedDispatchCriteria<OverrideOpsCustomer>());

      GeneratedDispatchLog.Calls.Should().Equal("OverrideOpsCustomer.Create");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void NonPartialSubclassWithOverrideCreatesChildWithNullCriteriaWithoutFallback()
    {
      var portal = _testHost.GetChildDataPortal<OverrideChild>();

      portal.CreateChild(new NullCriteriaParent(), null);

      GeneratedDispatchLog.Calls.Should().Equal("OverrideChild.CreateChild(parent, null)");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void NonPartialSubclassHidingBaseOperationsCallsItsOwnMethods()
    {
      // The subclass declares new methods with the base class's signatures,
      // which reflection prefers; the base class's mapping must not call its
      // own, and isn't called at all.
      var portal = _testHost.GetDataPortal<HidingOpsCustomer>();

      portal.Fetch(3);
      portal.Fetch(new GeneratedDispatchCriteria<HidingOpsCustomer>());

      GeneratedDispatchLog.Calls.Should().Equal("HidingOpsCustomer.Fetch(int)", "HidingOpsCustomer.Fetch(criteria)");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public async Task GeneratedMappingLeavesSubclassWithOwnOperationsToReflection()
    {
      var hiding = new HidingOpsCustomer();
      ((IDataPortalOperationMappingScope)hiding).KnowsAllOperations().Should().BeFalse();
      ((IDataPortalOperationMappingScope)new OverrideOpsCustomer()).KnowsAllOperations().Should().BeTrue();
      ((IDataPortalOperationMappingScope)new GeneratedDispatchNonPartialCustomer()).KnowsAllOperations().Should().BeTrue();

      // Called directly, the mappings refuse every call rather than run the base class's method.
      var byCriteria = () => ((IDataPortalOperationMapping)hiding).InvokeOperationAsync(typeof(FetchAttribute), false, [3], _testHost.Services);
      var byName = () => ((IDataPortalOperationNamedMapping)hiding).InvokeNamedOperationAsync("Fetch__Int32", false, [3], _testHost.Services);
      await byCriteria.Should().ThrowAsync<DataPortalOperationNotSupportedException>();
      await byName.Should().ThrowAsync<DataPortalOperationNotSupportedException>();
      GeneratedDispatchLog.Calls.Should().BeEmpty();
    }

    [TestMethod]
    public void NonPartialSubclassWithOwnOperationsReachesPrivateBaseMethod()
    {
      // The base class's mapping isn't used for this subclass; reflection
      // finds the base class's private Fetch(int) when none of the
      // subclass's methods take the criteria.
      var portal = _testHost.GetDataPortal<PrivateOpsOwnOpsCustomer>();

      portal.Fetch(5);
      portal.Fetch("name");

      GeneratedDispatchLog.Calls.Should().Equal("PrivateOpsBase.Fetch(5)", "PrivateOpsOwnOpsCustomer.Fetch(name)");
      _notSupportedCount.Should().Be(0);
    }

    [TestMethod]
    public void SubclassWithoutOperationsFetchesThroughPrivateBaseMethod()
    {
      var portal = _testHost.GetDataPortal<PrivateOpsCustomer>();

      // Only the base class's generated mapping can call its private
      // method; reflection-based dispatch ignores private base methods.
      portal.Fetch(5);

      GeneratedDispatchLog.Calls.Should().Equal("PrivateOpsBase.Fetch(5)");
      _notSupportedCount.Should().Be(0);
    }
  }

  internal static class GeneratedDispatchLog
  {
    public static List<string> Calls { get; } = [];
  }

  public interface INullCriteriaParent { }

  public class NullCriteriaParent : INullCriteriaParent { }

  public partial class NullCriteriaChild : BusinessBase<NullCriteriaChild>
  {
    [CreateChild]
    private void CreateChild(INullCriteriaParent parent, object sibling)
      => GeneratedDispatchLog.Calls.Add($"Child.CreateChild({(parent is null ? "null" : "parent")}, {sibling ?? "null"})");
  }

  public partial class NullCriteriaOverlapChild : BusinessBase<NullCriteriaOverlapChild>
  {
    [CreateChild]
    private void CreateChild(string name) => GeneratedDispatchLog.Calls.Add("Overlap.CreateChild(string)");

    [CreateChild]
    private void CreateChild(object key) => GeneratedDispatchLog.Calls.Add("Overlap.CreateChild(object)");
  }

  public partial class NullCriteriaOverlapRoot : BusinessBase<NullCriteriaOverlapRoot>
  {
    [Fetch]
    private void Fetch(string name) => GeneratedDispatchLog.Calls.Add("Root.Fetch(string)");

    [Fetch]
    private void Fetch(object key) => GeneratedDispatchLog.Calls.Add("Root.Fetch(object)");
  }

  public class GeneratedDispatchCriteria<T> { }

  // A concrete base class, so it has a generated mapping that its
  // subclasses inherit.
  public partial class GeneratedDispatchAppBase<T> : BusinessBase<T>
    where T : GeneratedDispatchAppBase<T>
  {
    // A parameterless Create, whose name "Create" must not keep
    // Create(GeneratedDispatchCriteria<T>) out of name-based dispatch.
    [Create, RunLocal]
    protected void Create() => GeneratedDispatchLog.Calls.Add("AppBase.Create()");

    [Create, RunLocal]
    protected virtual void Create(GeneratedDispatchCriteria<T> criteria) => GeneratedDispatchLog.Calls.Add("AppBase.Create");

    [Fetch]
    protected void Fetch(int id) => GeneratedDispatchLog.Calls.Add($"AppBase.Fetch({id})");

    [Fetch]
    protected void Fetch(int id, GeneratedDispatchCriteria<T> criteria, string name)
      => GeneratedDispatchLog.Calls.Add($"AppBase.Fetch({id}, criteria, {name})");

    [Fetch]
    protected void Fetch(string tag, GeneratedDispatchCriteria<T>[] items) => GeneratedDispatchLog.Calls.Add($"AppBase.Fetch({tag}, {items.Length} criteria)");
  }

  // Declares no operation methods, so the data portal uses the base class's
  // mapping, which computes the operation name of
  // Create(GeneratedDispatchCriteria<T>) at run time.
  public partial class GeneratedDispatchCustomer : GeneratedDispatchAppBase<GeneratedDispatchCustomer>
  {
  }

  public class GeneratedDispatchNonPartialCustomer : GeneratedDispatchAppBase<GeneratedDispatchNonPartialCustomer>
  {
  }

  public partial class NullCaptureBase<T> : BusinessBase<T>
    where T : NullCaptureBase<T>
  {
    [Fetch]
    protected void Fetch(string name) => GeneratedDispatchLog.Calls.Add("NullCaptureBase.Fetch(string)");
  }

  // Not partial, so it has no generated mapping and uses the base class's.
  public class NullCaptureCustomer : NullCaptureBase<NullCaptureCustomer>
  {
    [Fetch]
    private void Fetch(object key) => GeneratedDispatchLog.Calls.Add("NullCaptureCustomer.Fetch(object)");
  }

  public partial class PrivateOpsBase<T> : BusinessBase<T>
    where T : PrivateOpsBase<T>
  {
    [Fetch]
    private void Fetch(int id) => GeneratedDispatchLog.Calls.Add($"PrivateOpsBase.Fetch({id})");
  }

  // Keeps using the base class's mapping, which can call the private Fetch.
  public partial class PrivateOpsCustomer : PrivateOpsBase<PrivateOpsCustomer>
  {
  }

  // Not partial and declares an operation of its own, so reflection decides.
  public class PrivateOpsOwnOpsCustomer : PrivateOpsBase<PrivateOpsOwnOpsCustomer>
  {
    [Fetch]
    private void Fetch(string name) => GeneratedDispatchLog.Calls.Add($"PrivateOpsOwnOpsCustomer.Fetch({name})");
  }

  public partial class HidingOpsBase<T> : BusinessBase<T>
    where T : HidingOpsBase<T>
  {
    [Fetch]
    protected void Fetch(int id) => GeneratedDispatchLog.Calls.Add("HidingOpsBase.Fetch(int)");

    [Fetch]
    protected void Fetch(GeneratedDispatchCriteria<T> criteria) => GeneratedDispatchLog.Calls.Add("HidingOpsBase.Fetch(criteria)");
  }

  // Not partial; declares new methods with the base class's signatures instead of overrides.
  public class HidingOpsCustomer : HidingOpsBase<HidingOpsCustomer>
  {
    [Fetch]
    private new void Fetch(int id) => GeneratedDispatchLog.Calls.Add("HidingOpsCustomer.Fetch(int)");

    [Fetch]
    private new void Fetch(GeneratedDispatchCriteria<HidingOpsCustomer> criteria) => GeneratedDispatchLog.Calls.Add("HidingOpsCustomer.Fetch(criteria)");
  }

  // Not partial; overrides the base class's Create(GeneratedDispatchCriteria<T>).
  public class OverrideOpsCustomer : GeneratedDispatchAppBase<OverrideOpsCustomer>
  {
    [Create]
    protected override void Create(GeneratedDispatchCriteria<OverrideOpsCustomer> criteria)
      => GeneratedDispatchLog.Calls.Add("OverrideOpsCustomer.Create");
  }

  public partial class OverrideChildBase<T> : BusinessBase<T>
    where T : OverrideChildBase<T>
  {
    [CreateChild]
    protected virtual void CreateChild(INullCriteriaParent parent, object sibling)
      => GeneratedDispatchLog.Calls.Add("OverrideChildBase.CreateChild");
  }

  // Not partial; overrides a child create whose second argument is null.
  public class OverrideChild : OverrideChildBase<OverrideChild>
  {
    [CreateChild]
    protected override void CreateChild(INullCriteriaParent parent, object sibling)
      => GeneratedDispatchLog.Calls.Add($"OverrideChild.CreateChild({(parent is null ? "null" : "parent")}, {sibling ?? "null"})");
  }
}
