//-----------------------------------------------------------------------
// <copyright file="ClientMissingFactoryTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Remote save of ObjectFactory objects when the client cannot load the factory type</summary>
//-----------------------------------------------------------------------

using AwesomeAssertions;
using Csla.Configuration;
using Csla.Core;
using Csla.DataPortalClient;
using Csla.Server;
using Csla.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Test.ObjectFactory
{
  /// <summary>
  /// In an n-tier deployment the factory assembly usually exists only on the
  /// server. The client must still send the save to the remote data portal
  /// (issue #5155).
  /// </summary>
  [TestClass]
  public class ClientMissingFactoryTests
  {
    private CslaTestHost _testHost;
    private UpdateRecorder _recorder;

    [TestInitialize]
    public void Initialize()
    {
      _recorder = new UpdateRecorder();
      _testHost = CslaTestHost.Create(options => options.ConfigureServices(services =>
      {
        services.AddSingleton(_recorder);
        services.AddTransient<IDataPortalProxy, RecordingRemoteProxy>();
      }));
    }

    [TestCleanup]
    public void Cleanup()
    {
      _testHost?.Dispose();
    }

    [TestMethod]
    public async Task SaveNewObject_FactoryTypeNotOnClient_CallsRemoteProxy()
    {
      var root = _testHost.GetDataPortal<ClientMissingFactoryRoot>().Create();
      root.Name = "new";

      _ = await root.SaveAsync();

      _recorder.Updates.Should().Be(1);
    }

    [TestMethod]
    public void SaveExistingObject_FactoryTypeNotOnClient_CallsRemoteProxy()
    {
      var root = _testHost.GetDataPortal<ClientMissingFactoryRoot>().Create();
      root.MarkAsOld();
      root.Name = "changed";

      _ = root.Save();

      _recorder.Updates.Should().Be(1);
    }

    [TestMethod]
    public async Task DeleteObject_FactoryTypeNotOnClient_CallsRemoteProxy()
    {
      var root = _testHost.GetDataPortal<ClientMissingFactoryRoot>().Create();
      root.MarkAsOld();
      root.Delete();

      _ = await root.SaveAsync();

      _recorder.Updates.Should().Be(1);
    }

    [TestMethod]
    public async Task ExecuteCommand_FactoryTypeNotOnClient_CallsRemoteProxy()
    {
      var dataPortal = _testHost.GetDataPortal<ClientMissingFactoryCommand>();
      var command = dataPortal.Create();

      _ = await dataPortal.ExecuteAsync(command);

      _recorder.Updates.Should().Be(1);
    }

    [TestMethod]
    public void SaveWithLocalDataPortal_FactoryTypeMissing_ThrowsFromServer()
    {
      using var testHost = CslaTestHost.Create();
      var root = testHost.ApplicationContext.CreateInstanceDI<ClientMissingFactoryRoot>();
      root.Name = "new";

      var act = () => root.Save();

      act.Should().Throw<Csla.DataPortalException>()
        .Which.BusinessException.Should().BeOfType<InvalidOperationException>();
    }

    [TestMethod]
    public void SaveThroughRemoteDataPortal_FactoryOnlyOnServer_RunsServerFactory()
    {
      using var testHost = CslaTestHost.Create(t => t.ConfigureCsla(opts => opts.DataPortal(dp => dp
        .AddClientSideDataPortal(c => c.UseFakeRemoteDataPortalProxy())
        .AddServerSideDataPortal(s => s.RegisterObjectFactoryLoader<ServerOnlyFactoryLoader>()))));
      var root = testHost.GetDataPortal<ClientMissingFactoryRoot>().Create();
      root.Name = "new";

      root = root.Save();

      root.Name.Should().Be("updated on server");
      root.IsNew.Should().BeFalse();
    }
  }

  [Server.ObjectFactory("Csla.Test.ObjectFactory.ServerOnlyFactory, Csla.Test.ServerOnlyDal")]
  [Serializable]
  public class ClientMissingFactoryRoot : BusinessBase<ClientMissingFactoryRoot>
  {
    public static readonly PropertyInfo<string> NameProperty = RegisterProperty<string>(nameof(Name));
    public string Name
    {
      get => GetProperty(NameProperty);
      set => SetProperty(NameProperty, value);
    }

    public void MarkAsOld() => MarkOld();
  }

  [Server.ObjectFactory("Csla.Test.ObjectFactory.ServerOnlyFactory, Csla.Test.ServerOnlyDal")]
  [Serializable]
  public class ClientMissingFactoryCommand : CommandBase<ClientMissingFactoryCommand>
  {
  }

  /// <summary>
  /// Factory that only the "server" can resolve, through <see cref="ServerOnlyFactoryLoader"/>.
  /// </summary>
  public class ServerOnlyFactory(ApplicationContext applicationContext) : Server.ObjectFactory(applicationContext)
  {
    public object Create()
    {
      var obj = ApplicationContext.CreateInstanceDI<ClientMissingFactoryRoot>();
      MarkNew(obj);
      return obj;
    }

    public object Update(ClientMissingFactoryRoot obj)
    {
      obj.Name = "updated on server";
      MarkOld(obj);
      return obj;
    }
  }

  /// <summary>
  /// Resolves the factory type only on the logical server, like a client
  /// that does not reference the DAL assembly.
  /// </summary>
  public class ServerOnlyFactoryLoader(ApplicationContext applicationContext) : IObjectFactoryLoader
  {
    public Type GetFactoryType(string factoryName)
      => applicationContext.LogicalExecutionLocation == ApplicationContext.LogicalExecutionLocations.Server
        ? typeof(ServerOnlyFactory)
        : throw new InvalidOperationException($"Factory type {factoryName} is not available on the client");

    public object GetFactory(string factoryName)
      => applicationContext.CreateInstanceDI(GetFactoryType(factoryName));
  }

  public class UpdateRecorder
  {
    public int Updates { get; set; }
  }

  /// <summary>
  /// Stands in for a remote data portal: create returns a new instance, update
  /// records the call and returns the object, without running server-side code.
  /// </summary>
  public class RecordingRemoteProxy(ApplicationContext applicationContext, UpdateRecorder recorder) : IDataPortalProxy
  {
    public bool IsServerRemote => true;

    public Task<Server.DataPortalResult> Create(Type objectType, object criteria, DataPortalContext context, bool isSync)
      => Task.FromResult(new Server.DataPortalResult(applicationContext, applicationContext.CreateInstanceDI(objectType)));

    public Task<Server.DataPortalResult> Fetch(Type objectType, object criteria, DataPortalContext context, bool isSync)
      => throw new NotSupportedException();

    public Task<Server.DataPortalResult> Delete(Type objectType, object criteria, DataPortalContext context, bool isSync)
      => throw new NotSupportedException();

    public Task<Server.DataPortalResult> Update(ICslaObject obj, DataPortalContext context, bool isSync)
    {
      recorder.Updates++;
      return Task.FromResult(new Server.DataPortalResult(applicationContext, obj));
    }
  }
}
