//-----------------------------------------------------------------------
// <copyright file="OperationMethodModel.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>A data portal operation method for one operation attribute</summary>
//-----------------------------------------------------------------------

namespace Csla.Generator.AutoImplementProperties.CSharp.DataPortalOperations.Models
{
  /// <summary>
  /// Two operation methods that share an operation name. When
  /// <see cref="IsAmbiguous"/> is true the runtime cannot choose between
  /// the methods, and <see cref="Winner"/> is only the first declared.
  /// </summary>
  internal sealed record OperationCollision(OperationMethodModel Winner, OperationMethodModel Loser, bool IsAmbiguous);

  /// <summary>
  /// A data portal operation method as seen through one operation
  /// attribute. A method carrying several operation attributes
  /// yields one model per attribute.
  /// </summary>
  internal sealed record OperationMethodModel
  {
    public required string MethodName { get; init; }

    /// <summary>Method signature for diagnostics, e.g. "Fetch(int)".</summary>
    public string MethodDisplay { get; init; } = string.Empty;

    /// <summary>Operation kind, e.g. "Fetch" or "FetchChild".</summary>
    public required string Kind { get; init; }

    /// <summary>Fully qualified return type, e.g. "void".</summary>
    public required string ReturnTypeDisplay { get; init; }

    /// <summary>Returns Task, Task&lt;T&gt;, ValueTask or ValueTask&lt;T&gt;.</summary>
    public bool IsAsync { get; init; }

    /// <summary>All parameters, criteria and injected, in declaration order.</summary>
    public required EquatableArray<OperationParameterModel> Parameters { get; init; }

    /// <summary>Deterministic operation name, e.g. "Fetch__Int32".</summary>
    public required string OperationName { get; init; }

    /// <summary>
    /// When the criteria types use a type parameter, a C# expression that
    /// computes the operation name at run time, as the data portal does, e.g.
    /// <c>"Create__" + DataPortalOperationHelper.GetOperationTypeKey(typeof(MyCriteria&lt;T&gt;))</c>.
    /// Null when the name is known at compile time, or cannot be computed
    /// because a criteria type that uses a type parameter also uses dynamic.
    /// </summary>
    public string? RuntimeOperationNameExpression { get; init; }

    /// <summary>
    /// The start of the operation name that is known at compile time: the
    /// whole <see cref="OperationName"/> when it does not depend on a type
    /// parameter, otherwise the part before the key of the first type parameter.
    /// </summary>
    public string OperationNamePrefix { get; init; } = string.Empty;

    /// <summary>
    /// The end of the operation name that is known at compile time: the part
    /// after the key of the last type parameter, or an empty string when the
    /// name does not depend on a type parameter.
    /// </summary>
    public string OperationNameSuffix { get; init; } = string.Empty;

    public bool RunLocal { get; init; }

    public bool NoExtension { get; init; }

    public LocationInfo? Location { get; init; }

    /// <summary>
    /// How far up the inheritance chain the method is declared: 0 for a
    /// method declared by the type, 1 for one inherited from its base type,
    /// and so on. Like reflection-based dispatch, a method closer to the
    /// type is preferred.
    /// </summary>
    public int InheritanceDepth { get; init; }

    /// <summary>
    /// The generated code calls the inherited method as <c>base.Method(...)</c>
    /// because the type declares another member with the same name.
    /// </summary>
    public bool CallThroughBase { get; init; }

    /// <summary>
    /// The method is declared by a base type, not by the type itself. An
    /// inherited method the type overrides without repeating the operation
    /// attribute has an <see cref="InheritanceDepth"/> of 0 but is still
    /// inherited.
    /// </summary>
    public bool IsInherited { get; init; }

    /// <summary>
    /// The method takes a single <c>object[]</c> parameter, which receives
    /// the whole criteria array.
    /// </summary>
    public bool TakesCriteriaArray => Parameters.Count == 1 && Parameters[0].IsObjectArray;

    public IEnumerable<OperationParameterModel> CriteriaParameters => Parameters.Where(p => !p.IsInjected);

    public int CriteriaCount => Parameters.Count(p => !p.IsInjected);

    public int InjectCount => Parameters.Count(p => p.IsInjected);

    /// <summary>
    /// The method can be invoked from generated dispatch code. Methods
    /// taking a single object[] (which receive the whole criteria array)
    /// or ref/out parameters are left to the reflection-based path.
    /// </summary>
    public bool CanDispatch =>
      !Parameters.Any(p => p.RefKindPrefix is "ref " or "out ")
      && !TakesCriteriaArray;

    /// <summary>
    /// The generated code can call the method through the type's internal
    /// IDataPortalOperations interface. A method taking a private or
    /// protected nested type cannot be named by the interface, and an
    /// inherited method may be inaccessible or hidden by another member of
    /// the same name. Such a method is left out of the interface and of
    /// generated dispatch, and is called through reflection, but it still
    /// competes with the other methods when generated dispatch selects one.
    /// </summary>
    public bool CanCall { get; init; } = true;

    /// <summary>
    /// The generated code can name the criteria parameter types, for type
    /// checks that keep another method from capturing a call.
    /// </summary>
    public bool CanNameCriteriaTypes { get; init; } = true;

    /// <summary>
    /// The method can take part in name-based dispatch with a constant
    /// operation name. When criteria reference a type parameter the name
    /// depends on the type argument; see <see cref="CanDispatchByRuntimeName"/>.
    /// </summary>
    public bool CanDispatchByName => CanDispatch && !CriteriaParameters.Any(p => p.ContainsTypeParameter);

    /// <summary>
    /// The method can take part in name-based dispatch with an operation
    /// name computed at run time from its criteria types, which use a type
    /// parameter.
    /// </summary>
    public bool CanDispatchByRuntimeName => CanDispatch && RuntimeOperationNameExpression is not null;
  }
}
