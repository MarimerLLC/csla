//-----------------------------------------------------------------------
// <copyright file="CslaTestContextManager.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Context manager that seeds itself from the configured test principal</summary>
//-----------------------------------------------------------------------

using System.Security.Principal;

namespace Csla.Testing
{
  /// <summary>
  /// Application context manager for unit tests. Stores its state in
  /// <see cref="System.Threading.AsyncLocal{T}"/> fields, and seeds the current
  /// user from the <see cref="CslaTestPrincipal"/> registered for the test.
  /// </summary>
  /// <remarks>
  /// <para>
  /// State is held per async flow rather than in static fields, so tests using
  /// this manager do not have to be run serially.
  /// </para>
  /// <para>
  /// Seeding is what allows the principal to be configured at registration
  /// time. The principal is not assigned to an <see cref="ApplicationContext"/>
  /// after the container is built; instead the first code to ask for the
  /// current user gets the configured principal.
  /// </para>
  /// <para>
  /// Seeding happens per async flow. A principal assigned inside an async
  /// method is discarded when that method returns, so a flow that has no
  /// principal of its own is seeded again the first time it asks for the user.
  /// A user the test sets explicitly in a flow is not replaced in that flow. Like
  /// any <see cref="System.Threading.AsyncLocal{T}"/> value, a user set inside an
  /// async method is discarded when that method returns, and the caller then
  /// gets the configured principal again.
  /// </para>
  /// </remarks>
  public class CslaTestContextManager : Core.ApplicationContextManagerAsyncLocal
  {
    private readonly CslaTestPrincipal _testPrincipal;
    // tracked per async flow, alongside the principal it describes: an instance
    // field would stay set after an async method's principal had been discarded
    private readonly AsyncLocal<bool> _seeded = new();

    /// <summary>
    /// Creates a new instance of the type.
    /// </summary>
    /// <param name="testPrincipal">The principal the test is configured to run as.</param>
    /// <exception cref="ArgumentNullException"><paramref name="testPrincipal"/> is <see langword="null"/>.</exception>
    public CslaTestContextManager(CslaTestPrincipal testPrincipal)
    {
      _testPrincipal = testPrincipal ?? throw new ArgumentNullException(nameof(testPrincipal));
    }

    /// <summary>
    /// Gets the current user principal, seeding it from the configured test
    /// principal the first time a user is requested in an async flow that has
    /// no principal of its own.
    /// </summary>
    public override IPrincipal GetUser()
    {
      if (!_seeded.Value)
        SetUser(_testPrincipal.Principal);
      return base.GetUser();
    }

    /// <inheritdoc />
    public override void SetUser(IPrincipal principal)
    {
      base.SetUser(principal);
      // set only after the base call, so a null principal throws without
      // marking the flow as seeded
      _seeded.Value = true;
    }
  }
}
