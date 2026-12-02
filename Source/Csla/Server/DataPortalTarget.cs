//-----------------------------------------------------------------------
// <copyright file="DataPortalTarget.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Encapsulates server-side data portal invocations</summary>
//-----------------------------------------------------------------------

using System.Collections.Concurrent;
using Csla.Core;

#if NET8_0_OR_GREATER
using System.Runtime.Loader;

using Csla.Runtime;
#endif
using Csla.Reflection;

namespace Csla.Server
{
  internal class DataPortalTarget : LateBoundObject
  {
#if NET8_0_OR_GREATER
    private static readonly ConcurrentDictionary<Type, Tuple<string?, DataPortalMethodNames>> _methodNameList = new();
#else
    private static readonly ConcurrentDictionary<Type, DataPortalMethodNames> _methodNameList = new();
#endif

    private readonly IDataPortalTarget? _target;
    private readonly IDataPortalOperationMapping? _operationMapping;
    private readonly IDataPortalOperationNamedMapping? _namedMapping;
    private readonly ApplicationContext _applicationContext;
    private readonly TimeSpan _waitForIdleTimeout;
    private readonly DataPortalMethodNames _methodNames;

    public DataPortalTarget(object obj, ApplicationContext applicationContext, Configuration.CslaOptions cslaOptions)
      : base(obj)
    {
      _target = obj as IDataPortalTarget;
      // Generated mappings that don't know all of the object's operation
      // methods (a subclass that declares its own but isn't partial) are not
      // used, so reflection-based dispatch decides without a first-chance
      // DataPortalOperationNotSupportedException.
      if (obj is not IDataPortalOperationMappingScope scope || scope.KnowsAllOperations())
      {
        _operationMapping = obj as IDataPortalOperationMapping;
        _namedMapping = obj as IDataPortalOperationNamedMapping;
      }
      _applicationContext = applicationContext;
      _waitForIdleTimeout = TimeSpan.FromSeconds(cslaOptions.DefaultWaitForIdleTimeoutInSeconds);

#if NET8_0_OR_GREATER
      var objectType = obj.GetType();

      var methodNameListInfo = _methodNameList.GetOrAdd(
        objectType,
        _ => AssemblyLoadContextManager.CreateCacheInstance(
          objectType,
          DataPortalMethodNames.Default,
          OnAssemblyLoadContextUnload
        )
      );

      _methodNames = methodNameListInfo.Item2;
#else
      _methodNames = _methodNameList.GetOrAdd(obj.GetType(),
        _ => DataPortalMethodNames.Default);
#endif
    }

    public void OnDataPortalInvoke(DataPortalEventArgs eventArgs)
    {
      if (_target != null)
        _target.DataPortal_OnDataPortalInvoke(eventArgs);
      else
        CallInstanceMethodIfImplemented(_methodNames.OnDataPortalInvoke, eventArgs);
    }

    public void Child_OnDataPortalInvoke(DataPortalEventArgs eventArgs)
    {
      if (_target != null)
        _target.Child_OnDataPortalInvoke(eventArgs);
      else
        CallInstanceMethodIfImplemented("Child_OnDataPortalInvoke", eventArgs);
    }


    public void OnDataPortalInvokeComplete(DataPortalEventArgs eventArgs)
    {
      if (_target != null)
        _target.DataPortal_OnDataPortalInvokeComplete(eventArgs);
      else
        CallInstanceMethodIfImplemented(_methodNames.OnDataPortalInvokeComplete, eventArgs);
    }

    internal void Child_OnDataPortalInvokeComplete(DataPortalEventArgs eventArgs)
    {
      if (_target != null)
        _target.Child_OnDataPortalInvokeComplete(eventArgs);
      else
        CallInstanceMethodIfImplemented("Child_OnDataPortalInvokeComplete", eventArgs);
    }

    internal void OnDataPortalException(DataPortalEventArgs eventArgs, Exception ex)
    {
      if (_target != null)
        _target.DataPortal_OnDataPortalException(eventArgs, ex);
      else
        CallInstanceMethodIfImplemented(_methodNames.OnDataPortalException, eventArgs, ex);
    }


    internal void Child_OnDataPortalException(DataPortalEventArgs eventArgs, Exception ex)
    {
      if (_target != null)
        _target.Child_OnDataPortalException(eventArgs, ex);
      else
        CallInstanceMethodIfImplemented("Child_OnDataPortalException", eventArgs, ex);
    }

    // Instance is a business object, whose type the data portal preserves for trimming,
    // so this calls MethodCaller directly rather than the LateBoundObject members
    // that warn about arbitrary objects.
    private void CallInstanceMethodIfImplemented(string method)
      => MethodCaller.CallMethodIfImplementedCore(Instance, method, false);

    private void CallInstanceMethodIfImplemented(string method, params object?[]? parameters)
      => MethodCaller.CallMethodIfImplementedCore(Instance, method, true, parameters);

    public void ThrowIfBusy()
    {
      if (Instance is ITrackStatus busy && busy.IsBusy)
        throw new InvalidOperationException($"{Instance.GetType().Name}.IsBusy == true");
    }

    public async Task WaitForIdle()
    {
      if (_target is not null) 
      {
        await _target.WaitForIdle(_waitForIdleTimeout).ConfigureAwait(false);
      }
      else if(Instance is INotifyBusy notifyBusy) 
      {
        await BusyHelper.WaitForIdle(notifyBusy, _waitForIdleTimeout).ConfigureAwait(false);
      }
      else 
      {
        CallInstanceMethodIfImplemented(nameof(IDataPortalTarget.WaitForIdle), _waitForIdleTimeout);
      }
    }

    public void MarkNew()
    {
      if (_target != null)
        _target.MarkNew();
      else
        CallInstanceMethodIfImplemented("MarkNew");
    }

    public void MarkAsChild()
    {
      if (_target != null)
        _target.MarkAsChild();
      else
        CallInstanceMethodIfImplemented("MarkAsChild");
    }

    internal void MarkOld()
    {
      if (_target != null)
        _target.MarkOld();
      else
        CallInstanceMethodIfImplemented("MarkOld");
    }

    private async Task InvokeOperationAsync<T>(object criteria, bool isSync, string? operationName = null)
      where T : DataPortalOperationAttribute
    {
      var criteriaArray = DataPortal.GetCriteriaArray(criteria);

      // Try name-based dispatch first
      if (operationName != null && _namedMapping != null)
      {
        try
        {
          var serviceProvider = _applicationContext.CurrentServiceProvider;
          await _namedMapping.InvokeNamedOperationAsync(
            operationName, isSync, criteriaArray, serviceProvider
          ).ConfigureAwait(false);
          return;
        }
        catch (DataPortalOperationNotSupportedException)
        {
          // Fall through to criteria-based path
        }
      }

      // Try criteria-based dispatch
      if (_operationMapping != null)
      {
        try
        {
          var serviceProvider = _applicationContext.CurrentServiceProvider;
          await _operationMapping.InvokeOperationAsync(
            typeof(T), isSync, criteriaArray, serviceProvider
          ).ConfigureAwait(false);
          return;
        }
        catch (DataPortalOperationNotSupportedException)
        {
          // Fall through to reflection path
        }
      }

      object?[] parameters = criteriaArray!;
      await CallMethodTryAsyncDICore<T>(isSync, parameters).ConfigureAwait(false);
    }

    private async Task InvokeChildOperationAsync<T>(object?[]? parameters, string? operationName = null)
      where T : DataPortalChildOperationAttribute
    {
      // Try name-based dispatch first
      if (operationName != null && _namedMapping != null)
      {
        try
        {
          var serviceProvider = _applicationContext.CurrentServiceProvider;
          await _namedMapping.InvokeNamedOperationAsync(
            operationName, false, parameters, serviceProvider
          ).ConfigureAwait(false);
          return;
        }
        catch (DataPortalOperationNotSupportedException)
        {
          // Fall through to criteria-based path
        }
      }

      if (_operationMapping != null)
      {
        try
        {
          var serviceProvider = _applicationContext.CurrentServiceProvider;
          await _operationMapping.InvokeOperationAsync(
            typeof(T), false, parameters, serviceProvider
          ).ConfigureAwait(false);
          return;
        }
        catch (DataPortalOperationNotSupportedException)
        {
          // Fall through to reflection path
        }
      }
      await CallMethodTryAsyncDICore<T>(false, parameters).ConfigureAwait(false);
    }

    public Task CreateAsync(object criteria, bool isSync, string? operationName = null)
    {
      return InvokeOperationAsync<CreateAttribute>(criteria, isSync, operationName);
    }

    public Task CreateChildAsync(params object?[]? parameters)
    {
      return InvokeChildOperationAsync<CreateChildAttribute>(parameters);
    }

    public Task CreateChildAsync(string? operationName, object?[]? parameters)
    {
      return InvokeChildOperationAsync<CreateChildAttribute>(parameters, operationName);
    }

    public Task FetchAsync(object criteria, bool isSync, string? operationName = null)
    {
      return InvokeOperationAsync<FetchAttribute>(criteria, isSync, operationName);
    }

    public Task FetchChildAsync(params object?[]? parameters)
    {
      return InvokeChildOperationAsync<FetchChildAttribute>(parameters);
    }

    public Task FetchChildAsync(string? operationName, object?[]? parameters)
    {
      return InvokeChildOperationAsync<FetchChildAttribute>(parameters, operationName);
    }

    public Task ExecuteAsync(object criteria, bool isSync, string? operationName = null)
    {
      return InvokeOperationAsync<ExecuteAttribute>(criteria, isSync, operationName);
    }

    public async Task UpdateAsync(bool isSync)
    {
      if (Instance is BusinessBase busObj)
      {
        if (busObj.IsDeleted)
        {
          if (!busObj.IsNew)
          {
            // tell the object to delete itself
            await InvokeOperationAsync<DeleteSelfAttribute>(EmptyCriteria.Instance, isSync, "DeleteSelf").ConfigureAwait(false);
          }
          MarkNew();
        }
        else
        {
          if (busObj.IsNew)
          {
            // tell the object to insert itself
            await InvokeOperationAsync<InsertAttribute>(EmptyCriteria.Instance, isSync, "Insert").ConfigureAwait(false);
          }
          else
          {
            // tell the object to update itself
            await InvokeOperationAsync<UpdateAttribute>(EmptyCriteria.Instance, isSync, "Update").ConfigureAwait(false);
          }
          MarkOld();
        }
      }
      else
      {
        // this is an updatable collection or some other
        // non-BusinessBase type of object
        // tell the object to update itself
        await InvokeOperationAsync<UpdateAttribute>(EmptyCriteria.Instance, isSync, "Update").ConfigureAwait(false);
        MarkOld();
      }
    }

    public async Task UpdateChildAsync(params object?[]? parameters)
    {
      // tell the business object to update itself
      if (Instance is BusinessBase busObj)
      {
        if (busObj.IsDeleted)
        {
          if (!busObj.IsNew)
          {
            // tell the object to delete itself
            await InvokeChildOperationAsync<DeleteSelfChildAttribute>(parameters).ConfigureAwait(false);
            MarkNew();
          }
        }
        else
        {
          if (busObj.IsNew)
          {
            // tell the object to insert itself
            await InvokeChildOperationAsync<InsertChildAttribute>(parameters).ConfigureAwait(false);
          }
          else
          {
            // tell the object to update itself
            await InvokeChildOperationAsync<UpdateChildAttribute>(parameters).ConfigureAwait(false);
          }
          MarkOld();
        }

      }
      else if (Instance is ICommandObject)
      {
        // tell the object to update itself
        await InvokeChildOperationAsync<ExecuteChildAttribute>(parameters).ConfigureAwait(false);
      }
      else
      {
        // this is an updatable collection or some other
        // non-BusinessBase type of object
        // tell the object to update itself
        await InvokeChildOperationAsync<UpdateChildAttribute>(parameters).ConfigureAwait(false);
        MarkOld();
      }
    }

    public Task ExecuteAsync(bool isSync)
    {
      return InvokeOperationAsync<ExecuteAttribute>(EmptyCriteria.Instance, isSync, "Execute");
    }

    public Task DeleteAsync(object criteria, bool isSync, string? operationName = null)
    {
      return InvokeOperationAsync<DeleteAttribute>(criteria, isSync, operationName);
    }

#if NET8_0_OR_GREATER
    private static void OnAssemblyLoadContextUnload(AssemblyLoadContext context)
    {
      AssemblyLoadContextManager.RemoveFromCache((IDictionary<Type, Tuple<string?, DataPortalMethodNames>?>)_methodNameList, context, true);
    }
#endif
  }

  internal class DataPortalMethodNames
  {
    public static readonly DataPortalMethodNames Default = new();
    public string OnDataPortalInvoke { get; set; } = "DataPortal_OnDataPortalInvoke";
    public string OnDataPortalInvokeComplete { get; set; } = "DataPortal_OnDataPortalInvokeComplete";
    public string OnDataPortalException { get; set; } = "DataPortal_OnDataPortalException";
  }
}
