//-----------------------------------------------------------------------
// <copyright file="DataPortalOperationHelper.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Runtime support for source-generated data portal dispatch</summary>
//-----------------------------------------------------------------------

using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Csla.Core;
using Csla.Properties;
using Csla.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Csla.Server
{
  /// <summary>
  /// Runtime support used by source-generated data portal operation
  /// dispatch code. Not intended to be called directly.
  /// </summary>
  [EditorBrowsable(EditorBrowsableState.Never)]
  public static class DataPortalOperationHelper
  {
    private static readonly ConcurrentDictionary<(Type Mapping, Type Target), bool> _knowsAllOperations = new();

    /// <summary>
    /// Throws when a synchronous data portal call on the client
    /// tries to invoke an asynchronous operation method, matching
    /// the behavior of reflection-based dispatch.
    /// </summary>
    /// <param name="target">Business object declaring the method.</param>
    /// <param name="isSync">True if the client made a synchronous call.</param>
    /// <param name="serviceProvider">Current service provider.</param>
    /// <param name="methodName">Name of the operation method.</param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> or <paramref name="serviceProvider"/> is <see langword="null"/>.</exception>
    public static void ThrowIfAsyncMethodOnSyncClient(object target, bool isSync, IServiceProvider serviceProvider, string methodName)
    {
      if (target is null)
        throw new ArgumentNullException(nameof(target));
      if (serviceProvider is null)
        throw new ArgumentNullException(nameof(serviceProvider));

      if (!isSync)
        return;

      if (serviceProvider.GetService<ApplicationContext>() is { ExecutionLocation: ApplicationContext.ExecutionLocations.Server })
        return;

      throw CreateCallMethodException(target, methodName,
        new NotSupportedException(string.Format(Resources.AsyncMethodOnSyncClientNotAllowed, methodName)));
    }

    /// <summary>
    /// Wraps an exception thrown by an operation method in a
    /// <see cref="CallMethodException"/>, matching the behavior of
    /// reflection-based dispatch. Because the exception is wrapped, an
    /// operation method that throws <see cref="DataPortalOperationNotSupportedException"/>
    /// is not mistaken for an unmatched generated dispatch.
    /// </summary>
    /// <param name="target">Business object declaring the method.</param>
    /// <param name="methodName">Name of the operation method.</param>
    /// <param name="exception">Exception thrown by the operation method.</param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    public static Exception CreateCallMethodException(object target, string methodName, Exception exception)
    {
      if (target is null)
        throw new ArgumentNullException(nameof(target));

      return new CallMethodException(target.GetType().Name + "." + methodName + " " + Resources.MethodCallFailed, exception);
    }

    /// <summary>
    /// Gets the key of a criteria type in a data portal operation name, as
    /// the data portal computes it. Generated name-based dispatch uses it for
    /// criteria types that depend on a type parameter, whose operation name
    /// is only known at run time.
    /// </summary>
    /// <param name="type">Criteria parameter type.</param>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
    public static string GetOperationTypeKey(Type type)
    {
      if (type is null)
        throw new ArgumentNullException(nameof(type));

      return DataPortalOperationNameHelper.GetTypeKey(type);
    }

    /// <summary>
    /// Returns true when the generated mapping of <paramref name="mappingType"/>
    /// knows every data portal operation method of <paramref name="target"/>:
    /// the target is of that type, or no type between the target's type and
    /// <paramref name="mappingType"/> declares an operation method other than
    /// an override of an operation method. A subclass that declares operation
    /// methods but has no generated mapping of its own (it is not partial)
    /// uses the mapping of its base class, which cannot take those methods
    /// into account, so the data portal then uses reflection-based dispatch
    /// for all of its calls (see <see cref="IDataPortalOperationMappingScope"/>). Overrides need no such care: the mapping
    /// calls the overridden method virtually, which runs the override.
    /// </summary>
    /// <param name="mappingType">Type whose generated code implements the mapping.</param>
    /// <param name="target">Business object the data portal operation is invoked on.</param>
    /// <exception cref="ArgumentNullException"><paramref name="mappingType"/> or <paramref name="target"/> is <see langword="null"/>.</exception>
    public static bool KnowsAllOperations(Type mappingType, object target)
    {
      if (mappingType is null)
        throw new ArgumentNullException(nameof(mappingType));
      if (target is null)
        throw new ArgumentNullException(nameof(target));

      var targetType = target.GetType();
      if (targetType == mappingType)
        return true;

      return _knowsAllOperations.GetOrAdd((mappingType, targetType), static key => !DeclaresOperationsBelow(key.Target, key.Mapping));
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = TrimmingMessages.BaseTypeWalkJustification)]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = TrimmingMessages.BaseTypeWalkJustification)]
    private static bool DeclaresOperationsBelow(Type type, Type mappingType)
    {
      const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
      for (var current = type; current is not null && current != mappingType; current = current.BaseType)
      {
        foreach (var method in current.GetMethods(flags))
        {
          if (method.IsDefined(typeof(DataPortalOperationAttribute), inherit: false) && !OverridesOperation(method))
            return true;
        }
      }
      return false;
    }

    // An override of an operation method is not a new operation: the generated
    // mapping that knows the overridden method calls it virtually, so the
    // call reaches the override. If the overridden method is declared below
    // the mapping type, the walk counts it where it is declared.
    private static bool OverridesOperation(System.Reflection.MethodInfo method)
    {
      var baseDefinition = method.GetBaseDefinition();
      return baseDefinition.DeclaringType != method.DeclaringType
        && baseDefinition.IsDefined(typeof(DataPortalOperationAttribute), inherit: false);
    }
  }
}
