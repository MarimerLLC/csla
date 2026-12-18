//-----------------------------------------------------------------------
// <copyright file="FieldDataManager.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Manages properties and property data for</summary>
//-----------------------------------------------------------------------

using System.Reflection;
#if NET8_0_OR_GREATER
using System.Runtime.Loader;

using Csla.Runtime;
#endif
using Csla.Properties;
using Csla.Serialization;
using Csla.Serialization.Mobile;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics;

namespace Csla.Core.FieldManager
{
  /// <summary>
  /// Manages properties and property data for
  /// a business object.
  /// </summary>
  /// <remarks></remarks>
#if TESTING
  [DebuggerStepThrough]
#endif
  [Serializable]
  public class FieldDataManager : MobileObject, IUndoableObject, IUseApplicationContext
  {
    private string? _businessObjectType;
    [NonSerialized]
    BusinessBase? _parent;
    [NonSerialized]
    private List<IPropertyInfo> _propertyList;
    [NonSerialized]
    private IPropertyInfo[] _notNullProperties;
    private IFieldData?[] _fieldData;

    private ApplicationContext _applicationContext;
    /// <inheritdoc />
    ApplicationContext IUseApplicationContext.ApplicationContext { get => _applicationContext; set => _applicationContext = value ?? throw new ArgumentNullException(nameof(value)); }

    /// <summary>
    /// Creates an instance of the type.
    /// </summary>
    [Obsolete(MobileFormatter.DefaultCtorObsoleteMessage, error: true)]
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable. It's okay to suppress because it can't be used by user code
    public FieldDataManager() { }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

    internal FieldDataManager(ApplicationContext applicationContext, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]Type businessObjectType)
    {
      if (businessObjectType is null)
        throw new ArgumentNullException(nameof(businessObjectType));

      _applicationContext = applicationContext ?? throw new ArgumentNullException(nameof(applicationContext));
      SetPropertyList(businessObjectType);
      _fieldData = new IFieldData[_propertyList.Count];
    }

    /// <summary>
    /// Called when parent object is deserialized to
    /// restore property list.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="businessObjectType"/> is <see langword="null"/>.</exception>
    [MemberNotNull(nameof(_propertyList), nameof(_notNullProperties))]
    internal void SetPropertyList([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type businessObjectType)
    {
      _businessObjectType = businessObjectType.AssemblyQualifiedName;
      var consolidated = GetConsolidatedList(businessObjectType);
      _propertyList = consolidated.Properties;
      _notNullProperties = consolidated.NotNullProperties;
    }

    /// <summary>
    /// Gets the not-null reference-type properties (<see cref="INotNullPropertyInfo"/>)
    /// that are not satisfied: their field holds null, or they were never
    /// loaded and have no non-null default value. Nothing is materialised.
    /// </summary>
    /// <returns>The failing properties, or an empty list when all pass.</returns>
    internal IReadOnlyList<IPropertyInfo> GetUnsatisfiedNotNullProperties()
    {
      var notNull = _notNullProperties;
      if (notNull.Length == 0)
        return [];

      List<IPropertyInfo>? result = null;
      foreach (var propertyInfo in notNull)
      {
        var satisfied = _fieldData[propertyInfo.Index] is { } fieldData
          ? fieldData.Value is not null
          : propertyInfo.DefaultValue is not null;
        if (!satisfied)
          (result ??= new List<IPropertyInfo>(notNull.Length)).Add(propertyInfo);
      }
      return result ?? (IReadOnlyList<IPropertyInfo>)[];
    }

    /// <summary>
    /// Gets the not-null reference-type properties of a business object type
    /// that an instance without a field manager fails: nothing has been
    /// loaded, so every one without a non-null default value fails.
    /// </summary>
    /// <param name="businessObjectType">The business object type.</param>
    /// <returns>The failing properties, or an empty list when all pass.</returns>
    internal static IReadOnlyList<IPropertyInfo> GetUnsatisfiedNotNullProperties([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type businessObjectType)
    {
      var notNull = GetConsolidatedList(businessObjectType).NotNullProperties;
      if (notNull.Length == 0)
        return [];

      List<IPropertyInfo>? result = null;
      foreach (var propertyInfo in notNull)
      {
        if (propertyInfo.DefaultValue is null)
          (result ??= new List<IPropertyInfo>(notNull.Length)).Add(propertyInfo);
      }
      return result ?? (IReadOnlyList<IPropertyInfo>)[];
    }

    /// <summary>
    /// Called by parent to set the back-reference.
    /// </summary>
    internal void SetParent(BusinessBase? parent)
    {
      _parent = parent;
    }

    /// <summary>
    /// Returns a copy of the property list for
    /// the business object. Returns
    /// null if there are no properties registered
    /// for this object.
    /// </summary>
    public List<IPropertyInfo> GetRegisteredProperties()
    {
      return [.. _propertyList];
    }

    /// <summary>
    /// Returns the IPropertyInfo object corresponding to the
    /// property name.
    /// </summary>
    /// <param name="propertyName">Name of the property.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if the property name doesn't correspond to a registered property.</exception>
    public IPropertyInfo GetRegisteredProperty(string propertyName)
    {
      var result = GetRegisteredProperties().FirstOrDefault(c => c.Name == propertyName);
      if (result == null)
        throw new ArgumentOutOfRangeException(string.Format(Resources.PropertyNameNotRegisteredException, propertyName));
      return result;
    }

    /// <summary>
    /// Gets a value indicating whether there
    /// are any managed fields available.
    /// </summary>
    public bool HasFields => _propertyList.Count > 0;

    #region ConsolidatedPropertyList

    /// <summary>
    /// Cached property metadata for a business object type: the consolidated
    /// property list and its not-null reference-type properties.
    /// </summary>
    private sealed class ConsolidatedPropertyList(List<IPropertyInfo> properties, IPropertyInfo[] notNullProperties)
    {
      public List<IPropertyInfo> Properties { get; } = properties;
      public IPropertyInfo[] NotNullProperties { get; } = notNullProperties;
    }

#if NET8_0_OR_GREATER
    private static readonly Dictionary<Type, Tuple<string?, ConsolidatedPropertyList>> _consolidatedLists = new();
#else
    private static readonly Dictionary<Type, ConsolidatedPropertyList> _consolidatedLists = new();
#endif

    private static ConsolidatedPropertyList GetConsolidatedList([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type type)
    {
      ConsolidatedPropertyList result = null!; // assigned on every path below

      var found = false;

      try
      {
#if NET8_0_OR_GREATER
        found = _consolidatedLists.TryGetValue(type, out var consolidatedListsInfo);
        if (found)
        {
          result = consolidatedListsInfo!.Item2;
        }
#else
        result = _consolidatedLists[type];
#endif
      }
      catch
      { /* failure will drop into !found block */ }

      if (!found)
      {
        // run the static initializers of the type and its base types before
        // taking the lock, so no lock is held while waiting for another
        // thread's static constructor (#5217)
        ForceStaticFieldInit(type);

        lock (_consolidatedLists)
        {
#if NET8_0_OR_GREATER
          if (_consolidatedLists.TryGetValue(type, out var list))
          {
            result = list.Item2;
          }
          else
          {
            result = CreateConsolidatedList(type);

            // Cached items of consolidated lists should not be flushed if they are referenced to main application - "AssemblyLoadContext.Default".
            // It is required for shared classes which are declared in main application but was activated first time inside active dynamic "ContextualReflectionScope".
            // In that case, cached types are referenced to main application context and should not be flushed because
            // "PropertyInfoManager" will not register their static CSLA properties second time - they have been registered already and cached in main application
            // during startup.
            var cacheInstance = AssemblyLoadContextManager.CreateCacheInstance(type, result, OnAssemblyLoadContextUnload, true);

            _consolidatedLists.Add(type, cacheInstance);
          }
#else
          if (_consolidatedLists.TryGetValue(type, out var list))
          {
            result = list;
          }
          else
          {
            result = CreateConsolidatedList(type);

            _consolidatedLists.Add(type, result);
          }
#endif
        }
      }

      return result;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = Csla.Core.TrimmingMessages.BaseTypeWalkJustification)]
    private static ConsolidatedPropertyList CreateConsolidatedList([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type type)
    {
      List<IPropertyInfo> result = [];

      // get inheritance hierarchy
      Type? current = type;
      List<Type> hierarchy = [];
      do
      {
        hierarchy.Add(current);
        current = current.BaseType;
      } while (current != null && !current.Equals(typeof(BusinessBase)));

      // walk from top to bottom to build consolidated list
      for (int index = hierarchy.Count - 1; index >= 0; index--)
      {
        var source = PropertyInfoManager.GetPropertyListCache(hierarchy[index]);
        source.IsLocked = true;
        result.AddRange(source);
      }

      // set Index properties on all unindexed PropertyInfo objects
      int max = -1;
      foreach (var item in result)
      {
        if (item.Index == -1)
        {
          max++;
          item.Index = max;
        }
        else
        {
          max = item.Index;
        }
      }

      // collect the not-null reference-type properties; one that has no
      // default and isn't serialized would be null after serialization,
      // so the type is rejected (and nothing is cached)
      List<IPropertyInfo>? notNull = null;
      foreach (var item in result.Where(NotNullGuard.IsNotNullReference))
      {
        if (item.DefaultValue is null && !item.IsSerializable)
          throw new InvalidOperationException(string.Format(Resources.NotNullPropertyNotSerializedWithoutDefault, type.FullName, item.Name));
        (notNull ??= []).Add(item);
      }

      // return consolidated list
      return new ConsolidatedPropertyList(result, notNull?.ToArray() ?? []);
    }

    #endregion

    #region  Get/Set/Find fields

    /// <summary>
    /// Gets the <see cref="IFieldData" /> object
    /// for a specific field.
    /// </summary>
    /// <param name="propertyInfo">
    /// The property corresponding to the field.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="propertyInfo"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="propertyInfo"/> is declared as private field or property is not registered.</exception>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Advanced)]
    public IFieldData? GetFieldData(IPropertyInfo propertyInfo)
    {
      if (propertyInfo is null)
        throw new ArgumentNullException(nameof(propertyInfo));

      if ((propertyInfo.RelationshipType & RelationshipTypes.PrivateField) == RelationshipTypes.PrivateField)
        throw new InvalidOperationException(Resources.PropertyIsPrivateField);

      try
      {
        return _fieldData[propertyInfo.Index];
      }
      catch (IndexOutOfRangeException ex)
      {
        throw new InvalidOperationException(Resources.PropertyNotRegistered, ex);
      }
    }

    private IFieldData GetOrCreateFieldData(IPropertyInfo prop)
    {
      try
      {
        var field = _fieldData[prop.Index];
        if (field == null)
        {
          field = prop.NewFieldData(prop.Name);
          _fieldData[prop.Index] = field;
        }
        return field;
      }
      catch (IndexOutOfRangeException ex)
      {
        throw new InvalidOperationException(Resources.PropertyNotRegistered, ex);
      }
    }

    internal IPropertyInfo? FindProperty(object value)
    {
      var index = 0;
      foreach (var item in _fieldData)
      {
        if (item != null && item.Value != null && item.Value.Equals(value))
          return _propertyList[index];
        index += 1;
      }
      return null;
    }

    /// <summary>
    /// Sets the value for a specific field.
    /// </summary>
    /// <param name="prop">
    /// The property corresponding to the field.
    /// </param>
    /// <param name="value">
    /// Value to store for field.
    /// </param>
    internal void SetFieldData(IPropertyInfo prop, object? value)
    {
      Type valueType;
      if (value != null)
        valueType = value.GetType();
      else
        valueType = prop.Type;
      value = Utilities.CoerceValue(prop.Type, valueType, null, value);
      var field = GetOrCreateFieldData(prop);
      field.Value = value;
    }

    /// <summary>
    /// Sets the value for a specific field.
    /// </summary>
    /// <typeparam name="P">
    /// Type of field value.
    /// </typeparam>
    /// <param name="prop">
    /// The property corresponding to the field.
    /// </param>
    /// <param name="value">
    /// Value to store for field.
    /// </param>
    internal void SetFieldData<P>(IPropertyInfo prop, P? value)
    {
      var field = GetOrCreateFieldData(prop);
      if (field is IFieldData<P> fd)
        fd.Value = value;
      else
        field.Value = value;
    }

    /// <summary>
    /// Sets the value for a specific field without
    /// marking the field as dirty.
    /// </summary>
    /// <param name="prop">
    /// The property corresponding to the field.
    /// </param>
    /// <param name="value">
    /// Value to store for field.
    /// </param>
    internal IFieldData LoadFieldData(IPropertyInfo prop, object? value)
    {
      Type valueType;
      if (value != null)
        valueType = value.GetType();
      else
        valueType = prop.Type;
      value = Utilities.CoerceValue(prop.Type, valueType, null, value);
      var field = GetOrCreateFieldData(prop);
      field.Value = value;
      field.MarkClean();
      return field;
    }

    /// <summary>
    /// Sets the value for a specific field without
    /// marking the field as dirty.
    /// </summary>
    /// <typeparam name="P">
    /// Type of field value.
    /// </typeparam>
    /// <param name="prop">
    /// The property corresponding to the field.
    /// </param>
    /// <param name="value">
    /// Value to store for field.
    /// </param>
    internal IFieldData LoadFieldData<P>(IPropertyInfo prop, P? value)
    {
      var field = GetOrCreateFieldData(prop);
      if (field is IFieldData<P> fd)
        fd.Value = value;
      else
        field.Value = value;
      field.MarkClean();
      return field;
    }

    /// <summary>
    /// Removes the value for a specific field.
    /// The <see cref="IFieldData" /> object is
    /// not removed, only the contained field value.
    /// </summary>
    /// <param name="prop">
    /// The property corresponding to the field.
    /// </param>
    internal void RemoveField(IPropertyInfo prop)
    {
      try
      {
        var field = _fieldData[prop.Index];
        if (field != null)
          field.Value = null;
      }
      catch (IndexOutOfRangeException ex)
      {
        throw new InvalidOperationException(Resources.PropertyNotRegistered, ex);
      }
    }

    /// <summary>
    /// Returns a value indicating whether an
    /// <see cref="IFieldData" /> entry exists
    /// for the specified property.
    /// </summary>
    /// <param name="propertyInfo">
    /// The property corresponding to the field.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="propertyInfo"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="propertyInfo"/> is not registered.</exception>
    public bool FieldExists(IPropertyInfo propertyInfo)
    {
      if (propertyInfo is null)
        throw new ArgumentNullException(nameof(propertyInfo));

      try
      {
        return _fieldData[propertyInfo.Index] != null;
      }
      catch (IndexOutOfRangeException ex)
      {
        throw new InvalidOperationException(Resources.PropertyNotRegistered, ex);
      }
    }

    /// <summary>
    /// Gets a value indicating whether the specified field
    /// has been changed.
    /// </summary>
    /// <param name="propertyInfo">
    /// The property corresponding to the field.
    /// </param>
    /// <returns>True if the field has been changed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="propertyInfo"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="propertyInfo"/> is not registered.</exception>
    public bool IsFieldDirty(IPropertyInfo propertyInfo)
    {
      if (propertyInfo is null)
        throw new ArgumentNullException(nameof(propertyInfo));

      try
      {
        bool result;
        var field = _fieldData[propertyInfo.Index];
        if (field != null)
          result = field.IsDirty;
        else
          result = false;
        return result;
      }
      catch (IndexOutOfRangeException ex)
      {
        throw new InvalidOperationException(Resources.PropertyNotRegistered, ex);
      }
    }

    #endregion

    #region  IsValid/IsDirty/IsBusy

    /// <summary>
    /// Returns a value indicating whether all
    /// fields are valid.
    /// </summary>
    public bool IsValid()
    {
      foreach (var item in _fieldData)
        if (item != null && !item.IsValid)
          return false;
      return true;
    }

    /// <summary>
    /// Returns a value indicating whether any
    /// fields are dirty.
    /// </summary>
    /// <remarks>
    /// Fields of calculated properties (see <see cref="CalculatedPropertyAttribute"/>)
    /// are ignored.
    /// </remarks>
    public bool IsDirty()
    {
      foreach (var property in _propertyList)
      {
        if (property.IsCalculated)
          continue;
        var item = _fieldData[property.Index];
        if (item != null && item.IsDirty)
          return true;
      }
      return false;
    }

    /// <summary>
    /// Marks all fields as clean
    /// (not dirty).
    /// </summary>
    internal void MarkClean()
    {
      foreach (var item in _fieldData)
        if (item != null && item.IsDirty)
          item.MarkClean();
    }

    internal bool IsBusy()
    {
      foreach (var item in _fieldData)
        if (item != null && item.IsBusy)
          return true;
      return false;
    }

    /// <summary>
    /// Gets the first field value that is currently busy,
    /// or <see langword="null"/> if no field value is busy.
    /// </summary>
    internal INotifyBusy? GetBusyChild()
    {
      foreach (var item in _fieldData)
        if (item != null && item.Value is INotifyBusy { IsBusy: true } child)
          return child;
      return null;
    }

    #endregion

    #region  IUndoableObject

    private readonly Stack<byte[]> _stateStack = new();

    /// <summary>
    /// Gets the current edit level of the object.
    /// </summary>
    public int EditLevel => _stateStack.Count;

    void IUndoableObject.CopyState(int parentEditLevel, bool parentBindingEdit)
    {
      if (EditLevel + 1 > parentEditLevel)
        throw new UndoException(
          string.Format(
            Resources.EditLevelMismatchException, "CopyState"), GetType().Name,
            _parent?.GetType().Name, EditLevel, parentEditLevel - 1);

      IFieldData[] state = new IFieldData[_propertyList.Count];

      for (var index = 0; index < _fieldData.Length; index++)
      {
        var item = _fieldData[index];
        if (item != null)
        {
          if (item.Value is IUndoableObject child)
          {
            // cascade call to child
            child.CopyState(parentEditLevel, parentBindingEdit);
            // indicate that there was a value here
            state[index] = new FieldData<bool>(item.Name, true);
          }
          else
          {
            // add the IFieldData object
            state[index] = item;
          }
        }
      }

      // serialize the state and stack it
      using MemoryStream buffer = new MemoryStream();
      var formatter = _applicationContext.GetRequiredService<ISerializationFormatter>(); ;
      var stateList = new MobileList<IFieldData>(state.ToList());
      formatter.Serialize(buffer, stateList);
      _stateStack.Push(buffer.ToArray());
    }

    void IUndoableObject.UndoChanges(int parentEditLevel, bool parentBindingEdit)
    {
      if (EditLevel > 0)
      {
        if (EditLevel - 1 != parentEditLevel)
          throw new UndoException(
            string.Format(Resources.EditLevelMismatchException, "UndoChanges"),
            GetType().Name, _parent?.GetType().Name, EditLevel, parentEditLevel + 1);

        IFieldData[]? state;
        using (MemoryStream buffer = new MemoryStream(_stateStack.Pop()))
        {
          buffer.Position = 0;
          var formatter = _applicationContext.GetRequiredService<ISerializationFormatter>();
          state = [.. ((MobileList<IFieldData>)formatter.Deserialize(buffer)!)];
        }

        for (var index = 0; index < _fieldData.Length; index++)
        {
          var oldItem = state[index];
          var item = _fieldData[index];
          if (item != null)
          {
            if (item.Value is IUndoableObject undoable)
            {
              if (oldItem is null)
              {
                var propInfo = _propertyList.Where(r => r.Index == index).First();
                if (propInfo.RelationshipType.HasFlag(RelationshipTypes.LazyLoad))
                  undoable.UndoChanges(parentEditLevel, parentBindingEdit);
                _fieldData[index] = null;
              }
              else
              {
                undoable.UndoChanges(parentEditLevel, parentBindingEdit);
              }
            }
            else
            {
              _fieldData[index] = oldItem;
            }
          }
        }
      }
    }

    void IUndoableObject.AcceptChanges(int parentEditLevel, bool parentBindingEdit)
    {
      if (EditLevel - 1 != parentEditLevel)
        throw new UndoException(
          string.Format(Resources.EditLevelMismatchException, "AcceptChanges"),
          GetType().Name, _parent?.GetType().Name, EditLevel, parentEditLevel + 1);

      if (EditLevel > 0)
      {
        // discard latest recorded state
        _stateStack.Pop();

        foreach (var item in _fieldData)
        {
          if (item?.Value is IUndoableObject child)
          {
            // cascade call to child
            child.AcceptChanges(parentEditLevel, parentBindingEdit);
          }
        }
      }
    }

    #endregion

    #region  Child Objects 

    /// <summary>
    /// Returns a list of all child objects
    /// contained in the list of fields.
    /// </summary>
    /// <remarks>
    /// This method returns a list of actual child
    /// objects, not a list of
    /// <see cref="IFieldData" /> container objects.
    /// </remarks>
    public List<object> GetChildren()
    {
      List<object> result = [];
      foreach (var item in _fieldData)
        if (item != null && (item.Value is IEditableBusinessObject || item.Value is IEditableCollection))
          result.Add(item.Value);
      return result;
    }

    /// <summary>
    /// Invokes the data portal to update
    /// all child objects contained in 
    /// the list of fields.
    /// </summary>
    /// <param name="parameters">Paramters for method</param>
    public void UpdateChildren(params object[] parameters)
    {
      var dp = _applicationContext.CreateInstanceDI<DataPortal<IFieldData>>();
      foreach (var item in _fieldData)
      {
        if (item != null)
        {
          var obj = item.Value as ICslaObject;
          if (obj is IEditableBusinessObject || obj is IEditableCollection)
            dp.UpdateChild(obj, parameters);
        }
      }
    }

    /// <summary>
    /// Invokes the data portal to update
    /// all child objects, including those which are not dirty,
    /// contained in the list of fields.
    /// </summary>
    /// <param name="parameters">Paramters for method</param>
    public void UpdateAllChildren(params object[] parameters)
    {
      Server.ChildDataPortal portal = new Server.ChildDataPortal(_applicationContext);
      foreach (var item in _fieldData)
      {
        if (item != null)
        {
          var obj = item.Value as ICslaObject;
          if (obj is IEditableBusinessObject || obj is IEditableCollection)
            portal.UpdateAll(obj, parameters);
        }
      }
    }

    /// <summary>
    /// Asynchronously invokes the data portal to update
    /// all child objects contained in the list of fields.
    /// </summary>
    /// <param name="parameters">Parameters for method</param>
    public async Task UpdateChildrenAsync(params object[] parameters)
    {
      Server.ChildDataPortal portal = new Server.ChildDataPortal(_applicationContext);
      foreach (var item in _fieldData)
      {
        if (item != null)
        {
          var obj = item.Value as ICslaObject;
          if (obj is IEditableBusinessObject || obj is IEditableCollection)
            await portal.UpdateAsync(obj, parameters).ConfigureAwait(false);
        }
      }
    }

    /// <summary>
    /// Asynchronously invokes the data portal to update
    /// all child objects, including those which are not dirty,
    /// contained in the list of fields.
    /// </summary>
    /// <param name="parameters">Parameters for method</param>
    public async Task UpdateAllChildrenAsync(params object[] parameters)
    {
      Server.ChildDataPortal portal = new Server.ChildDataPortal(_applicationContext);
      foreach (var item in _fieldData)
      {
        if (item != null)
        {
          var obj = item.Value as ICslaObject;
          if (obj is IEditableBusinessObject || obj is IEditableCollection)
            await portal.UpdateAllAsync(obj, parameters).ConfigureAwait(false);
        }
      }
    }

    #endregion

    #region IMobileObject Members

    /// <summary>
    /// Override this method to insert your field values
    /// into the MobileFormatter serialization stream.
    /// </summary>
    /// <param name="info">
    /// Object containing the data to serialize.
    /// </param>
    protected override void OnGetState(SerializationInfo info)
    {
      info.AddValue("_businessObjectType", _businessObjectType);

      if (_stateStack.Count > 0)
        info.AddValue("_stateStack", _stateStack.ToArray());

      foreach (var data in GetSerializableFieldData())
      {
        if (data.Value is IUndoableObject)
          info.AddValue("child_" + data.Name, true, false);
        else if (data.Value == null || SerializationInfo.IsNativeType(data.Value.GetType()))
          info.AddValue(data.Name, data.Value, data.IsDirty);
      }
      base.OnGetState(info);
    }

    /// <summary>
    /// Gets the fields to serialize. The registered property metadata
    /// decides, because field data restored by n-level undo is created
    /// by deserialization and does not keep its own serializable flag.
    /// </summary>
    private IEnumerable<IFieldData> GetSerializableFieldData()
    {
      foreach (var property in _propertyList)
      {
        var data = _fieldData[property.Index];
        if (data != null && property.IsSerializable && data.IsSerializable)
          yield return data;
      }
    }

    /// <summary>
    /// Serializes child objects.
    /// </summary>
    /// <param name="info">Serialization state</param>
    /// <param name="formatter">Serializer instance</param>
    protected override void OnGetChildren(SerializationInfo info, MobileFormatter formatter)
    {
      foreach (var data in GetSerializableFieldData())
      {
        if (data.Value is null)
          continue;

        if (formatter.IsTypeSerializable(data.Value.GetType()))
        {
          SerializationInfo childInfo = formatter.SerializeObject(data.Value);
          info.AddChild(data.Name, childInfo.ReferenceId, data.IsDirty);
        }
      }
      base.OnGetChildren(info, formatter);
    }

    /// <summary>
    /// Override this method to retrieve your field values
    /// from the MobileFormatter serialization stream.
    /// </summary>
    /// <param name="info">
    /// Object containing the data to serialize.
    /// </param>
    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = Csla.Core.TrimmingMessages.TypeNameResolutionJustification)]
    protected override void OnSetState(SerializationInfo info)
    {
      string type = (string)info.Values["_businessObjectType"].Value!;
      Type businessObjecType = Reflection.MethodCaller.GetTypeCore(type, true)!;
      SetPropertyList(businessObjecType);

      _stateStack.Clear();
      if (info.Values.TryGetValue("_stateStack", out var stateStackField))
      {
        var stackArray = (IEnumerable<byte[]>)stateStackField.Value!;
        foreach (var item in stackArray.Reverse())
          _stateStack.Push(item);
      }

      _fieldData = new IFieldData[_propertyList.Count];

      foreach (IPropertyInfo property in _propertyList)
      {
        if (info.Values.TryGetValue(property.Name, out var value))
        {
          IFieldData data = GetOrCreateFieldData(property);
          data.Value = value.Value;

          if (!value.IsDirty)
            data.MarkClean();
        }
      }
      base.OnSetState(info);
    }

    /// <summary>
    /// Deserializes child objects.
    /// </summary>
    /// <param name="info">Serialization state</param>
    /// <param name="formatter">Serializer instance</param>
    protected override void OnSetChildren(SerializationInfo info, MobileFormatter formatter)
    {
      foreach (IPropertyInfo property in _propertyList)
      {
        if (info.Children.TryGetValue(property.Name, out var child))
        {
          IFieldData data = GetOrCreateFieldData(property);
          data.Value = formatter.GetObject(child.ReferenceId);
          if (!child.IsDirty)
            data.MarkClean();
        }
      }
      base.OnSetChildren(info, formatter);
    }

    #endregion

    /// <summary>
    /// Forces initialization of the static fields declared
    /// by a type, and any of its base class types.
    /// </summary>
    /// <remarks>
    /// This method takes no lock, so callers must call it before
    /// taking any CSLA lock (#5217).
    /// </remarks>
    /// <param name="type">Type of object to initialize.</param>
    public static void ForceStaticFieldInit([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type type)
    {
      const BindingFlags attr =
        BindingFlags.Static |
        BindingFlags.Public |
        BindingFlags.DeclaredOnly |
        BindingFlags.NonPublic;
      var t = type;
      while (t != null)
      {
        var fields = t.GetFields(attr);
        if (fields.Length > 0)
          fields[0].GetValue(null);
        t = t.BaseType;
      }
    }
#if NET8_0_OR_GREATER

    private static void OnAssemblyLoadContextUnload(AssemblyLoadContext context)
    {
      lock (_consolidatedLists)
        AssemblyLoadContextManager.RemoveFromCache((IDictionary<Type, Tuple<string?, ConsolidatedPropertyList>?>)_consolidatedLists, context);
    }
#endif
  }
}
