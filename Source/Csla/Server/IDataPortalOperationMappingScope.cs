//-----------------------------------------------------------------------
// <copyright file="IDataPortalOperationMappingScope.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Tells whether generated dispatch applies to an object</summary>
//-----------------------------------------------------------------------

namespace Csla.Server
{
  /// <summary>
  /// Implemented by source-generated code next to
  /// <see cref="IDataPortalOperationMapping"/> and
  /// <see cref="IDataPortalOperationNamedMapping"/>, so the data portal can
  /// tell whether the generated mappings apply to an object before it calls
  /// them.
  /// </summary>
  public interface IDataPortalOperationMappingScope
  {
    /// <summary>
    /// Returns false when the generated mappings of this object do not know
    /// all of its data portal operation methods: the object is of a subclass
    /// that declares operation methods but has no generated code of its own
    /// (it is not partial). The data portal then uses reflection-based
    /// dispatch without calling the mappings.
    /// </summary>
    bool KnowsAllOperations();
  }
}
