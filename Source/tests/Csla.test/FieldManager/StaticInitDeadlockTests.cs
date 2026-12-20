//-----------------------------------------------------------------------
// <copyright file="StaticInitDeadlockTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Tests that two threads using a business type for the first time do not deadlock</summary>
//-----------------------------------------------------------------------

using AwesomeAssertions;
using Csla.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Test.FieldManager
{
  /// <summary>
  /// The first use of a business type runs its static initializer, which
  /// registers the type's properties. When a second thread reaches the
  /// same type while the initializer runs, CSLA must not hold any of its
  /// locks while waiting for the initializer to complete (#5217).
  /// </summary>
  /// <remarks>
  /// Static initialization happens once per process, so every test below uses
  /// its own type and its own gate; nothing is shared between tests.
  /// </remarks>
  [TestClass]
  public class StaticInitDeadlockTests
  {
    [TestMethod]
    public async Task TwoThreadsUsingCommandForFirstTime_DoNotDeadlock()
    {
      using var host = CslaTestHost.Create();

      // the first thread starts the command type's static initializer,
      // which pauses at the gate below
      var first = Task.Run(() => host.GetDataPortal<FirstUseLookupCommand>().ExecuteAsync(true));

      var initialized = FirstUseGate.Initializing.Wait(TimeSpan.FromSeconds(10));
      initialized.Should().BeTrue("the command's static initializer never started");

      // the second thread uses the same type for the first time while the
      // first thread's static initializer is still running
      var second = Task.Run(() => host.GetDataPortal<FirstUseLookupCommand>().ExecuteAsync(false));

      var both = Task.WhenAll(first, second);
      var completed = await Task.WhenAny(both, Task.Delay(TimeSpan.FromSeconds(15)));

      completed.Should().BeSameAs(both, "two threads using the command type for the first time deadlocked (#5217)");

      // surface any failure from the operations themselves
      await both;
    }

    [TestMethod]
    public async Task RegisteredPropertiesWhileStaticInitializerRuns_DoNotDeadlock()
    {
      // the first thread starts the type's static initializer,
      // which pauses at the gate below
      var first = Task.Run(() =>
      {
        _ = FirstUseCacheRoot.NameProperty;
      });

      var initialized = FirstUseCacheGate.Initializing.Wait(TimeSpan.FromSeconds(10));
      initialized.Should().BeTrue("the type's static initializer never started");

      // the second thread reads the registered properties of the same type
      // while the first thread's static initializer is still running
      var second = Task.Run(() => Csla.Core.FieldManager.PropertyInfoManager.GetRegisteredProperties(typeof(FirstUseCacheRoot)));

      var both = Task.WhenAll(first, second);
      var completed = await Task.WhenAny(both, Task.Delay(TimeSpan.FromSeconds(15)));

      completed.Should().BeSameAs(both, "reading registered properties while the static initializer ran deadlocked (#5217)");

      // surface any failure from the operations themselves
      await both;

      var properties = await second;
      properties.Select(p => p.Name).Should().Contain(nameof(FirstUseCacheRoot.Name), "the property was not registered");
    }

    [TestMethod]
    public async Task FieldManagerCreatedWhileStaticInitializerRuns_DoNotDeadlock()
    {
      using var host = CslaTestHost.Create();

      // the first thread starts the type's static initializer,
      // which pauses at the gate below
      var first = Task.Run(() =>
      {
        _ = FirstUseConsolidatedRoot.NameProperty;
      });

      var initialized = FirstUseConsolidatedGate.Initializing.Wait(TimeSpan.FromSeconds(10));
      initialized.Should().BeTrue("the type's static initializer never started");

      // the second thread creates an instance - and with it the field
      // manager - through the data portal while the first thread's static
      // initializer is still running; it must start only after the gate
      // fired, so that the initializer is definitely in progress
      var second = Task.Run(async () =>
      {
        var root = await host.GetDataPortal<FirstUseConsolidatedRoot>().CreateAsync();
        return root.CountRegisteredProperties();
      });

      var both = Task.WhenAll(first, second);
      var completed = await Task.WhenAny(both, Task.Delay(TimeSpan.FromSeconds(15)));

      completed.Should().BeSameAs(both, "creating the field manager while the static initializer ran deadlocked (#5217)");

      // surface any failure from the operations themselves
      await both;

      var count = await second;
      count.Should().BeGreaterThanOrEqualTo(1, "the registered properties were not available to the field manager");
    }
  }

  /// <summary>
  /// A command whose static initializer is slow, so another thread can use
  /// the command type for the first time while the initializer runs.
  /// </summary>
  [Serializable]
  public class FirstUseLookupCommand : CommandBase<FirstUseLookupCommand>
  {
    private static readonly bool _slow = FirstUseGate.Pause();

    public static readonly PropertyInfo<bool> ExistsProperty = RegisterProperty<bool>(nameof(Exists));

    public bool Exists => ReadProperty(ExistsProperty);

    [Execute]
    private void Execute(bool exists)
    {
      if (!exists)
        return;

      LoadProperty(ExistsProperty, true);
    }
  }

  /// <summary>
  /// Signals that a static initializer has started, and holds it there
  /// long enough for another thread to arrive.
  /// </summary>
  public static class FirstUseGate
  {
    public static readonly ManualResetEventSlim Initializing = new();

    public static bool Pause()
    {
      Initializing.Set();
      Thread.Sleep(1000);
      return true;
    }
  }

  /// <summary>
  /// A business object whose static initializer is slow, so another thread
  /// can read its registered properties while the initializer runs.
  /// </summary>
  [Serializable]
  public class FirstUseCacheRoot : BusinessBase<FirstUseCacheRoot>
  {
    private static readonly bool _slow = FirstUseCacheGate.Pause();

    public static readonly PropertyInfo<string> NameProperty = RegisterProperty<string>(nameof(Name));

    public string Name
    {
      get => GetProperty(NameProperty);
      set => SetProperty(NameProperty, value);
    }
  }

  /// <summary>
  /// Signals that a static initializer has started, and holds it there
  /// long enough for another thread to arrive.
  /// </summary>
  public static class FirstUseCacheGate
  {
    public static readonly ManualResetEventSlim Initializing = new();

    public static bool Pause()
    {
      Initializing.Set();
      Thread.Sleep(1000);
      return true;
    }
  }

  /// <summary>
  /// A business object whose static initializer is slow, so another thread
  /// can create an instance - and with it the field manager - while the
  /// initializer runs.
  /// </summary>
  [Serializable]
  public class FirstUseConsolidatedRoot : BusinessBase<FirstUseConsolidatedRoot>
  {
    private static readonly bool _slow = FirstUseConsolidatedGate.Pause();

    public static readonly PropertyInfo<string> NameProperty = RegisterProperty<string>(nameof(Name));

    public string Name
    {
      get => GetProperty(NameProperty);
      set => SetProperty(NameProperty, value);
    }

    public int CountRegisteredProperties() => FieldManager.GetRegisteredProperties().Count;

    [Create]
    private void Create() { }
  }

  /// <summary>
  /// Signals that a static initializer has started, and holds it there
  /// long enough for another thread to arrive.
  /// </summary>
  public static class FirstUseConsolidatedGate
  {
    public static readonly ManualResetEventSlim Initializing = new();

    public static bool Pause()
    {
      Initializing.Set();
      Thread.Sleep(1000);
      return true;
    }
  }
}