//-----------------------------------------------------------------------
// <copyright file="DataPortalOperationHelper.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Runtime support for source-generated data portal dispatch</summary>
//-----------------------------------------------------------------------

using System.ComponentModel;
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
  }
}
