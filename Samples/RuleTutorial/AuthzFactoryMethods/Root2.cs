// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Root2.cs" company="Marimer LLC">
//   Copyright (c) Marimer LLC. All rights reserved. Website: http://www.lhotka.net/cslanet
// </copyright>
//  <summary>
//   The root 2.
// </summary>
// --------------------------------------------------------------------------------------------------------------------


using System;

using Csla;
using Csla.Rules;
using Csla.Rules.CommonRules;

namespace AuthzFactoryMethods
{
  /// <summary>
  /// The root 2.
  /// </summary>
  [Serializable]
  public partial class Root2 : BusinessBase<Root2>
  {
    #region Business Rules

    /// <summary>
    /// The add object authorization rules.
    /// </summary>
    [ObjectAuthorizationRules]
    private static void AddObjectAuthorizationRules()
    {
     BusinessRules.AddRule(typeof(Root2), new IsInRole(AuthorizationActions.EditObject, "nobody"));
    }

    #endregion

    #region Factory Methods

    /// <summary>
    /// The new editable root.
    /// </summary>
    /// <returns>
    /// </returns>
    public static async Task<Root2> NewEditableRootAsync()
    {
      var portal = Program.ApplicationContext.GetRequiredService<IDataPortal<Root2>>();
      return await portal.CreateAsync();
    }

    /// <summary>
    /// Prevents a default instance of the <see cref="Root2"/> class from being created.
    /// </summary>
    public Root2()
    { /* Require use of factory methods */ }

    #endregion

    #region Data Access

    [Create]
    private async Task DataPortal_Create()
    {
      await BusinessRules.CheckRulesAsync();
    }

    #endregion
  }
}
