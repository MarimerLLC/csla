//-----------------------------------------------------------------------
// <copyright file="PropertyInfoManager.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Indicates that the specified property belongs</summary>
//-----------------------------------------------------------------------

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Csla.Reflection;


#if NET8_0_OR_GREATER
using System.Runtime.Loader;

using Csla.Runtime;
#endif
using Csla.Properties;

namespace Csla.Core.FieldManager
{
  /// <summary>
  /// Compare to PropertyInfo x with y for sorting
  /// </summary>
  internal class PropertyComparer : Comparer<IPropertyInfo>
  {
    public override int Compare(IPropertyInfo? x, IPropertyInfo? y)
    {
      return StringComparer.InvariantCulture.Compare(x?.Name, y?.Name);
    }
  }

  /// <summary>
  /// Manages the PropertyInfo data for business object types.
  /// </summary>
  public static class PropertyInfoManager
  {
#if NET9_0_OR_GREATER
    private static readonly Lock _cacheLock = new();
#else
    private static readonly object _cacheLock = new();
#endif

#if NET8_0_OR_GREATER
    private static ConcurrentDictionary<Type, Tuple<string?, PropertyInfoList>>? _propertyInfoCache;

    [MemberNotNull(nameof(_propertyInfoCache))]
    private static ConcurrentDictionary<Type, Tuple<string?, PropertyInfoList>> PropertyInfoCache
#else
    private static ConcurrentDictionary<Type, PropertyInfoList>? _propertyInfoCache;

    private static ConcurrentDictionary<Type, PropertyInfoList> PropertyInfoCache
#endif
    {
      get
      {
        if (_propertyInfoCache == null)
        {
          lock (_cacheLock)
          {
#if NET8_0_OR_GREATER
            _propertyInfoCache ??= new ConcurrentDictionary<Type, Tuple<string?, PropertyInfoList>>();
#else
            _propertyInfoCache ??= new ConcurrentDictionary<Type, PropertyInfoList>();
#endif
          }
        }

        return _propertyInfoCache;
      }
    }

    [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2067:UnrecognizedReflectionPattern", Justification = "Type in cache is the same as objectType")]
    internal static PropertyInfoList GetPropertyListCache([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type objectType)
    {
      var cache = PropertyInfoCache;

#if NET8_0_OR_GREATER
      var list = cache.GetOrAdd(objectType, type => 
      {
        // run the static initializers before taking the cache lock (#5217)
        FieldDataManager.ForceStaticFieldInit(type);
        lock (_cacheLock) 
        {
          if (cache.TryGetValue(type, out var alreadyCachedInstance))
          {
            return alreadyCachedInstance;
          }

          var cacheInstance = AssemblyLoadContextManager.CreateCacheInstance(type, new PropertyInfoList(), OnAssemblyLoadContextUnload);
          return cacheInstance;
        }
      }).Item2;
#else
      var list = cache.GetOrAdd(objectType, type => 
      {
        // run the static initializers before taking the cache lock (#5217)
        FieldDataManager.ForceStaticFieldInit(type);
        lock (_cacheLock) 
        {
          if (cache.TryGetValue(type, out var alreadyCachedInstance)) 
          {
            return alreadyCachedInstance;
          }

          return new PropertyInfoList();
        }
      });
#endif

      return list;
    }

    /// <summary>
    /// Indicates that the specified property belongs
    /// to the type.
    /// </summary>
    /// <typeparam name="T">
    /// Type of property.
    /// </typeparam>
    /// <param name="objectType">
    /// Type of object to which the property belongs.
    /// </param>
    /// <param name="info">
    /// PropertyInfo object for the property.
    /// </param>
    /// <returns>
    /// The provided IPropertyInfo object.
    /// </returns>
    internal static PropertyInfo<T> RegisterProperty<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] T>([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type objectType, PropertyInfo<T> info)
    {
      var list = GetPropertyListCache(objectType);
      lock (list)
      {
        if (list.IsLocked)
          throw new InvalidOperationException(string.Format(Resources.PropertyRegisterNotAllowed, info.Name, objectType.Name));

        // This is the semantic code for RegisterProperty
        //if (list.Any(pi => pi.Name == info.Name))
        //  throw new InvalidOperationException(string.Format(Resources.PropertyRegisterDuplicateNotAllowed, info.Name));
        //list.Add(info);
        //list.Sort();

        // Optimized code
        // BinarySearch uses the same comparer as list.Sort() to find the item in a sorted list.
        // If not found then returns the negative index for item in sorted list (to insert). 
        // This allows us to insert the item right away with no need for explicit Sort on the list.
        var index = list.BinarySearch(info, new PropertyComparer());
        // if found then throw DuplicateNotAllowed
        if (index >= 0)
          throw new InvalidOperationException(string.Format(Resources.PropertyRegisterDuplicateNotAllowed, info.Name));

        // insert info at correct sorted index
        list.Insert(~index, info);
      }
      return info;
    }

    /// <summary>
    /// Returns a copy of the property list for
    /// a given business object type. Returns
    /// null if there are no properties registered
    /// for the type.
    /// </summary>
    /// <param name="objectType">
    /// The business object type.
    /// </param>
    /// <remarks>
    /// The type's static initializers run, or are waited for when another thread
    /// is running them, before the list is copied, so the copy holds every
    /// property the type registers.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="objectType"/> is <see langword="null"/>.</exception>
    public static PropertyInfoList GetRegisteredProperties([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type objectType)
    {
      if (objectType is null)
        throw new ArgumentNullException(nameof(objectType));

      // return a copy of the list to avoid
      // possible locking issues
      var list = GetPropertyListCache(objectType);

      // the list is locked once the field manager consolidated it, which happens only after the
      // type's static initializers ran; until then, wait for any static constructor that another
      // thread is still running, so the copy holds every registered property (#5223)
      if (!list.IsLocked)
        FieldDataManager.ForceStaticFieldInit(objectType);

      lock (list)
        return new PropertyInfoList(list);
    }

    /// <summary>
    /// Returns a registered property for a given type and property name.
    /// </summary>
    /// <param name="objectType">The business object type.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <exception cref="ArgumentNullException"><paramref name="objectType"/> or <paramref name="propertyName"/> is <see langword="null"/>.</exception>
    public static IPropertyInfo? GetRegisteredProperty([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type objectType, string propertyName)
    {
      if (objectType is null)
        throw new ArgumentNullException(nameof(objectType));
      if (propertyName is null)
        throw new ArgumentNullException(nameof(propertyName));

      return GetRegisteredProperties(objectType).FirstOrDefault(p => p.Name == propertyName);
    }
#if NET8_0_OR_GREATER

    private static void OnAssemblyLoadContextUnload(AssemblyLoadContext context)
    {
      context.Unloading -= OnAssemblyLoadContextUnload;

      var cache = PropertyInfoCache;

      lock (cache)
        AssemblyLoadContextManager.RemoveFromCache((IDictionary<Type, Tuple<string?, PropertyInfoList>?>)cache, context, true);
    }
#endif
  }
}
