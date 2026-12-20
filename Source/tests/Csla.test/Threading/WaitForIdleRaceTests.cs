//-----------------------------------------------------------------------
// <copyright file="WaitForIdleRaceTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Tests that WaitForIdle cannot miss the last BusyChanged (#5218)</summary>
//-----------------------------------------------------------------------

using System.Collections.Concurrent;
using Csla.Core;
using Csla.Rules;
using Csla.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Test.Threading
{
  /// <summary>
  /// WaitForIdle reads IsBusy, subscribes to BusyChanged, reads IsBusy
  /// again, and then waits for the event. The completer writes IsBusy
  /// before it reads the handler list, so without fences on both sides a
  /// waiter can read "busy" while the completer sees no handler: the
  /// wakeup is lost and WaitForIdle times out on an idle object (#5218).
  /// The waiter now fences after subscribing, re-checks IsBusy
  /// periodically, and the BusyChanged handler list is maintained with a
  /// compare-exchange loop.
  /// </summary>
  [TestClass]
  public class WaitForIdleRaceTests
  {
    private static CslaTestHost _testHost;

    [ClassInitialize]
    public static void ClassInitialize(TestContext testContext)
    {
      _testHost = CslaTestHost.Create();
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
      _testHost?.Dispose();
    }

    /// <summary>
    /// A source that reports busy for the first N reads of IsBusy and idle
    /// afterwards, and never raises BusyChanged. Only the periodic re-check
    /// can end the wait; before the fix WaitForIdle waited for an event
    /// that never came and timed out.
    /// </summary>
    private sealed class LostWakeupSource : INotifyBusy
    {
      private int _busyReadsRemaining;

      public LostWakeupSource(int busyReads)
      {
        _busyReadsRemaining = busyReads;
      }

      public bool IsBusy => Interlocked.Decrement(ref _busyReadsRemaining) >= 0;

      public bool IsSelfBusy => true;

#pragma warning disable CS0067 // the events are never raised, by design
      public event BusyChangedEventHandler BusyChanged;

      public event EventHandler<Csla.Core.ErrorEventArgs> UnhandledAsyncException;
#pragma warning restore CS0067
    }

    /// <summary>
    /// A source that stays busy and never raises BusyChanged.
    /// </summary>
    private sealed class AlwaysBusySource : INotifyBusy
    {
      public bool IsBusy => true;

      public bool IsSelfBusy => true;

#pragma warning disable CS0067 // the events are never raised, by design
      public event BusyChangedEventHandler BusyChanged;

      public event EventHandler<Csla.Core.ErrorEventArgs> UnhandledAsyncException;
#pragma warning restore CS0067
    }

    [TestMethod]
    public async Task WaitForIdle_ReturnsWhenIdleWithoutBusyChanged()
    {
      // IsBusy reports busy for the first two reads (the initial check and
      // the re-check after subscribing) and idle afterwards, and no event
      // ever fires, so only the periodic re-check can end the wait; before
      // the fix this threw TimeoutException
      var source = new LostWakeupSource(busyReads: 2);

      await BusyHelper.WaitForIdle(source, TimeSpan.FromSeconds(10));
    }

    [TestMethod]
    public async Task WaitForIdle_PollThatThrowsInvalidOperation_KeepsWaiting()
    {
      // IsBusy of a list walks its children; a walk that collides with a
      // change on another thread throws, and the poll must not end the wait
      var source = new ThrowingThenIdleSource(throwingReads: 2);

      await BusyHelper.WaitForIdle(source, TimeSpan.FromSeconds(10));

      Assert.IsTrue(source.Reads > 4, $"IsBusy was read {source.Reads} times.");
    }

    /// <summary>
    /// Busy for the initial check and the re-check after subscribing, then
    /// throws InvalidOperationException for the next reads, then idle.
    /// </summary>
    private sealed class ThrowingThenIdleSource : INotifyBusy
    {
      private readonly int _throwingReads;
      private int _reads;

      public ThrowingThenIdleSource(int throwingReads)
      {
        _throwingReads = throwingReads;
      }

      public int Reads => Volatile.Read(ref _reads);

      public bool IsBusy
      {
        get
        {
          var read = Interlocked.Increment(ref _reads);
          if (read <= 2)
            return true;
          if (read <= 2 + _throwingReads)
            throw new InvalidOperationException("Collection was modified.");
          return false;
        }
      }

      public bool IsSelfBusy => true;

#pragma warning disable CS0067 // the events are never raised, by design
      public event BusyChangedEventHandler BusyChanged;

      public event EventHandler<Csla.Core.ErrorEventArgs> UnhandledAsyncException;
#pragma warning restore CS0067
    }

    [TestMethod]
    public async Task WaitForIdle_HandlerWhoseIsBusyReadThrows_DoesNotThrowToTheRaiser()
    {
      // The BusyChanged handler runs on the completer's thread, often inside
      // async void rule completion. If its IsBusy read throws (a child list
      // changed on another thread), the exception must not escape to the
      // code raising the event, or the process ends.
      var source = new ScriptedSource(true, true);
      var wait = BusyHelper.WaitForIdle(source, TimeSpan.FromSeconds(10));

      source.ReadThrows = new NullReferenceException();
      source.RaiseIdle();
      source.ReadThrows = new InvalidOperationException("Collection was modified.");
      source.RaiseIdle();
      source.ReadThrows = null;

      // the reads that threw counted as busy; the polls then see idle
      await wait;
    }

    [TestMethod]
    public async Task WaitForIdle_SingleIdlePoll_IsNotTrusted()
    {
      // initial check and re-check busy, then the polls see idle, busy,
      // idle, idle: only two idle polls in a row end the wait
      var source = new ScriptedSource(true, true, false, true, false, false);

      await BusyHelper.WaitForIdle(source, TimeSpan.FromSeconds(10));

      Assert.AreEqual(6, source.Reads);
    }

    /// <summary>
    /// Returns the scripted IsBusy values in order, then idle; throws
    /// ReadThrows instead while it is set. RaiseIdle raises BusyChanged
    /// with Busy = false, as a completing rule does.
    /// </summary>
    private sealed class ScriptedSource : INotifyBusy
    {
      private readonly bool[] _script;
      private int _reads;

      public ScriptedSource(params bool[] script)
      {
        _script = script;
      }

      public int Reads => Volatile.Read(ref _reads);

      public Exception ReadThrows { get; set; }

      public bool IsBusy
      {
        get
        {
          if (ReadThrows is { } ex)
            throw ex;
          var read = Interlocked.Increment(ref _reads);
          return read <= _script.Length && _script[read - 1];
        }
      }

      public bool IsSelfBusy => true;

      public event BusyChangedEventHandler BusyChanged;

#pragma warning disable CS0067 // never raised, by design
      public event EventHandler<Csla.Core.ErrorEventArgs> UnhandledAsyncException;
#pragma warning restore CS0067

      public void RaiseIdle() => BusyChanged?.Invoke(this, new BusyChangedEventArgs("Name", false));
    }

    [TestMethod]
    public async Task WaitForIdle_StillBusy_ThrowsTimeoutException()
    {
      var source = new AlwaysBusySource();

      await Assert.ThrowsExactlyAsync<TimeoutException>(
        () => BusyHelper.WaitForIdle(source, TimeSpan.FromMilliseconds(300)));
    }

    [TestMethod]
    public async Task WaitForIdle_Cancelled_ThrowsTaskCanceledException()
    {
      var source = new AlwaysBusySource();
      using var cts = new CancellationTokenSource();
      cts.CancelAfter(50);

      await Assert.ThrowsExactlyAsync<TaskCanceledException>(
        () => BusyHelper.WaitForIdle(source, cts.Token));
    }

    [TestMethod]
    public async Task ParallelAsyncRules_NeverTimeOutOnWaitForIdle()
    {
      var dataPortal = _testHost.GetDataPortal<SpinRuleRoot>();
      var workerCount = Math.Max(2, Environment.ProcessorCount / 2);
      var exceptions = new ConcurrentQueue<Exception>();
      using var timeLimit = new CancellationTokenSource(TimeSpan.FromSeconds(3));

      var workers = Enumerable.Range(0, workerCount)
        .Select(_ => Task.Run(async () =>
        {
          var random = new Random();
          while (!timeLimit.IsCancellationRequested)
          {
            try
            {
              var obj = dataPortal.Create();
              // setting Work sets the work value and triggers the async rule
              obj.Work = $"work-{random.Next()}";
              await obj.WaitForIdle(TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
              exceptions.Enqueue(ex);
            }
          }
        }))
        .ToArray();

      await Task.WhenAll(workers);

      Assert.AreEqual(0, exceptions.Count,
        $"WaitForIdle threw {exceptions.Count} exception(s):{Environment.NewLine}{string.Join(Environment.NewLine, exceptions.Select(e => e.ToString()))}");
    }
  }

  /// <summary>
  /// A business object whose async rule yields and then spins for a random
  /// amount of work, so completions land on thread pool threads at random
  /// times while other threads wait for idle.
  /// </summary>
  [Serializable]
  public class SpinRuleRoot : BusinessBase<SpinRuleRoot>
  {
    public static readonly PropertyInfo<string> WorkProperty = RegisterProperty<string>(nameof(Work));

    public string Work
    {
      get => GetProperty(WorkProperty);
      set => SetProperty(WorkProperty, value);
    }

    protected override void AddBusinessRules()
    {
      BusinessRules.AddRule(new SpinRule(WorkProperty));
    }

    [Create]
    private void Create()
    {
    }

    private sealed class SpinRule : BusinessRuleAsync
    {
      public SpinRule(IPropertyInfo primaryProperty)
        : base(primaryProperty)
      {
      }

      protected override async Task ExecuteAsync(IRuleContext context)
      {
        await Task.Yield();
        Thread.SpinWait(Random.Shared.Next(1, 1000));
      }
    }
  }
}