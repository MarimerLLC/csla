//-----------------------------------------------------------------------
// <copyright file="IncrementalDataPortalOperationsGenerator.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Source generator for data portal operation interfaces and dispatch</summary>
//-----------------------------------------------------------------------

using System.Collections.Immutable;
using System.Text;
using Csla.Generator.AutoImplementProperties.CSharp.DataPortalOperations.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Csla.Generator.AutoImplementProperties.CSharp.DataPortalOperations
{
  /// <summary>
  /// Incremental source generator that, for every partial class declaring
  /// data portal operation methods, generates a nested internal
  /// <c>IDataPortalOperations</c> interface naming each operation method and,
  /// for concrete classes, implementations of <c>IDataPortalOperationMapping</c>
  /// and <c>IDataPortalOperationNamedMapping</c>. A concrete partial class
  /// that declares no operation methods but inherits such a mapping gets
  /// its own, built from the operation methods it inherits.
  /// </summary>
  [Generator(LanguageNames.CSharp)]
  public class IncrementalDataPortalOperationsGenerator : IIncrementalGenerator
  {
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
      var types = GetOperationTypes(context)
        .SelectMany(static (types, _) => types)
        .Where(static t => t.Type.IsPartial)
        .WithTrackingName(TrackingNames.OperationTypes);

      // Diagnostics for these types are reported by DataPortalOperationsAnalyzer.
      context.RegisterSourceOutput(types, static (spc, model) => AddSource(spc, model));

      // Partial subclasses that declare no operation methods but would
      // otherwise dispatch through the mapping of a base class. They are
      // not part of GetOperationTypes, which also drives extension
      // generation for declared operation methods.
      var inheritingTypes = context.SyntaxProvider.CreateSyntaxProvider(
          predicate: static (node, _) => node is ClassDeclarationSyntax { BaseList: not null } declaration
            && declaration.Modifiers.Any(SyntaxKind.PartialKeyword),
          transform: static (ctx, ct) => ctx.SemanticModel.GetDeclaredSymbol(ctx.Node, ct) is INamedTypeSymbol type
            ? OperationDiscovery.GetInheritingType(type, (ClassDeclarationSyntax)ctx.Node, ctx.SemanticModel.Compilation, ct)
            : null)
        .Where(static m => m is not null)
        .Select(static (m, _) => m!)
        .WithTrackingName(TrackingNames.InheritingOperationTypes);

      context.RegisterSourceOutput(inheritingTypes, static (spc, model) => AddSource(spc, model));
    }

    private static void AddSource(SourceProductionContext context, OperationTypeModel model)
      => context.AddSource(
        $"{model.Type.HintName}.DataPortalOperations.g.cs",
        SourceText.From(DataPortalOperationsBuilder.Build(model), Encoding.UTF8));

    /// <summary>
    /// Discovers every type declaring data portal operation methods, grouped
    /// by type so a partial class spread across several files yields one model.
    /// </summary>
    internal static IncrementalValueProvider<EquatableArray<OperationTypeModel>> GetOperationTypes(IncrementalGeneratorInitializationContext context)
    {
      // A compilation without operation methods yields an empty array, not null.
      var kinds = OperationDiscovery.OperationKinds;
      var all = GetOperationMethods(context, kinds[0]);
      for (var i = 1; i < kinds.Length; i++)
      {
        all = all.Combine(GetOperationMethods(context, kinds[i]))
          .Select(static (pair, _) => pair.Left.AddRange(pair.Right));
      }

      // Inherited operation methods are added once per type, rather than
      // for each operation method the type declares.
      return all
        .Select(static (entries, ct) => OperationDiscovery.GroupByType(entries, ct))
        .WithTrackingName(TrackingNames.GroupOperationTypes)
        .Combine(context.CompilationProvider)
        .Select(static (pair, ct) => OperationDiscovery.AddInheritedMethods(pair.Left, pair.Right, ct))
        .WithTrackingName(TrackingNames.InheritedOperationMethods);
    }

    private static IncrementalValueProvider<ImmutableArray<OperationMethodEntry>> GetOperationMethods(IncrementalGeneratorInitializationContext context, string kind)
      => context.SyntaxProvider.ForAttributeWithMetadataName(
          OperationDiscovery.GetAttributeMetadataName(kind),
          predicate: static (node, _) => node is MethodDeclarationSyntax,
          transform: (ctx, ct) => OperationDiscovery.ExtractMethod(ctx, kind, ct))
        .Where(static e => e is not null)
        .Select(static (e, _) => e!)
        .WithTrackingName(TrackingNames.ExtractOperationMethods)
        .Collect();
  }
}
