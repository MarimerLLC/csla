#if !NETFX_CORE && !XAMARIN && !MAUI && !AVALONIA
//-----------------------------------------------------------------------
// <copyright file="TriggerMethodResolver.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Finds the target method invoked by TriggerAction and InvokeMethod</summary>
//-----------------------------------------------------------------------
using System.Diagnostics;

namespace Csla.Xaml
{
  /// <summary>
  /// Finds the target method invoked by <see cref="TriggerAction"/>
  /// and <see cref="InvokeMethod"/>, choosing among overloads.
  /// </summary>
  internal static class TriggerMethodResolver
  {
    /// <summary>
    /// Gets the public method named <paramref name="methodName"/> that
    /// a trigger can call: preferably one taking (sender, <see cref="ExecuteEventArgs"/>),
    /// otherwise a parameterless one.
    /// </summary>
    /// <param name="targetType">Type declaring the method.</param>
    /// <param name="methodName">Name of the method.</param>
    /// <param name="senderType">Type of the sender the trigger passes.</param>
    /// <returns>
    /// The method to invoke, or <see langword="null"/> when no method has
    /// that name. When the name has exactly one method with an unsupported
    /// signature, that method is returned so the caller reports it.
    /// </returns>
    /// <exception cref="NotSupportedException">The name is overloaded and no single overload has a supported signature.</exception>
    public static System.Reflection.MethodInfo? FindMethod(Type targetType, string methodName, Type senderType)
    {
      var all = targetType.GetMethods().Where(m => m.Name == methodName).ToArray();
      if (all.Length == 0)
        return null;

      var candidates = all.Where(m => !m.ContainsGenericParameters).ToArray();

      // prefer an exact ExecuteEventArgs parameter over a base type such as EventArgs
      var execute = candidates
        .Where(m => IsExecuteSignature(m, senderType))
        .GroupBy(m => m.GetParameters()[1].ParameterType == typeof(ExecuteEventArgs) ? 0 : 1)
        .OrderBy(g => g.Key)
        .FirstOrDefault()?
        .ToArray();
      if (execute is { Length: 1 })
        return execute[0];
      if (execute is { Length: > 1 })
        throw Unsupported($"More than one overload of '{methodName}' on '{targetType}' takes (sender, {nameof(ExecuteEventArgs)}); the trigger can't choose between them.");

      var parameterless = candidates.FirstOrDefault(m => m.GetParameters().Length == 0);
      if (parameterless != null)
        return parameterless;

      if (all.Length == 1)
        return all[0];

      throw Unsupported($"No overload of '{methodName}' on '{targetType}' can be called by a trigger. Expected {methodName}(object sender, {nameof(ExecuteEventArgs)} e) or {methodName}().");
    }

    /// <summary>
    /// Surfaces a fault from an async target method on the
    /// current synchronization context (the UI dispatcher), as
    /// an exception from a synchronous target method would be.
    /// </summary>
    /// <param name="result">Value returned by the target method.</param>
    public static void ObserveResult(object? result)
    {
      if (result is Task task)
        Observe(task);
    }

    private static async void Observe(Task task)
    {
      try
      {
        await task;
      }
      catch (OperationCanceledException)
      {
        // a cancelled operation isn't an error
      }
    }

    private static bool IsExecuteSignature(System.Reflection.MethodInfo method, Type senderType)
    {
      var p = method.GetParameters();
      return p.Length == 2
        && p[0].ParameterType.IsAssignableFrom(senderType)
        && p[1].ParameterType.IsAssignableFrom(typeof(ExecuteEventArgs));
    }

    private static NotSupportedException Unsupported(string message)
    {
      Trace.TraceError("Csla.Xaml trigger error: {0}", message);
      return new NotSupportedException(message);
    }
  }
}
#endif
