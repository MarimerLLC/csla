//-----------------------------------------------------------------------
// <copyright file="GeneratedDispatchFallbackTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Generated dispatch of null criteria and of subclasses without operation methods</summary>
//-----------------------------------------------------------------------
using System.Runtime.ExceptionServices;
using Csla.Server;
using Csla.Testing;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Test.DataPortal
{
  /// <summary>
  /// Generated dispatch handles null criteria and partial subclasses that
  /// declare no operation methods, so the data portal does not throw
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
    [Create, RunLocal]
    protected virtual void Create(GeneratedDispatchCriteria<T> criteria) => GeneratedDispatchLog.Calls.Add("AppBase.Create");

    [Fetch]
    protected void Fetch(int id) => GeneratedDispatchLog.Calls.Add($"AppBase.Fetch({id})");
  }

  // Declares no operation methods; without its own generated mapping the
  // data portal uses the base class's, which cannot dispatch
  // Create(GeneratedDispatchCriteria<T>) by operation name.
  public partial class GeneratedDispatchCustomer : GeneratedDispatchAppBase<GeneratedDispatchCustomer>
  {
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
}
