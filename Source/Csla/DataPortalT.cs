//-----------------------------------------------------------------------
// <copyright file="DataPortalT.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Client side data portal used for making asynchronous</summary>
//-----------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Principal;
using Csla.Configuration;
using Csla.Core;
using Csla.DataPortalClient;
using Csla.Properties;
using Csla.Reflection;

namespace Csla
{
  /// <summary>
  /// Client side data portal used for making asynchronous
  /// data portal calls in .NET.
  /// </summary>
  /// <typeparam name="T">
  /// Type of business object.
  /// </typeparam>
  public class DataPortal<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] T> 
    : IDataPortal<T>, IChildDataPortal<T>, IDataPortal, IChildDataPortal,
      IDataPortalOperationInvoker<T>, IChildDataPortalOperationInvoker<T> where T : notnull, ICslaObject
  {
    /// <summary>
    /// Gets or sets the current ApplicationContext object.
    /// </summary>
    private readonly ApplicationContext _applicationContext;
    private readonly IDataPortalProxy _dataPortalProxy;
    private readonly IDataPortalCache _cache;
    private readonly DataPortalClientOptions _dataPortalClientOptions;

    /// <summary>
    /// Creates an instance of the type
    /// </summary>
    /// <param name="applicationContext">ApplicationContext</param>
    /// <param name="proxy"></param>
    /// <param name="dataPortalCache">Data portal cache service</param>
    /// <param name="dataPortalOptions"></param>
    /// <exception cref="ArgumentNullException"><paramref name="applicationContext"/>, <paramref name="proxy"/>, <paramref name="dataPortalCache"/> or <paramref name="dataPortalOptions"/> is <see langword="null"/>.</exception>
    public DataPortal(ApplicationContext applicationContext, IDataPortalProxy proxy, IDataPortalCache dataPortalCache, DataPortalOptions dataPortalOptions)
    {
      if (dataPortalOptions is null)
        throw new ArgumentNullException(nameof(dataPortalOptions));
      _applicationContext = applicationContext ?? throw new ArgumentNullException(nameof(applicationContext));
      _dataPortalProxy = proxy ?? throw new ArgumentNullException(nameof(proxy));
      _cache = dataPortalCache ?? throw new ArgumentNullException(nameof(dataPortalCache));
      _dataPortalClientOptions = dataPortalOptions.DataPortalClientOptions;
    }

    /// @endcond
    private Reflection.ServiceProviderMethodCaller? _serviceProviderMethodCaller;
    private Reflection.ServiceProviderMethodCaller ServiceProviderMethodCaller
    {
      get
      {
        _serviceProviderMethodCaller ??= _applicationContext.CreateInstanceDI<ServiceProviderMethodCaller>();
        return _serviceProviderMethodCaller;
      }
    }

    private async Task<object> DoCreateAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria, bool isSync, CancellationToken ct = default)
    {
      _ = ServiceProviderMethodCaller.TryGetProviderMethodInfoFor<CreateAttribute>(objectType, criteria, out var method);
      var operationName = method != null ? Server.DataPortalOperationNameHelper.ComputeOperationName<CreateAttribute>(method.MethodInfo) : null;
      return await DoCreateCoreAsync(objectType, criteria, isSync, operationName, method?.MethodInfo.RunLocal() ?? false, ct);
    }

    private async Task<object> DoCreateCoreAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria, bool isSync, string? operationName, bool runLocal, CancellationToken ct = default)
    {
      if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.CreateObject, objectType, Server.DataPortal.GetCriteriaArray(criteria), ct))
        throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException, "create", objectType.Name));

      var proxy = GetDataPortalProxy(runLocal);
      var dpContext = new Server.DataPortalContext(_applicationContext, proxy.IsServerRemote)
      {
        OperationName = operationName
      };

      Server.DataPortalResult result = default!;
      try
      {
        result = await _cache.GetDataPortalResultAsync(objectType, criteria, DataPortalOperations.Create,
          async () => await proxy.Create(objectType, criteria, dpContext, isSync));
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
        {
          if (ex.InnerExceptions[0] is Server.DataPortalException dpe)
            HandleCreateDataPortalException(dpe);
        }
        throw new DataPortalException($"DataPortal.Create {Resources.Failed}", ex, null);
      }
      catch (Server.DataPortalException ex)
      {
        HandleCreateDataPortalException(ex);
      }

      return result.ReturnObject!;
    }

    [DoesNotReturn]
    private void HandleCreateDataPortalException(Server.DataPortalException ex)
    {
      HandleDataPortalException("Create", ex);
    }

    /// <inheritdoc />
    public T Create(params object?[]? criteria)
    {
      return (T)Create(typeof(T), Server.DataPortal.GetCriteriaFromArray(criteria));
    }

    /// <summary>
    /// Manager method for synchronous Create operation; delegating to async version
    /// </summary>
    /// <param name="objectType">The type of object to instantiate and initialise</param>
    /// <param name="criteria">The criteria required to perform the creation operation</param>
    /// <returns>Returns a new, initialised object of the type requested</returns>
    private object Create([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria)
    {
      try
      {
        return DoCreateAsync(objectType, criteria, true).Result;
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
          throw ex.InnerExceptions[0];
        else
          throw;
      }
    }

    /// <inheritdoc />
    public async Task<T> CreateAsync(params object?[]? criteria)
    {
      return (T)await DoCreateAsync(typeof(T), Server.DataPortal.GetCriteriaFromArray(criteria), false);
    }

    private async Task<object> DoFetchAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria, bool isSync, CancellationToken ct = default)
    {
      if (typeof(ICommandObject).IsAssignableFrom(objectType))
      {
        return await DoExecuteAsync(objectType, criteria, isSync);
      }

      _ = ServiceProviderMethodCaller.TryGetProviderMethodInfoFor<FetchAttribute>(objectType, criteria, out var method);
      var operationName = method != null ? Server.DataPortalOperationNameHelper.ComputeOperationName<FetchAttribute>(method.MethodInfo) : null;
      return await DoFetchCoreAsync(objectType, criteria, isSync, operationName, method?.MethodInfo.RunLocal() ?? false, ct);
    }

    private async Task<object> DoFetchCoreAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria, bool isSync, string? operationName, bool runLocal, CancellationToken ct = default)
    {
      if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.GetObject, objectType, Server.DataPortal.GetCriteriaArray(criteria), ct))
        throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException, "get", objectType.Name));

      var proxy = GetDataPortalProxy(runLocal);
      var dpContext = new Server.DataPortalContext(_applicationContext, proxy.IsServerRemote)
      {
        OperationName = operationName
      };

      Server.DataPortalResult result = default!;
      try
      {
        result = await _cache.GetDataPortalResultAsync(objectType, criteria, DataPortalOperations.Fetch,
          async () => await proxy.Fetch(objectType, criteria, dpContext, isSync));
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
        {
          if (ex.InnerExceptions[0] is Server.DataPortalException dpe)
            HandleFetchDataPortalException(dpe);
        }
        throw new DataPortalException($"DataPortal.Fetch {Resources.Failed}", ex, null);
      }
      catch (Server.DataPortalException ex)
      {
        HandleFetchDataPortalException(ex);
      }

      return result.ReturnObject!;
    }

    private async Task<object> DoExecuteAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria, bool isSync, CancellationToken ct = default)
    {
      _ = ServiceProviderMethodCaller.TryGetProviderMethodInfoFor<ExecuteAttribute>(objectType, criteria, out var method);
      var operationName = method != null ? Server.DataPortalOperationNameHelper.ComputeOperationName<ExecuteAttribute>(method.MethodInfo) : null;
      return await DoExecuteCoreAsync(objectType, criteria, isSync, operationName, method?.MethodInfo.RunLocal() ?? false, ct);
    }

    private async Task<object> DoExecuteCoreAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria, bool isSync, string? operationName, bool runLocal, CancellationToken ct = default)
    {
      if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.EditObject, objectType, Server.DataPortal.GetCriteriaArray(criteria), ct))
        throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
          "execute",
          objectType.Name));

      var proxy = GetDataPortalProxy(runLocal);
      var dpContext = new Server.DataPortalContext(_applicationContext, proxy.IsServerRemote)
      {
        OperationName = operationName
      };

      Server.DataPortalResult result = default!;
      try
      {
        result = await _cache.GetDataPortalResultAsync(objectType, criteria, DataPortalOperations.Execute,
          async () => await proxy.Fetch(objectType, criteria, dpContext, isSync));
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
        {
          if (ex.InnerExceptions[0] is Server.DataPortalException dpe)
            HandleDataPortalException("Execute", dpe);
        }
        throw new DataPortalException($"DataPortal.Execute {Resources.Failed}", ex, null);
      }
      catch (Server.DataPortalException ex)
      {
        HandleDataPortalException("Execute", ex);
      }

      return result.ReturnObject!;
    }

    [DoesNotReturn]
    private void HandleFetchDataPortalException(Server.DataPortalException ex)
    {
      HandleDataPortalException("Fetch", ex);
    }

    /// <inheritdoc />
    public T Fetch(params object?[]? criteria)
    {
      return (T)Fetch(typeof(T), Server.DataPortal.GetCriteriaFromArray(criteria));
    }

    /// <summary>
    /// Manager method for synchronous fetch operation; delegating to async version
    /// </summary>
    /// <param name="objectType">The type of object to instantiate and load</param>
    /// <param name="criteria">The criteria required to perform the load operation</param>
    /// <returns>Returns a populated object of the type requested</returns>
    private object Fetch([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria)
    {
      try
      {
        return DoFetchAsync(objectType, criteria, true).Result;
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
          throw ex.InnerExceptions[0];
        else
          throw;
      }
    }

    /// <inheritdoc />
    public async Task<T> FetchAsync(params object?[]? criteria)
    {
      return (T)await DoFetchAsync(typeof(T), Server.DataPortal.GetCriteriaFromArray(criteria), false);
    }

    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = Csla.Core.TrimmingMessages.BusinessTypeJustification)]
    private async Task<T> DoUpdateAsync(T obj, bool isSync, CancellationToken ct = default)
    {
      var operation = DataPortalOperations.Update;
      Type objectType = obj.GetType();

      IDataPortalProxy proxy;
      var factoryInfo = Server.ObjectFactoryAttribute.GetObjectFactoryAttribute(objectType);
      if (factoryInfo != null)
      {
        Server.DataPortalMethodInfo? method = null;
        var factoryLoader = _applicationContext.CurrentServiceProvider.GetService(typeof(Server.IObjectFactoryLoader)) as Server.IObjectFactoryLoader;
        var factoryType = TryGetClientFactoryType(factoryLoader, factoryInfo.FactoryTypeName);

        if (obj is ICommandObject)
        {
          operation = DataPortalOperations.Execute;
          if (!await Csla.Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.EditObject, obj, ct))
            throw new Csla.Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
              "execute",
              objectType.Name));
          if (factoryType != null)
            method = Server.DataPortalMethodCache.GetMethodInfo(factoryType, factoryInfo.ExecuteMethodName, [obj]);
        }
        else
        {
          if (obj is Core.BusinessBase bbase)
          {
            if (bbase.IsDeleted)
            {
              if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.DeleteObject, obj, ct))
                throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
                                                                          "delete",
                                                                          objectType.Name));
              if (factoryType != null)
                method = Server.DataPortalMethodCache.GetMethodInfo(factoryType, factoryInfo.DeleteMethodName, [obj]);
            }
            // must check the same authorization rules as for data portal operation methods
            else if (bbase.IsNew)
            {
              if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.CreateObject, obj, ct))
                throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
                                                                          "create",
                                                                          objectType.Name));
              if (factoryType != null)
                method = Server.DataPortalMethodCache.GetMethodInfo(factoryType, factoryInfo.UpdateMethodName, [obj]);
            }
            else
            {
              if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.EditObject, obj, ct))
                throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
                                                                          "save",
                                                                          objectType.Name));
              if (factoryType != null)
                method = Server.DataPortalMethodCache.GetMethodInfo(factoryType, factoryInfo.UpdateMethodName, [obj]);
            }
          }
          else
          {
            if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.EditObject, obj, ct))
              throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
                                                                        "save",
                                                                        objectType.Name));

            if (factoryType != null)
              method = Server.DataPortalMethodCache.GetMethodInfo(factoryType, factoryInfo.UpdateMethodName, [obj]);
          }
        }

        var runLocal = method?.RunLocal ?? false;
        proxy = GetDataPortalProxy(runLocal);
      }
      else
      {
        Reflection.ServiceProviderMethodInfo? method;
        var criteria = Server.DataPortal.GetCriteriaArray(Server.EmptyCriteria.Instance);
        if (obj is ICommandObject)
        {
          operation = DataPortalOperations.Execute;
          if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.EditObject, obj, ct))
            throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
              "execute",
              objectType.Name));
          _ = ServiceProviderMethodCaller.TryFindDataPortalMethod<ExecuteAttribute>(objectType, criteria, out method);
        }
        else
        {
          if (obj is BusinessBase bbase)
          {
            if (bbase.IsDeleted)
            {
              if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.DeleteObject, obj, ct))
                throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
                  "delete",
                  objectType.Name));
              _ = ServiceProviderMethodCaller.TryFindDataPortalMethod<DeleteSelfAttribute>(objectType, criteria, out method);
            }
            else if (bbase.IsNew)
            {
              if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.CreateObject, obj, ct))
                throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
                  "create",
                  objectType.Name));
              _ = ServiceProviderMethodCaller.TryFindDataPortalMethod<InsertAttribute>(objectType, criteria, out method);
            }
            else
            {
              if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.EditObject, obj, ct))
                throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException,
                  "save",
                  objectType.Name));
              _ = ServiceProviderMethodCaller.TryFindDataPortalMethod<UpdateAttribute>(objectType, criteria, out method);
            }
          }
          else
          {
            _ = ServiceProviderMethodCaller.TryFindDataPortalMethod<UpdateAttribute>(objectType, criteria, out method);
          }
        }
        proxy = GetDataPortalProxy(method);
      }

      var dpContext = new Server.DataPortalContext(_applicationContext, proxy.IsServerRemote);

      Server.DataPortalResult result = default!;
      try
      {
        if (!proxy.IsServerRemote && _dataPortalClientOptions.AutoCloneOnUpdate)
        {
          // when using local data portal, automatically
          // clone original object before saving
          if (obj is ICloneable cloneable)
            obj = (T)cloneable.Clone();
          result = await _cache.GetDataPortalResultAsync(objectType, obj, operation,
            async () => await proxy.Update(obj, dpContext, isSync));
        }
        else
        {
          var contextManager = _applicationContext.ApplicationContextAccessor;
          try
          {
            result = await _cache.GetDataPortalResultAsync(objectType, obj, operation,
              async () => await proxy.Update(obj, dpContext, isSync));
          }
          catch
          {
            if (obj is IUseApplicationContext useContext)
              useContext.ApplicationContext.ApplicationContextAccessor = contextManager;
            throw;
          }
        }
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
        {
          if (ex.InnerExceptions[0] is Server.DataPortalException dpe)
            HandleUpdateDataPortalException(dpe);
        }
        throw new DataPortalException($"DataPortal.Update {Resources.Failed}", ex, null);
      }
      catch (Server.DataPortalException ex)
      {
        HandleUpdateDataPortalException(ex);
      }

      return (T)result.ReturnObject!;
    }

    /// <summary>
    /// Resolves the factory type on the client without throwing. The client only
    /// needs the type to read RunLocal from the factory method; in an n-tier
    /// deployment the factory assembly usually exists only on the server, so an
    /// unresolvable type means "call the configured proxy". The server resolves
    /// the type again and reports a missing factory there. Only type-load
    /// failures are ignored; any other loader exception still surfaces.
    /// </summary>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    private static Type? TryGetClientFactoryType(Server.IObjectFactoryLoader? factoryLoader, string factoryTypeName)
    {
      if (factoryLoader is null)
        return null;
      try
      {
        return factoryLoader.GetFactoryType(factoryTypeName);
      }
      catch (Exception ex) when (ex is InvalidOperationException or TypeLoadException or FileNotFoundException or FileLoadException or BadImageFormatException)
      {
        return null;
      }
    }

    [DoesNotReturn]
    private void HandleUpdateDataPortalException(Server.DataPortalException ex)
    {
      HandleDataPortalException("Update", ex);
    }

    [DoesNotReturn]
    private void HandleDataPortalException(string operation, Server.DataPortalException ex)
    {
      var result = ex.Result;
      var original = ex.InnerException!;
      if (original.InnerException != null)
        original = original.InnerException;
      throw new DataPortalException(String.Format("DataPortal.{2} {0} ({1})", Resources.Failed, original.Message, operation), ex.InnerException!, result.ReturnObject);
    }

    /// <inheritdoc />
    public T Update(T obj)
    {
      if (obj is null)
        throw new ArgumentNullException(nameof(obj));

      try
      {
        return DoUpdateAsync(obj, true).Result;
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
          throw ex.InnerExceptions[0];
        else
          throw;
      }
    }

    /// <inheritdoc />
    public Task<T> UpdateAsync(T obj)
    {
      if (obj is null)
        throw new ArgumentNullException(nameof(obj));

      return DoUpdateAsync(obj, false);
    }

    private async Task DoDeleteAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria, bool isSync, CancellationToken ct = default)
    {
      _ = ServiceProviderMethodCaller.TryGetProviderMethodInfoFor<DeleteAttribute>(objectType, criteria, out var method);
      var operationName = method != null ? Server.DataPortalOperationNameHelper.ComputeOperationName<DeleteAttribute>(method.MethodInfo) : null;
      await DoDeleteCoreAsync(objectType, criteria, isSync, operationName, method?.MethodInfo.RunLocal() ?? false, ct);
    }

    private async Task DoDeleteCoreAsync([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria, bool isSync, string? operationName, bool runLocal, CancellationToken ct = default)
    {
      if (!await Rules.BusinessRules.HasPermissionAsync(_applicationContext, Rules.AuthorizationActions.DeleteObject, objectType, Server.DataPortal.GetCriteriaArray(criteria), ct))
        throw new Security.SecurityException(string.Format(Resources.UserNotAuthorizedException, "delete", objectType.Name));

      var proxy = GetDataPortalProxy(runLocal);
      var dpContext = new Server.DataPortalContext(_applicationContext, proxy.IsServerRemote)
      {
        OperationName = operationName
      };
      try
      {
        var result = await _cache.GetDataPortalResultAsync(objectType, criteria, DataPortalOperations.Delete,
          async () => await proxy.Delete(objectType, criteria, dpContext, isSync));
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
        {
          if (ex.InnerExceptions[0] is Server.DataPortalException dpe)
            HandleDeleteDataPortalException(dpe);
        }
        throw new DataPortalException($"DataPortal.Delete {Resources.Failed}", ex, null);
      }
      catch (Server.DataPortalException ex)
      {
        HandleDeleteDataPortalException(ex);
      }
    }

    [DoesNotReturn]
    private void HandleDeleteDataPortalException(Server.DataPortalException ex)
    {
      HandleDataPortalException("Delete", ex);
    }

    /// <inheritdoc />
    public void Delete(params object?[]? criteria)
    {
      Delete(typeof(T), Server.DataPortal.GetCriteriaFromArray(criteria));
    }

    /// <summary>
    /// Manager method for synchronous Delete operation; delegating to async version
    /// </summary>
    /// <param name="objectType">The type of object to instantiate and load</param>
    /// <param name="criteria">The criteria required to perform the load operation</param>
    /// <returns>Returns a populated object of the type requested</returns>
    private void Delete([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type objectType, object criteria)
    {
      try
      {
        var task = DoDeleteAsync(objectType, criteria, true);
        if (!task.IsCompleted)
          task.RunSynchronously();
        if (task.Exception != null)
          throw task.Exception;
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
          throw ex.InnerExceptions[0];
        else
          throw;
      }
    }

    /// <inheritdoc />
    public Task DeleteAsync(params object?[]? criteria)
    {
      return DoDeleteAsync(typeof(T), Server.DataPortal.GetCriteriaFromArray(criteria), false);
    }

    /// <inheritdoc />
    public T Execute(T command)
    {
      if (command is null)
        throw new ArgumentNullException(nameof(command));

      return Update(command);
    }

    /// <inheritdoc />
    public T Execute(params object?[]? criteria)
    {
      return (T)DoFetchAsync(typeof(T), Server.DataPortal.GetCriteriaFromArray(criteria), true).Result;
    }

    /// <inheritdoc />
    public Task<T> ExecuteAsync(T command)
    {
      if (command is null)
        throw new ArgumentNullException(nameof(command));

      return DoUpdateAsync(command, false);
    }

    /// <inheritdoc />
    public async Task<T> ExecuteAsync(params object?[]? criteria)
    {
      return (T)await DoFetchAsync(typeof(T), Server.DataPortal.GetCriteriaFromArray(criteria), false);
    }

    #region Pre-resolved operations

    /// <summary>
    /// Returns the operation name supplied by generated code, after checking it is not null, empty or white space.
    /// </summary>
    private static string ValidateOperationName(string operationName)
    {
      if (operationName is null)
        throw new ArgumentNullException(nameof(operationName));
      if (string.IsNullOrWhiteSpace(operationName))
        throw new ArgumentException(string.Format(Resources.StringNotNullOrWhiteSpaceException, nameof(operationName)), nameof(operationName));
      return operationName;
    }

    /// <summary>
    /// Converts the explicit criteria array supplied by generated code into
    /// the criteria object used by the data portal. A single criteria value
    /// that is itself an array of reference types (for example string[] or
    /// object[]) is wrapped so it is not expanded into separate criteria values.
    /// </summary>
    private static object GetOperationCriteria(object?[]? criteria)
    {
      if (criteria is { Length: 1 } && criteria[0] is object[])
        return new Core.MobileList<object?>(criteria);
      return Server.DataPortal.GetCriteriaFromArray(criteria);
    }

    private static void WaitSynchronously(Task task)
    {
      try
      {
        task.Wait();
      }
      catch (AggregateException ex)
      {
        if (ex.InnerExceptions.Count > 0)
          throw ex.InnerExceptions[0];
        else
          throw;
      }
    }

    private static TResult WaitSynchronously<TResult>(Task<TResult> task)
    {
      WaitSynchronously((Task)task);
      return task.Result;
    }

    /// <inheritdoc />
    T IDataPortalOperationInvoker<T>.CreateByOperation(string operationName, bool runLocal, object?[]? criteria)
      => (T)WaitSynchronously(DoCreateCoreAsync(typeof(T), GetOperationCriteria(criteria), true, ValidateOperationName(operationName), runLocal));

    /// <inheritdoc />
    async Task<T> IDataPortalOperationInvoker<T>.CreateByOperationAsync(string operationName, bool runLocal, object?[]? criteria)
      => (T)await DoCreateCoreAsync(typeof(T), GetOperationCriteria(criteria), false, ValidateOperationName(operationName), runLocal);

    /// <inheritdoc />
    T IDataPortalOperationInvoker<T>.FetchByOperation(string operationName, bool runLocal, object?[]? criteria)
      => (T)WaitSynchronously(DoFetchByOperationAsync(ValidateOperationName(operationName), runLocal, criteria, true));

    /// <inheritdoc />
    async Task<T> IDataPortalOperationInvoker<T>.FetchByOperationAsync(string operationName, bool runLocal, object?[]? criteria)
      => (T)await DoFetchByOperationAsync(ValidateOperationName(operationName), runLocal, criteria, false);

    private Task<object> DoFetchByOperationAsync(string operationName, bool runLocal, object?[]? criteria, bool isSync)
    {
      // As with FetchAsync, fetching a command object is an execute
      // operation; the fetch operation name does not apply to it.
      if (typeof(ICommandObject).IsAssignableFrom(typeof(T)))
        return DoExecuteCoreAsync(typeof(T), GetOperationCriteria(criteria), isSync, null, runLocal);
      return DoFetchCoreAsync(typeof(T), GetOperationCriteria(criteria), isSync, operationName, runLocal);
    }

    /// <inheritdoc />
    T IDataPortalOperationInvoker<T>.ExecuteByOperation(string operationName, bool runLocal, object?[]? criteria)
      => (T)WaitSynchronously(DoExecuteCoreAsync(typeof(T), GetOperationCriteria(criteria), true, ValidateOperationName(operationName), runLocal));

    /// <inheritdoc />
    async Task<T> IDataPortalOperationInvoker<T>.ExecuteByOperationAsync(string operationName, bool runLocal, object?[]? criteria)
      => (T)await DoExecuteCoreAsync(typeof(T), GetOperationCriteria(criteria), false, ValidateOperationName(operationName), runLocal);

    /// <inheritdoc />
    void IDataPortalOperationInvoker<T>.DeleteByOperation(string operationName, bool runLocal, object?[]? criteria)
      => WaitSynchronously(DoDeleteCoreAsync(typeof(T), GetOperationCriteria(criteria), true, ValidateOperationName(operationName), runLocal));

    /// <inheritdoc />
    Task IDataPortalOperationInvoker<T>.DeleteByOperationAsync(string operationName, bool runLocal, object?[]? criteria)
      => DoDeleteCoreAsync(typeof(T), GetOperationCriteria(criteria), false, ValidateOperationName(operationName), runLocal);

    /// <inheritdoc />
    T IChildDataPortalOperationInvoker<T>.CreateChildByOperation(string operationName, object?[]? criteria)
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return (T)portal.CreateByOperation(typeof(T), operationName, criteria);
    }

    /// <inheritdoc />
    Task<T> IChildDataPortalOperationInvoker<T>.CreateChildByOperationAsync(string operationName, object?[]? criteria)
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return portal.CreateByOperationAsync<T>(operationName, criteria);
    }

    /// <inheritdoc />
    T IChildDataPortalOperationInvoker<T>.FetchChildByOperation(string operationName, object?[]? criteria)
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return (T)portal.FetchByOperation(typeof(T), operationName, criteria);
    }

    /// <inheritdoc />
    Task<T> IChildDataPortalOperationInvoker<T>.FetchChildByOperationAsync(string operationName, object?[]? criteria)
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return portal.FetchByOperationAsync<T>(operationName, criteria);
    }

    #endregion

    private IDataPortalProxy GetDataPortalProxy(Reflection.ServiceProviderMethodInfo? method)
    {
      if (method != null)
        return GetDataPortalProxy(method.MethodInfo.RunLocal());
      else
        return GetDataPortalProxy(false);
    }

    private IDataPortalProxy GetDataPortalProxy(bool forceLocal)
    {
      if (forceLocal || _applicationContext.IsOffline)
        return _applicationContext.CreateInstanceDI<Channels.Local.LocalProxy>();
      else
        return _dataPortalProxy;
    }

    /// <summary>
    /// Creates and initializes a new
    /// child business object.
    /// </summary>
    public T CreateChild()
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return (T)(portal.Create(typeof(T)));
    }

    /// <inheritdoc />
    public T CreateChild(params object?[]? criteria)
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return (T)(portal.Create(typeof(T), criteria));
    }

    /// <summary>
    /// Creates and initializes a new
    /// child business object.
    /// </summary>
    public async Task<T> CreateChildAsync()
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return await portal.CreateAsync<T>();
    }

    /// <inheritdoc />
    public async Task<T> CreateChildAsync(params object?[]? criteria)
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return await portal.CreateAsync<T>(criteria);
    }

    /// <summary>
    /// Fetches an existing
    /// child business object.
    /// </summary>
    public T FetchChild()
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return (T)(portal.Fetch(typeof(T)));
    }

    /// <inheritdoc />
    public T FetchChild(params object?[]? criteria)
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return (T)(portal.Fetch(typeof(T), criteria));
    }

    /// <summary>
    /// Fetches an existing
    /// child business object.
    /// </summary>
    public async Task<T> FetchChildAsync()
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return await portal.FetchAsync<T>();
    }

    /// <inheritdoc />
    public async Task<T> FetchChildAsync(params object?[]? criteria)
    {
      var portal = new Server.ChildDataPortal(_applicationContext);
      return await portal.FetchAsync<T>(criteria);
    }

    /// <inheritdoc />
    public void UpdateChild(T child)
    {
      if (child is null)
        throw new ArgumentNullException(nameof(child));

      var portal = new Server.ChildDataPortal(_applicationContext);
      portal.Update(child);
    }

    /// <inheritdoc />
    public void UpdateChild(ICslaObject child, params object?[]? parameters)
    {
      if (child is null)
        throw new ArgumentNullException(nameof(child));

      var portal = new Server.ChildDataPortal(_applicationContext);
      portal.Update(child, parameters);
    }

    /// <inheritdoc />
    public void UpdateChild(T child, params object?[]? parameters)
    {
      if (child is null)
        throw new ArgumentNullException(nameof(child));

      var portal = new Server.ChildDataPortal(_applicationContext);
      portal.Update(child, parameters);
    }

    /// <inheritdoc />
    public async Task UpdateChildAsync(T child)
    {
      if (child is null)
        throw new ArgumentNullException(nameof(child));

      var portal = new Server.ChildDataPortal(_applicationContext);
      await portal.UpdateAsync(child).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task UpdateChildAsync(T child, params object?[]? parameters)
    {
      if (child is null)
        throw new ArgumentNullException(nameof(child));

      var portal = new Server.ChildDataPortal(_applicationContext);
      await portal.UpdateAsync(child, parameters).ConfigureAwait(false);
    }

    async Task<ICslaObject> IDataPortal.CreateAsync(params object?[]? criteria) => await CreateAsync(criteria);
    async Task<ICslaObject> IDataPortal.FetchAsync(params object?[]? criteria) => await FetchAsync(criteria);
    async Task<ICslaObject> IDataPortal.UpdateAsync(ICslaObject obj) => await UpdateAsync((T)obj);
    async Task<ICslaObject> IDataPortal.ExecuteAsync(ICslaObject command) => await ExecuteAsync((T)command);
    async Task<ICslaObject> IDataPortal.ExecuteAsync(params object?[]? criteria) => await ExecuteAsync(criteria);
    ICslaObject IDataPortal.Create(params object?[]? criteria) => Create(criteria);
    ICslaObject IDataPortal.Fetch(params object?[]? criteria) => Fetch(criteria);
    ICslaObject IDataPortal.Execute(ICslaObject obj) => Execute((T)obj);
    ICslaObject IDataPortal.Execute(params object?[]? criteria) => Execute(criteria);
    ICslaObject IDataPortal.Update(ICslaObject obj) => Update((T)obj);

    async Task<object> IChildDataPortal.CreateChildAsync(params object?[]? criteria) => Task.FromResult(await CreateChildAsync(criteria));
    async Task<object> IChildDataPortal.FetchChildAsync(params object?[]? criteria) => Task.FromResult(await FetchChildAsync(criteria));
    async Task IChildDataPortal.UpdateChildAsync(ICslaObject obj, params object?[]? parameters) => await UpdateChildAsync((T)obj);
    object IChildDataPortal.CreateChild(params object?[]? criteria) => CreateChild(criteria);
    object IChildDataPortal.FetchChild(params object?[]? criteria) => FetchChild(criteria);
    void IChildDataPortal.UpdateChild(ICslaObject obj, params object?[]? parameters) => UpdateChild(obj, parameters);
  }

  internal static class Extensions
  {
    internal static bool RunLocal(this System.Reflection.MethodInfo t)
    {
      return t.CustomAttributes.Any(a => a.AttributeType == typeof(RunLocalAttribute));
    }
  }
}
