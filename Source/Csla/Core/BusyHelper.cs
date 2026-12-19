//-----------------------------------------------------------------------
// <copyright file="INotifyBusy.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Interface defining an object that notifies when it</summary>
//-----------------------------------------------------------------------

using System.Runtime.CompilerServices;

namespace Csla.Core
{
  /// <summary>
  /// Helper class for busy related functionality spread across different business type implementations.
  /// </summary>
  public static class BusyHelper 
  {
    internal static async Task WaitForIdleAsTimeout(Func<CancellationToken, Task> operation, Type source, string methodName, TimeSpan timeout)
    {
      try
      {
        using var cts = timeout.ToCancellationTokenSource();
        await operation(cts.Token);
      }
      catch (TaskCanceledException tcex)
      {
        throw new TimeoutException($"{source.GetType().FullName}.{methodName} - {timeout}.", tcex);
      }
    }

    /// <summary>
    /// Waits for the specified <see cref="INotifyBusy"/> object to become idle within the specified timeout.
    /// </summary>
    /// <param name="source">The <see cref="INotifyBusy"/> object to wait for.</param>
    /// <param name="timeout">The timeout duration.</param>
    /// <param name="methodName">The name of the calling method.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    /// <exception cref="TimeoutException">Thrown when the specified timeout is exceeded.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static async Task WaitForIdle(INotifyBusy source, TimeSpan timeout, [CallerMemberName] string methodName = "")
    {
      if (source is null)
        throw new ArgumentNullException(nameof(source));

      try
      {
        using var cts = timeout.ToCancellationTokenSource();
        await WaitForIdle(source, cts.Token, methodName);
      }
      catch (TaskCanceledException tcex)
      {
        throw new TimeoutException($"{source.GetType().FullName}.{methodName} - {timeout}.", tcex);
      }
    }

    /// <summary>
    /// Waits for the specified <see cref="INotifyBusy"/> object to become idle.
    /// </summary>
    /// <param name="source">The <see cref="INotifyBusy"/> object to wait for.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <param name="methodName">The name of the calling method.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public static async Task WaitForIdle(INotifyBusy source, CancellationToken ct, [CallerMemberName] string methodName = "")
    {
      if (source is null)
        throw new ArgumentNullException(nameof(source));

      if (!source.IsBusy)
      {
        return;
      }

      // run the caller's continuation asynchronously, never inline in the
      // code that raised BusyChanged (such as async rule completion)
      var tcs = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
      try
      {
        source.BusyChanged += ObserverForIsBusyChange;

        // The completer writes IsBusy before it reads the handler list, so
        // without a fence between subscribing and re-reading IsBusy both
        // sides of that store-load race can be missed and the wakeup is
        // lost (#5218). A full barrier here orders the subscribe before
        // the re-read for every INotifyBusy implementation, not just the
        // CSLA ones.
        Interlocked.MemoryBarrier();
        if (!source.IsBusy)
        {
          return;
        }

        // Backstop: re-check IsBusy periodically in case the wakeup is
        // lost anyway (a completer that does not fence, or a second
        // completer whose change is not yet visible). The delay starts
        // at 10 ms and doubles to a 200 ms cap, so a missed event costs
        // at most one delay. The code deliberately avoids Task.WaitAsync
        // so it compiles for every target framework of Csla.
        var delay = TimeSpan.FromMilliseconds(10);
        // a poll can land in the window after _isBusy is cleared while the
        // completer is still raising its last notifications; only trust the
        // poll when two polls in a row see the object idle
        var wasIdle = false;
        while (true)
        {
          // link ct so the delay stops when the caller cancels; cancel
          // it when the wakeup wins so no timer leaks
          using var delayCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
          var delayTask = Task.Delay(delay, delayCts.Token);
          var finishedTask = await Task.WhenAny(tcs.Task, delayTask).ConfigureAwait(false);
          delayCts.Cancel();
          if (ReferenceEquals(finishedTask, tcs.Task))
          {
            // completed with a result (the object went idle), or canceled
            // (ct fired); awaiting rethrows the cancellation, which the
            // timeout overloads turn into a TimeoutException
            await tcs.Task.ConfigureAwait(false);
            return;
          }

          if (ct.IsCancellationRequested)
          {
            // ct fired during the delay; throw the TaskCanceledException
            // from a task of our own, so an idle event that completed the
            // tcs in the meantime cannot turn the cancellation into success
            await Task.FromCanceled(ct).ConfigureAwait(false);
            return;
          }

          // the delay elapsed without a wakeup: re-check IsBusy
          if (IsIdleForPoll(source))
          {
            if (wasIdle)
            {
              return;
            }
            wasIdle = true;
          }
          else
          {
            wasIdle = false;
          }

          delay = TimeSpan.FromMilliseconds(Math.Min(delay.TotalMilliseconds * 2, 200));
        }
      }
      finally
      {
        source.BusyChanged -= ObserverForIsBusyChange;
      }

      void ObserverForIsBusyChange(object sender, BusyChangedEventArgs e)
      {
        // this runs on the completer's thread (often inside async void rule
        // completion), possibly after WaitForIdle already returned and the
        // caller started changing child lists; an exception here would end
        // the process, so use the guarded read
        if (!e.Busy && IsIdleForPoll(source))
        {
          tcs.TrySetResult(null);
        }
      }
    }

    /// <summary>
    /// Reads IsBusy for the periodic re-check and for the BusyChanged
    /// handler. Both run on thread pool threads, and IsBusy of a list or a
    /// parent walks its children, so a child added or removed on another
    /// thread at that moment can make the walk throw (for example
    /// InvalidOperationException or NullReferenceException). Treat any
    /// exception as still busy and let the event or the next poll decide;
    /// the checks at the start of WaitForIdle still surface an IsBusy that
    /// always throws.
    /// </summary>
    private static bool IsIdleForPoll(INotifyBusy source)
    {
      try
      {
        return !source.IsBusy;
      }
      catch (Exception)
      {
        return false;
      }
    }
  }
}