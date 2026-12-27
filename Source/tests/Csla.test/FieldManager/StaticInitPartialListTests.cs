//-----------------------------------------------------------------------
// <copyright file="StaticInitPartialListTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Tests that reading registered properties while a static initializer is still running returns the full list</summary>
//-----------------------------------------------------------------------

using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Test.FieldManager
{
  /// <summary>
  /// The first use of a business type runs its static initializer, which
  /// registers the type's properties. A reader that arrives while the
  /// initializer is still running must wait for it to finish, so the list
  /// it reads holds every registered property and not only the ones
  /// registered so far (#5223).
  /// </summary>
  /// <remarks>
  /// Static initialization happens once per process, so every test below uses
  /// its own type and its own gate; nothing is shared between tests.
  /// </remarks>
  [TestClass]
  public class StaticInitPartialListTests
  {
    [TestMethod]
    public async Task RegisteredPropertiesWhileStaticInitializerRuns_ReturnFullList()
    {
      var properties = await ReadWhileStaticInitializerPaused(
        PartialListGate.Initializing,
        PartialListGate.Release,
        () => _ = PartialListRoot.FirstProperty,
        () => Csla.Core.FieldManager.PropertyInfoManager.GetRegisteredProperties(typeof(PartialListRoot)));

      properties.Select(p => p.Name).Should().Contain(nameof(PartialListRoot.First), "the first property was not registered");
      properties.Select(p => p.Name).Should().Contain(nameof(PartialListRoot.Second), "the copy missed the property registered after the gate (#5223)");
    }

    [TestMethod]
    public async Task RegisteredPropertyWhileStaticInitializerRuns_FindsLaterProperty()
    {
      var property = await ReadWhileStaticInitializerPaused(
        PartialListFindGate.Initializing,
        PartialListFindGate.Release,
        () => _ = PartialListFindRoot.FirstProperty,
        () => Csla.Core.FieldManager.PropertyInfoManager.GetRegisteredProperty(typeof(PartialListFindRoot), nameof(PartialListFindRoot.Second)));

      property.Should().NotBeNull("the property registered after the gate was not found (#5223)");
    }

    /// <summary>
    /// Starts the type's static initializer on one thread and holds it at
    /// its gate. Runs <paramref name="read"/> on a second thread, and keeps the
    /// gate closed until that reader has started and had a second to return;
    /// the gate is always released, with bounded waits. A reader that returns
    /// while the initializer is still paused did not wait for it, which fails
    /// the test.
    /// </summary>
    private static async Task<T> ReadWhileStaticInitializerPaused<T>(
      ManualResetEventSlim initializing,
      ManualResetEventSlim release,
      Action touchType,
      Func<T> read)
    {
      Task first;
      var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
      bool returnedWhilePaused;
      try
      {
        // the first thread starts the type's static initializer,
        // which pauses at the gate until the test releases it
        first = Task.Run(touchType);

        var initialized = initializing.Wait(TimeSpan.FromSeconds(10));
        initialized.Should().BeTrue("the type's static initializer never started");

        // the second thread reads while the first thread's static
        // initializer is still paused at the gate
        using var reading = new ManualResetEventSlim();
        var reader = new Thread(() =>
        {
          try
          {
            reading.Set();
            result.SetResult(read());
          }
          catch (Exception ex)
          {
            result.SetException(ex);
          }
        })
        {
          IsBackground = true
        };
        reader.Start();

        var started = reading.Wait(TimeSpan.FromSeconds(10));
        started.Should().BeTrue("the reader thread never started");

        // the runtime's wait for another thread's static constructor is not
        // visible in the reader's ThreadState, so give the reader a generous
        // window to return; a reader that waits for the initializer cannot
        // return before the gate is released, however long the window is
        Task.WhenAny(result.Task, Task.Delay(TimeSpan.FromSeconds(1))).Wait();

        returnedWhilePaused = result.Task.IsCompleted;
      }
      finally
      {
        release.Set();
      }

      var both = Task.WhenAll(first, result.Task);
      var completed = await Task.WhenAny(both, Task.Delay(TimeSpan.FromSeconds(15)));

      completed.Should().BeSameAs(both, "reading registered properties while the static initializer ran hung (#5223)");

      // surface any failure from the operations themselves
      await both;

      returnedWhilePaused.Should().BeFalse("the reader returned while the static initializer was still running, so it did not wait for it (#5223)");

      return await result.Task;
    }

    [TestMethod]
    public async Task RegisteredPropertiesFromOwnStaticInitializer_DoNotDeadlock()
    {
      // touching the type runs its static initializer, which reads the
      // registered properties of the type from within the initializer itself
      var first = Task.Run(() =>
      {
        _ = PartialListSelfRoot.FirstProperty;
      });

      var completed = await Task.WhenAny(first, Task.Delay(TimeSpan.FromSeconds(15)));

      completed.Should().BeSameAs(first, "reading registered properties from the static initializer of the same type deadlocked (#5223)");

      // surface any failure from the operation itself
      await first;

      PartialListSelfRoot.RegisteredCount.Should().Be(1, "the static initializer did not see the property it registered");
    }
  }

  /// <summary>
  /// A business object whose static initializer registers one property,
  /// pauses at the gate, then registers a second one, so another thread can
  /// read the registered properties while the initializer is still running
  /// (#5223). Static field initializers run in declaration order, so First
  /// is registered before the gate fires and Second after it.
  /// </summary>
  [Serializable]
  public class PartialListRoot : BusinessBase<PartialListRoot>
  {
    public static readonly PropertyInfo<string> FirstProperty = RegisterProperty<string>(nameof(First));

    private static readonly bool _slow = PartialListGate.Pause();

    public static readonly PropertyInfo<string> SecondProperty = RegisterProperty<string>(nameof(Second));

    public string First
    {
      get => GetProperty(FirstProperty);
      set => SetProperty(FirstProperty, value);
    }

    public string Second
    {
      get => GetProperty(SecondProperty);
      set => SetProperty(SecondProperty, value);
    }
  }

  /// <summary>
  /// Signals that a static initializer has started, and holds it there
  /// until the test releases it, so a reader is sure to arrive while the
  /// initializer is still running.
  /// </summary>
  public static class PartialListGate
  {
    public static readonly ManualResetEventSlim Initializing = new();
    public static readonly ManualResetEventSlim Release = new();

    public static bool Pause()
    {
      Initializing.Set();
      if (!Release.Wait(TimeSpan.FromSeconds(15)))
        throw new TimeoutException("the test never released the static initializer");
      return true;
    }
  }

  /// <summary>
  /// A business object whose static initializer registers one property,
  /// pauses at the gate, then registers a second one, so another thread can
  /// look up the second property while the initializer is still running
  /// (#5223).
  /// </summary>
  [Serializable]
  public class PartialListFindRoot : BusinessBase<PartialListFindRoot>
  {
    public static readonly PropertyInfo<string> FirstProperty = RegisterProperty<string>(nameof(First));

    private static readonly bool _slow = PartialListFindGate.Pause();

    public static readonly PropertyInfo<string> SecondProperty = RegisterProperty<string>(nameof(Second));

    public string First
    {
      get => GetProperty(FirstProperty);
      set => SetProperty(FirstProperty, value);
    }

    public string Second
    {
      get => GetProperty(SecondProperty);
      set => SetProperty(SecondProperty, value);
    }
  }

  /// <summary>
  /// Signals that a static initializer has started, and holds it there
  /// until the test releases it, so a reader is sure to arrive while the
  /// initializer is still running.
  /// </summary>
  public static class PartialListFindGate
  {
    public static readonly ManualResetEventSlim Initializing = new();
    public static readonly ManualResetEventSlim Release = new();

    public static bool Pause()
    {
      Initializing.Set();
      if (!Release.Wait(TimeSpan.FromSeconds(15)))
        throw new TimeoutException("the test never released the static initializer");
      return true;
    }
  }

  /// <summary>
  /// A business object whose static initializer reads the registered
  /// properties of its own type after registering a property. Waiting for
  /// the initializer must not deadlock on the thread running it (#5223).
  /// </summary>
  [Serializable]
  public class PartialListSelfRoot : BusinessBase<PartialListSelfRoot>
  {
    public static readonly PropertyInfo<string> FirstProperty = RegisterProperty<string>(nameof(First));

    public static readonly int RegisteredCount = Csla.Core.FieldManager.PropertyInfoManager.GetRegisteredProperties(typeof(PartialListSelfRoot)).Count;

    public string First
    {
      get => GetProperty(FirstProperty);
      set => SetProperty(FirstProperty, value);
    }
  }
}
