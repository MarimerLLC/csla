//-----------------------------------------------------------------------
// <copyright file="DataPortalOperationsGeneratorTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
//-----------------------------------------------------------------------
using AwesomeAssertions;
using Csla.Generator.AutoImplementProperties.CSharp.DataPortalOperations;

namespace Csla.Generator.AutoImplementProperties.CSharp.Tests.DataPortalOperations
{
  [TestClass]
  public class DataPortalOperationsGeneratorTests : VerifyBase
  {
    [TestMethod(DisplayName = "Single Create operation with no parameters")]
    public async Task SingleCreateNoParams()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Create]
            private void Create() { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Single Fetch operation with one criteria parameter")]
    public async Task SingleFetchWithCriteria()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Operation method with Inject parameter")]
    public async Task OperationWithInjectParam()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public interface IDal { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Insert]
            private async Task Insert([Inject] IDal dal) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Operation method with Inject AllowNull parameter")]
    public async Task OperationWithInjectAllowNull()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public interface ILogger { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private async Task Fetch(int id, [Inject(AllowNull = true)] ILogger? logger) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Multiple overloads of same Fetch operation")]
    public async Task MultipleOverloads()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(string name) { }

            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Method with both root and child attributes")]
    public async Task RootAndChildAttributes()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Create]
            [CreateChild]
            private void Create() { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Async method returning Task")]
    public async Task AsyncMethod()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private async Task Fetch(int id) { await Task.CompletedTask; }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "File-scoped namespace")]
    public async Task FileScopedNamespace()
    {
      var source = """
        using Csla;

        namespace TestApp;

        public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
        {
          [Create]
          private void Create() { }

          [Fetch]
          private void Fetch(int id) { }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Complete CRUD operations")]
    public async Task CompleteCrud()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public interface IDal { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Create]
            private void Create() { }

            [Fetch]
            private void Fetch(int id) { }

            [Insert]
            private async Task Insert([Inject] IDal dal) { await Task.CompletedTask; }

            [Update]
            private async Task Update([Inject] IDal dal) { await Task.CompletedTask; }

            [DeleteSelf]
            private async Task DeleteSelf([Inject] IDal dal) { await Task.CompletedTask; }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Delete operation with criteria")]
    public async Task DeleteWithCriteria()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Delete]
            private void Delete(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Child operations")]
    public async Task ChildOperations()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public interface IDal { }

          public partial class LineItem : Csla.BusinessBase<LineItem>
          {
            [CreateChild]
            private void CreateChild() { }

            [FetchChild]
            private void FetchChild(int id) { }

            [InsertChild]
            private async Task InsertChild([Inject] IDal dal) { await Task.CompletedTask; }

            [UpdateChild]
            private async Task UpdateChild([Inject] IDal dal) { await Task.CompletedTask; }

            [DeleteSelfChild]
            private async Task DeleteSelfChild([Inject] IDal dal) { await Task.CompletedTask; }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Execute operation on command object")]
    public async Task ExecuteCommand()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class MyCommand : Csla.CommandBase<MyCommand>
          {
            [Execute]
            private void Execute() { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Nested class with data portal operations")]
    public async Task NestedClass()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class Outer
          {
            public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
            {
              [Fetch]
              private void Fetch(int id) { }
            }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Inject parameter declared before criteria keeps parameter order")]
    public async Task InjectBeforeCriteria()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public interface IDal { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch([Inject] IDal dal, int id, [Inject(AllowNull = true)] IDal? backup, string name) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Array, nullable, generic and tuple criteria")]
    public async Task ArrayNullableGenericCriteria()
    {
      var source = """
        using Csla;
        using System.Collections.Generic;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int[] ids) { }

            [Fetch]
            private void Fetch(int? id, string? name) { }

            [Fetch]
            private void Fetch(List<int> ids) { }

            [Fetch]
            private void Fetch((int Id, string Name) key) { }

            [Fetch]
            private void Fetch(Dictionary<string, List<int?>>[] map) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Partial class with operation methods spread across two files")]
    public async Task PartialClassAcrossFiles()
    {
      var source1 = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Create]
            private void Create() { }
          }
        }
        """;

      var source2 = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit
          {
            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source1, source2);
    }

    [TestMethod(DisplayName = "Abstract class gets the operations interface only")]
    public async Task AbstractClass()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract partial class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Derived class hides the operations interface of a base class in the same assembly")]
    public async Task DerivedFromBaseWithOperations()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract partial class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            private void Fetch(int id) { }
          }

          public partial class PersonEdit : PersonBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(string name) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Derived class dispatches operation methods inherited from a generic base class")]
    public async Task InheritedOperationsFromGenericBase()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public class MyCriteria<T> { }

          public abstract partial class AppBase<T> : Csla.BusinessBase<T>
            where T : AppBase<T>
          {
            [Create, RunLocal]
            protected virtual void Create(MyCriteria<T> criteria) { }

            [InsertChild]
            protected virtual void InsertChild() { }

            [UpdateChild]
            protected virtual void UpdateChild() { }

            [Fetch]
            private void Fetch(int id) { }
          }

          public partial class Customer : AppBase<Customer>
          {
            [Update]
            protected void Update() { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Inherited method with the name of a method declared by the type is called through base")]
    public async Task InheritedOverloadHiddenByDerived()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            protected void Fetch(int id) { }
          }

          public partial class PersonEdit : PersonBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(string name) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Inherited method hidden by a member of an intermediate class is left to reflection")]
    public async Task InheritedOverloadHiddenByIntermediate()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            protected void Fetch(int id) { }

            // Ties with the hidden Fetch(int), so reflection reports an ambiguous match.
            [Fetch]
            protected void Load(int id) { }

            [Delete]
            protected void Delete(int id) { }
          }

          public abstract class PersonMiddle<T> : PersonBase<T>
            where T : PersonMiddle<T>
          {
            protected void Fetch(System.Guid id) { }
          }

          public partial class PersonEdit : PersonMiddle<PersonEdit>
          {
            [Create]
            private void Create() { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Inherited method overridden without the attribute is called virtually at the level of the override")]
    public async Task InheritedOverriddenWithoutAttribute()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            protected virtual void Fetch(int id) { }
          }

          public partial class PersonEdit : PersonBase<PersonEdit>
          {
            protected override void Fetch(int id) { }

            protected override void Child_Create() { }

            [Create]
            private void Create() { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Inherited method with the criteria count of a method declared by the type is left to reflection")]
    public async Task InheritedSameShapeAcrossLevels()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            protected void Load(int id) { }
          }

          public partial class PersonEdit : PersonBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(object value) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Inherited and declared methods with the same operation name are scored like reflection")]
    public async Task InheritedOperationNameScoring()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public interface IDal { }

          public abstract class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            protected void Load(int id, [Inject] IDal dal) { }

            [Delete]
            protected void Remove(int id) { }
          }

          public partial class PersonEdit : PersonBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id) { }

            [Delete]
            private void Delete(int id) { }
          }
        }
        """;

      await DataPortalOperationsTestHelper<IncrementalDataPortalOperationsGenerator>.VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "Inherited method taking a protected nested type is left to reflection")]
    public async Task InheritedProtectedNestedCriteria()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            protected class Criteria { }

            [Fetch]
            protected void Fetch(Criteria criteria) { }

            [Delete]
            protected void Delete(int id) { }
          }

          public partial class PersonEdit : PersonBase<PersonEdit>
          {
            [Create]
            private void Create() { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Declared method taking a private nested type is left to reflection")]
    public async Task PrivateNestedCriteria()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            private class Criteria { }

            [Fetch]
            private void Fetch(Criteria criteria) { }

            // Must not capture a Criteria value, which reflection gives to Fetch(Criteria).
            [Fetch]
            private void Fetch(object value) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Injected parameters of a method further up the chain can outscore a closer method")]
    public async Task InheritedInjectionScoring()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public interface IA { }
          public interface IB { }
          public interface IC { }
          public interface ID { }

          public abstract class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            [Fetch]
            protected void Load(object value, [Inject] IA a, [Inject] IB b, [Inject] IC c, [Inject] ID d) { }
          }

          public abstract class PersonMiddle<T> : PersonBase<T>
            where T : PersonMiddle<T>
          {
            // For an int, reflection scores this 3 - 1 = 2 and Load 1 - 2 + 4 = 3.
            [Fetch]
            protected void Fetch(int id) { }
          }

          public partial class PersonEdit : PersonMiddle<PersonEdit>
          {
            [Create]
            private void Create() { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Inherited method marked with a subclass of an operation attribute is dispatched")]
    public async Task InheritedDerivedOperationAttribute()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public class InitializeChildAttribute : CreateChildAttribute { }

          public abstract class PersonBase<T> : Csla.BusinessBase<T>
            where T : PersonBase<T>
          {
            // Closer than BusinessBase.Child_Create, so reflection calls this.
            [InitializeChild]
            protected void Initialize() { }
          }

          public partial class PersonEdit : PersonBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Declared method marked with a subclass of an operation attribute leaves its kind to reflection")]
    public async Task DeclaredDerivedOperationAttribute()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public class InitializeChildAttribute : CreateChildAttribute { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [InitializeChild]
            private void Initialize() { }

            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Child list dispatches the inherited params object array update")]
    public async Task InheritedParamsArrayUpdateChild()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class LineItem : Csla.BusinessBase<LineItem>
          {
            [FetchChild]
            private void FetchChild(int id) { }
          }

          public partial class LineItems : Csla.BusinessListBase<LineItems, LineItem>
          {
            [FetchChild]
            private void FetchChild(int count) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Generic business object excludes type parameter criteria from name dispatch")]
    public async Task GenericBusinessObject()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class Lookup<TKey> : Csla.ReadOnlyBase<Lookup<TKey>>
          {
            [Fetch]
            private void Fetch(TKey key) { }

            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "RunLocal and ValueTask operation methods")]
    public async Task RunLocalAndValueTask()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [RunLocal]
            [Create]
            private void Create() { }

            [Fetch]
            private async ValueTask Fetch(int id) { await Task.Yield(); }

            [Fetch]
            private ValueTask<int> Fetch(string name) => new ValueTask<int>(0);
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Keyed inject parameters")]
    public async Task KeyedInject()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public interface IDal { }

          public enum DalKind { Primary, Secondary }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id, [Inject(Key = "primary")] IDal dal, [Inject(Key = DalKind.Secondary, AllowNull = true)] IDal? secondary) { }

            [Create]
            private void Create([Inject(Key = (short)-1)] IDal dal, [Inject(Key = (byte)2)] IDal other) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Overloads with the same operation name report a diagnostic")]
    public async Task DuplicateOperationName()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public interface IDal { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id) { }

            [Fetch]
            private void Fetch(int id, [Inject] IDal dal) { }

            [Fetch]
            private void Load(int id) { }
          }
        }
        """;

      await DataPortalOperationsTestHelper<IncrementalDataPortalOperationsGenerator>.VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "Overloads tied on injected parameters are left to reflection and reported")]
    public async Task AmbiguousOperationName()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public interface IDal { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id, [Inject] IDal dal) { }

            [Fetch]
            private void Load(int id, [Inject] IDal dal) { }

            [Fetch]
            private void Fetch(string name) { }
          }
        }
        """;

      await DataPortalOperationsTestHelper<IncrementalDataPortalOperationsGenerator>.VerifyWithDiagnostics(source);
    }

    [TestMethod(DisplayName = "Overloads with the same criteria count require exact types in type-based dispatch")]
    public async Task AmbiguousOverloads()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public class Criteria { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(object value) { }

            [Fetch]
            private void Fetch(Criteria criteria) { }

            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Params object array and keyword parameter names")]
    public async Task ParamsArrayAndKeywordNames()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(params object[] values) { }

            [Create]
            private void Create(int @class, string @event = "x") { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "In criteria parameters and nullable inject parameters")]
    public async Task InCriteriaAndNullableInject()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public interface IDal { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(in string? name, in int id) { }

            [Create]
            private void Create([Inject] int? count, [Inject] IDal? dal) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Null criteria are dispatched when only one method can take them")]
    public async Task NullCriteriaSingleMethod()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public interface IParent { }

          public partial class LineItem : Csla.BusinessBase<LineItem>
          {
            [CreateChild]
            private void CreateChild(IParent parent, object sibling) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Null criteria are left to reflection when another method can take them")]
    public async Task NullCriteriaWithOverlappingCompetitor()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(string name) { }

            [Fetch]
            private void Fetch(object key) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Null criteria are dispatched when methods differ at a value type position")]
    public async Task NullCriteriaDisjointAtValuePosition()
    {
      var source = """
        using Csla;
        using System;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id, string name) { }

            [Fetch]
            private void Fetch(Guid id, string name) { }

            [Fetch]
            private void Fetch(string name, string region) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Null criteria for nullable value type and in parameters")]
    public async Task NullableValueTypeAndInCriteria()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int? id, in string name) { }

            [Create]
            private void Create(in int? id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Criteria using a type parameter are dispatched by a name computed at run time, so a subclass without operation methods needs no code")]
    public async Task SubclassWithoutOperations()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public class MyCriteria<T> { }

          public partial class AppBase<T> : Csla.BusinessBase<T>
            where T : AppBase<T>
          {
            [Create, RunLocal]
            protected virtual void Create(MyCriteria<T> criteria) { }

            [Fetch]
            protected void Fetch(int id) { }
          }

          public partial class Customer : AppBase<Customer>
          {
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Operation names computed at run time for type parameter criteria in any position, unless another method could share the name")]
    public async Task TypeParameterCriteriaNames()
    {
      var source = """
        using Csla;
        using System.Collections.Generic;

        namespace TestApp
        {
          public class MyCriteria<T> { }

          namespace Other
          {
            public class T { }
          }

          public partial class AppBase<T> : Csla.BusinessBase<T>
            where T : AppBase<T>
          {
            // Dispatched by runtime names: the names always differ from each
            // other (they end in "_Int32" and "_String"), and from the names
            // "Create" and "Create__Int32".
            [Create]
            protected void Create() { }

            [Create]
            protected void Create(MyCriteria<T> criteria, int id) { }

            [Create]
            protected void Create(MyCriteria<T> criteria, string name) { }

            [Create]
            protected void Create(int id) { }

            // Left to reflection: Fetch(MyCriteria<int>) has the same name when T is int.
            [Fetch]
            protected void Fetch(MyCriteria<T> criteria) { }

            [Fetch]
            protected void Fetch(MyCriteria<int> criteria) { }

            // Type parameter criteria between constant ones.
            [Fetch]
            protected void Fetch(int id, MyCriteria<T> criteria, string name) { }

            // Execute(T) is left to reflection: its name, "Execute__" followed
            // by the key of T, could be Execute(MyCriteria<int>)'s (the check
            // does not use the constraints on T).
            [Execute]
            protected void Execute(T item) { }

            [Execute]
            protected void Execute(MyCriteria<int> criteria) { }

            // Left to reflection: typeof cannot name a type using dynamic.
            [Delete]
            protected void Delete(Dictionary<T, dynamic> items) { }

            // Dispatched by a runtime name: it starts differently from the one above.
            [Delete]
            protected void Delete(MyCriteria<T>[] items) { }

            // Dispatched by a runtime name, next to the inherited Child_Create,
            // whose name "CreateChild" is shorter than the known part of this one.
            [CreateChild]
            protected void CreateChild(MyCriteria<T> criteria) { }

            // Insert(MyCriteria<T>) is left to reflection: Insert(MyCriteria<Other.T>)
            // has the same compile-time name, and the same name at run time
            // when T is Other.T.
            [Insert]
            protected void Insert(MyCriteria<T> criteria) { }

            [Insert]
            protected void Insert(MyCriteria<Other.T> criteria) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Non-partial subclass without operation methods generates nothing")]
    public async Task NonPartialSubclassWithoutOperations()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class AppBase<T> : Csla.BusinessBase<T>
            where T : AppBase<T>
          {
            [Fetch]
            protected void Fetch(int id) { }
          }

          public class Customer : AppBase<Customer>
          {
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Abstract subclass without operation methods generates nothing")]
    public async Task AbstractSubclassWithoutOperations()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class AppBase<T> : Csla.BusinessBase<T>
            where T : AppBase<T>
          {
            [Fetch]
            protected void Fetch(int id) { }
          }

          public abstract partial class CustomerBase<T> : AppBase<T>
            where T : CustomerBase<T>
          {
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Subclass without operation methods of a base without a mapping generates nothing")]
    public async Task SubclassOfBaseWithoutMapping()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public abstract partial class AppBase<T> : Csla.BusinessBase<T>
            where T : AppBase<T>
          {
            [Fetch]
            protected void Fetch(int id) { }
          }

          public partial class Customer : AppBase<Customer>
          {
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Subclass without operation methods of a base declaring private operation methods generates nothing")]
    public async Task SubclassOfBaseWithPrivateOperations()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public class MyCriteria<T> { }

          public partial class AppBase<T> : Csla.BusinessBase<T>
            where T : AppBase<T>
          {
            [Create, RunLocal]
            protected virtual void Create(MyCriteria<T> criteria) { }

            [Fetch]
            private void Fetch(int id) { }
          }

          public partial class Customer : AppBase<Customer>
          {
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Deep hierarchy of partial classes is analyzed once per class")]
    public void DeepHierarchy()
    {
      // Each class examined its base classes again for every class below
      // it, which took time exponential in the depth of the hierarchy.
      var builder = new System.Text.StringBuilder();
      builder.AppendLine("using Csla;");
      builder.AppendLine("namespace TestApp");
      builder.AppendLine("{");
      builder.AppendLine("  public partial class Level0 : Csla.BusinessBase<Level0>");
      builder.AppendLine("  {");
      builder.AppendLine("    [Fetch]");
      builder.AppendLine("    private void Fetch(int id) { }");
      builder.AppendLine("  }");
      for (var i = 1; i <= 40; i++)
        builder.AppendLine($"  public partial class Level{i} : Level{i - 1} {{ }}");
      builder.AppendLine("  public partial class Plain0 { }");
      for (var i = 1; i <= 40; i++)
        builder.AppendLine($"  public partial class Plain{i} : Plain{i - 1} {{ }}");
      builder.AppendLine("}");

      var (driver, compilation) = DataPortalOperationsTestHelper<IncrementalDataPortalOperationsGenerator>.Setup(builder.ToString());
      var result = driver.RunGenerators(compilation).GetRunResult();

      result.Diagnostics.Should().BeEmpty();
      result.GeneratedTrees.Select(t => System.IO.Path.GetFileName(t.FilePath))
        .Should().Equal("TestApp.Level0.DataPortalOperations.g.cs");
    }

    [TestMethod(DisplayName = "Record subclass without operation methods generates nothing, so its subclass does not hide an operations interface")]
    public async Task RecordSubclassWithoutOperations()
    {
      var source = """
        using Csla;
        using System;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public partial record MappedRecordBase : Csla.Server.IDataPortalOperationMapping
          {
            Task Csla.Server.IDataPortalOperationMapping.InvokeOperationAsync(Type operationType, bool isSync, object?[]? criteria, IServiceProvider serviceProvider)
              => throw new Csla.Server.DataPortalOperationNotSupportedException(operationType, criteria);
          }

          public partial record Mid : MappedRecordBase
          {
            [Fetch]
            private void Fetch<T>(T id) { }
          }

          public partial record Leaf : Mid
          {
            [Fetch]
            private void Fetch(string name) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Subclass without operation methods keeps a hand-written base mapping, and its subclass does not hide an operations interface")]
    public async Task SubclassOfHandWrittenMapping()
    {
      var source = """
        using Csla;
        using System;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public class MappedBase<T> : Csla.BusinessBase<T>, Csla.Server.IDataPortalOperationMapping
            where T : MappedBase<T>
          {
            [Fetch]
            protected void Fetch(int id) { }

            Task Csla.Server.IDataPortalOperationMapping.InvokeOperationAsync(Type operationType, bool isSync, object?[]? criteria, IServiceProvider serviceProvider)
              => throw new Csla.Server.DataPortalOperationNotSupportedException(operationType, criteria);
          }

          public partial class Customer<T> : MappedBase<T>
            where T : Customer<T>
          {
          }

          public partial class PreferredCustomer : Customer<PreferredCustomer>
          {
            [Fetch]
            private void Fetch(string name) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Non-partial class generates nothing")]
    public async Task NonPartialClass()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Fetch]
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Business objects without operation methods generate nothing")]
    public async Task NoOperationMethods()
    {
      var source = """
        using Csla;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
          }

          public partial class PersonList : Csla.ReadOnlyListBase<PersonList, PersonEdit>
          {
            private void Fetch(int id) { }
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Class that implements the named mapping itself only gets the operations interface and type mapping")]
    public async Task ExistingNamedMapping()
    {
      var source = """
        using Csla;
        using System;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>, Csla.Server.IDataPortalOperationNamedMapping
          {
            [Fetch]
            private void Fetch(int id) { }

            public Task InvokeNamedOperationAsync(string operationName, bool isSync, object?[]? criteria, IServiceProvider serviceProvider)
              => Task.CompletedTask;
          }
        }
        """;

      await TestHelperVerify(source);
    }

    [TestMethod(DisplayName = "Pipeline stages are cached when the compilation does not change")]
    public void StageCaching()
    {
      var source = """
        using Csla;
        using System.Threading.Tasks;

        namespace TestApp
        {
          public interface IDal { }

          public partial class PersonEdit : Csla.BusinessBase<PersonEdit>
          {
            [Create]
            private void Create() { }

            [Fetch]
            [FetchChild]
            private async Task Fetch(int id, [Inject] IDal dal) { await Task.CompletedTask; }
          }
        }
        """;

      StageCachingTester.VerifyStageCaching<IncrementalDataPortalOperationsGenerator>(source, typeof(TrackingNames));
    }

    private static async Task TestHelperVerify(string source, params string[]? additionalSources)
    {
      await DataPortalOperationsTestHelper<IncrementalDataPortalOperationsGenerator>.Verify(source, additionalSources);
    }
  }
}
