#if !NETFX_CORE && !XAMARIN && !MAUI && !AVALONIA
//-----------------------------------------------------------------------
// <copyright file="TriggerMethodResolver.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Finds the target method invoked by TriggerAction and InvokeMethod</summary>
//-----------------------------------------------------------------------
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
    /// <returns>
    /// The method to invoke, or <see langword="null"/> when no method has
    /// that name. When the name has exactly one method with an unsupported
    /// signature, that method is returned so the caller reports it.
    /// </returns>
    /// <exception cref="NotSupportedException">The name is overloaded and no overload has a supported signature.</exception>
    public static System.Reflection.MethodInfo? FindMethod(Type targetType, string methodName)
    {
      var candidates = targetType.GetMethods().Where(m => m.Name == methodName).ToArray();
      if (candidates.Length == 0)
        return null;

      var result = candidates.FirstOrDefault(IsExecuteSignature)
        ?? candidates.FirstOrDefault(m => m.GetParameters().Length == 0);
      if (result != null)
        return result;

      if (candidates.Length == 1)
        return candidates[0];

      throw new NotSupportedException(Properties.Resources.ExecuteBadParams);
    }

    private static bool IsExecuteSignature(System.Reflection.MethodInfo method)
    {
      var p = method.GetParameters();
      return p.Length == 2
        && p[0].ParameterType.IsAssignableFrom(typeof(object))
        && p[1].ParameterType.IsAssignableFrom(typeof(ExecuteEventArgs));
    }
  }
}
#endif
