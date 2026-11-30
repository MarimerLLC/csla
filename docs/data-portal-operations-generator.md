# Data Portal Operations Generator

Starting with CSLA 11, the `Csla` package includes a source generator that lets the data portal call your data portal operation methods directly, instead of finding and invoking them through reflection. There is nothing to install or configure: the generator runs in every C# project that references `Csla`.

## Using the generator

Declare your business class `partial`. Every class that declares data portal operation methods (methods marked with `[Create]`, `[Fetch]`, `[Insert]`, `[Update]`, `[Execute]`, `[Delete]`, `[DeleteSelf]`, `[CreateChild]`, `[FetchChild]`, `[InsertChild]`, `[UpdateChild]`, `[DeleteSelfChild]` or `[ExecuteChild]`) is handled, as long as the class and every type that contains it are `partial`:

```csharp
[CslaImplementProperties]
public partial class PersonEdit : BusinessBase<PersonEdit>
{
  public partial int Id { get; private set; }
  public partial string Name { get; set; }

  [Create]
  private void Create() { }

  [Fetch]
  private async Task Fetch(int id, [Inject] IPersonDal dal)
  {
    var data = await dal.GetAsync(id);
    // ...
  }

  [Update]
  private async Task Update([Inject] IPersonDal dal) { /* ... */ }
}
```

Analyzer [CSLA0024](analyzers/CSLA0024-TypeWithOperationsShouldBePartialAnalyzer.md) reports classes with operation methods that are not `partial`, and provides a code fix that adds the `partial` modifier. Classes that are not `partial` continue to work through reflection.

Your operation methods do not change. They can still be `private`, take criteria and `[Inject]` parameters (including keyed services), and be synchronous or asynchronous.

## What is generated

For each `partial` class, the generator adds:

* An internal nested `IDataPortalOperations` interface with a member for each operation method, implemented explicitly by the class. This makes `private` operation methods visible to IDEs, analyzers and the trimmer as used code.
* For concrete classes, implementations of `Csla.Server.IDataPortalOperationMapping` and `Csla.Server.IDataPortalOperationNamedMapping`. The data portal calls these to invoke the operation methods.
* For concrete classes, an implementation of `Csla.Server.IDataPortalOperationMappingScope`, which tells the data portal whether the generated code knows all operation methods of an object (see [Subclasses that aren't partial](#subclasses-that-arent-partial)).

The data portal dispatches an operation in this order:

1. **By name.** The client sends the name of the operation (for example `Fetch__Int32`), computed from the operation method's criteria parameter types. The generated code uses the name to call the method directly.
2. **By criteria.** If no name is available, for example because the call comes from an older client, the generated code matches the criteria values against the parameter types of each operation method.
3. **By reflection.** If the generated code cannot handle the call, the data portal falls back to the reflection-based dispatch used by earlier versions of CSLA.

The generated code resolves `[Inject]` parameters and reports errors the same way as reflection-based dispatch. An exception thrown by an operation method is wrapped in a `CallMethodException`, as before.

## Inherited operation methods

The generated dispatch of a concrete class also calls the operation methods it inherits, so operation methods can live on a shared base class:

```csharp
public abstract partial class AppBase<T> : BusinessBase<T>
  where T : AppBase<T>
{
  [Create, RunLocal]
  protected virtual void Create(MyCriteria<T> criteria) { }

  [InsertChild]
  protected virtual void InsertChild() { }
}

public partial class Customer : AppBase<Customer>
{
  [Update]
  private void Update() { }
}
```

The generated code for `Customer` calls `Create`, `InsertChild` and `Update` directly, along with operation methods inherited from CSLA's base classes, such as `BusinessBase.Child_Create` and the `Child_UpdateAsync(params object[])` method of the editable list base classes. It chooses between methods the same way reflection-based dispatch does:

* Private methods of a base class are not included.
* A subclass of an operation attribute counts as that attribute.
* An override is called virtually, even when it does not repeat the operation attribute.
* If the class declares a member with the same name as an inherited operation method, the generated code calls the inherited method through `base`.
* When several methods could take the criteria, the generated code uses the scores of reflection-based dispatch: 3 per criteria value of the exact parameter type, 2 for an assignable type and 1 for `object`, less one per level of inheritance, plus one per injected parameter. It calls a method only when no other method could tie or outscore it for those criteria, and otherwise leaves the call to reflection.
* A `null` criteria value is passed to a reference type or `Nullable<T>` parameter when no other method of the same operation with the same number of criteria could take those criteria, `null` or not. For example, with `Fetch(int id, string name)` and `Fetch(Guid id, string name)` a `null` name is dispatched by the generated code, but with `Fetch(string name)` and `Fetch(object key)` a `null` is left to reflection, which scores `null` higher for `object` than for `string`.

### Subclasses that aren't partial

A subclass that isn't `partial` has no generated code of its own and uses its base class's. When the subclass declares no operation methods, the base class's code knows all of them and dispatches its calls.

A subclass that declares operation methods of its own needs its own generated code, so make it `partial`. The base class's code doesn't know the subclass's methods, which reflection may prefer for any call, for example a `new` method with the same signature as a base class method. So the data portal doesn't use the base class's code for such a subclass, and dispatches all of its calls through reflection. An `override` of one of the base class's operation methods doesn't count as a method of its own: the base class's code calls the virtual method, which runs the override, so a subclass whose only operation methods are overrides is dispatched by the base class's code.

### Criteria that use a type parameter

When the criteria types of a generic base class's operation method use its type parameter, such as `Create(MyCriteria<T>)`, the operation name depends on the type argument (`Create__MyCriteria_1_Customer` for `Customer`). The generated code of the base class computes such names at run time, so a subclass that declares no operation methods is dispatched by name through the base class's code. This works whether or not the subclass is `partial`, and when the base class is in another assembly.

```csharp
public partial class AppBase<T> : BusinessBase<T>
  where T : AppBase<T>
{
  [Create, RunLocal]
  protected virtual void Create(MyCriteria<T> criteria) { }
}

// No generated code of its own: AppBase<Customer>'s generated code calls
// Create(MyCriteria<Customer>) by name
public class Customer : AppBase<Customer>
{
}
```

A method is left to reflection when another operation method of the class could have the same name for some type argument, for example `Fetch(MyCriteria<T>)` next to `Fetch(MyCriteria<int>)`, or `Fetch(T)` next to any other `Fetch` that takes criteria. The check does not use the constraints on `T`. Criteria types that use both a type parameter and `dynamic` are also left to reflection. A method that takes no criteria, such as `Create()`, or other criteria types, such as `Create(int id)`, doesn't keep `Create(MyCriteria<T>)` from being dispatched by name.
The generated code cannot call some methods, but still takes them into account when it chooses between methods, and reflection-based dispatch calls them as before:

* An inherited method hidden by another member with the same name in an intermediate base class.
* An inherited method that is internal to another assembly.
* A method, declared or inherited, that takes or returns a protected or private nested type, which the generated internal interface cannot name.

When the class declares a generic operation method, or marks a method with a subclass of an operation attribute, the generator leaves every call of that kind of operation (for example all `[CreateChild]` calls) to reflection-based dispatch.

When a method the class declares and an inherited method map to the same operation, analyzers CSLADP002 and CSLADP009 report it at the declared method. If they tie, the data portal reports an ambiguous match, as reflection-based dispatch does.

Extension methods from the [data portal extensions generator](data-portal-extensions-generator.md) cover only the operation methods a class declares. An override of an inherited operation method is not a declared operation method, even though the data portal calls it.

## Operation methods that share a name

Two operation methods map to the same operation when they have the same attribute and the same criteria parameter types, and differ only in their `[Inject]` parameters. As with reflection-based dispatch, the data portal calls the method with more injected parameters, and analyzer [CSLADP002](analyzers/CSLADP002-DuplicateOperationName.md) reports which method is used. If the methods have the same number of injected parameters, the data portal cannot choose between them, and analyzer [CSLADP009](analyzers/CSLADP009-AmbiguousOperationName.md) reports the ambiguity.

## Related

* [Data portal extensions generator](data-portal-extensions-generator.md) - strongly typed extension methods for calling the data portal
* [Analyzers](analyzers/index.md)
