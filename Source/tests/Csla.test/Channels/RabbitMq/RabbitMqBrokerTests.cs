//-----------------------------------------------------------------------
// <copyright file="RabbitMqBrokerTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Data portal tests against a real RabbitMQ broker</summary>
//-----------------------------------------------------------------------

using AwesomeAssertions;
using Csla.Channels.RabbitMq;
using Csla.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Csla.Test.ChannelsTest.RabbitMq;

/// <summary>
/// Runs the RabbitMQ data portal channel against a real broker.
/// </summary>
/// <remarks>
/// These tests need a broker, so they are skipped on the CI server and are
/// inconclusive unless the CSLA_TEST_RABBITMQ_URI environment variable names one,
/// for example <c>rabbitmq://localhost:5672</c>. To run them:
/// <code>
/// docker run -d --rm --name csla-rabbitmq -p 5672:5672 rabbitmq:4-alpine
/// set CSLA_TEST_RABBITMQ_URI=rabbitmq://localhost:5672
/// dotnet test Source\csla.test.slnx --filter "FullyQualifiedName~RabbitMqBrokerTests"
/// </code>
/// </remarks>
[TestClass]
[TestCategory("SkipOnCIServer")]
public class RabbitMqBrokerTests
{
  private const string BrokerUriVariable = "CSLA_TEST_RABBITMQ_URI";

  private Uri _brokerUri;
  private string _serviceQueue;
  private string _replyQueue;

  [TestInitialize]
  public void Initialize()
  {
    var brokerUri = Environment.GetEnvironmentVariable(BrokerUriVariable);
    if (string.IsNullOrWhiteSpace(brokerUri))
      Assert.Inconclusive($"Set {BrokerUriVariable} to a RabbitMQ broker URI to run this test.");
    _brokerUri = new Uri(brokerUri.TrimEnd('/'));
    var suffix = Guid.NewGuid().ToString("N");
    _serviceQueue = "csla-test-service-" + suffix;
    _replyQueue = "csla-test-reply-" + suffix;
  }

  [TestCleanup]
  public async Task Cleanup()
  {
    if (_brokerUri is null)
      return;
    await using var connection = await RabbitMqHelpers.CreateConnectionFactory(_brokerUri).CreateConnectionAsync();
    await using var channel = await connection.CreateChannelAsync();
    await channel.QueueDeleteAsync(_serviceQueue);
    await channel.QueueDeleteAsync(_replyQueue);
  }

  [TestMethod]
  [DataRow(RabbitMqQueueType.Durable)]
  [DataRow(RabbitMqQueueType.Quorum)]
  public async Task Fetch_WithServerNamedReplyQueue(RabbitMqQueueType queueType)
  {
    using var portal = await StartPortalAsync(queueType);
    var dataPortal = CreateClient(_serviceQueue, RabbitMqQueueType.Durable);

    var result = await dataPortal.FetchAsync("Abdi");

    result.Name.Should().Be("Abdi");
    await AssertQueueTypeAsync(_serviceQueue, queueType);
  }

  [TestMethod]
  [DataRow(RabbitMqQueueType.Durable)]
  [DataRow(RabbitMqQueueType.Quorum)]
  public async Task Fetch_WithNamedReplyQueue(RabbitMqQueueType queueType)
  {
    using var portal = await StartPortalAsync(queueType);
    var dataPortal = CreateClient($"{_serviceQueue}?reply={_replyQueue}", queueType);

    var result = await dataPortal.FetchAsync("Abdi");

    result.Name.Should().Be("Abdi");
    await AssertQueueTypeAsync(_serviceQueue, queueType);
    await AssertQueueTypeAsync(_replyQueue, queueType);
  }

  [TestMethod]
  public async Task Fetch_ConcurrentCallsAllComplete()
  {
    using var portal = await StartPortalAsync(RabbitMqQueueType.Durable);
    var dataPortal = CreateClient(_serviceQueue, RabbitMqQueueType.Durable);

    var names = Enumerable.Range(0, 20).Select(i => "name" + i).ToList();
    var results = await Task.WhenAll(names.Select(name => dataPortal.FetchAsync(name)));

    results.Select(r => r.Name).Should().Equal(names);
  }

  private async Task<RabbitMqPortal> StartPortalAsync(RabbitMqQueueType queueType)
  {
    var services = new ServiceCollection();
    services.AddCsla(o => o
      .DataPortal(o => o
        .AddServerSideDataPortal(o => o
          .UseRabbitMqPortal(o =>
          {
            o.DataPortalUri = new Uri(_brokerUri, _serviceQueue);
            o.QueueType = queueType;
          }))));
    var provider = services.BuildServiceProvider();
    var portal = provider.GetRequiredService<IRabbitMqPortalFactory>().CreateRabbitMqPortal();
    await portal.StartListening();
    return portal;
  }

  private IDataPortal<RabbitMqTestPerson> CreateClient(string pathAndQuery, RabbitMqQueueType replyQueueType)
  {
    var services = new ServiceCollection();
    services.AddCsla(o => o
      .DataPortal(o => o
        .AddClientSideDataPortal(o => o
          .UseRabbitMqProxy(o =>
          {
            o.DataPortalUrl = new Uri(_brokerUri, pathAndQuery).ToString();
            o.ReplyQueueType = replyQueueType;
            o.Timeout = TimeSpan.FromSeconds(15);
          }))));
    return services.BuildServiceProvider().GetRequiredService<IDataPortal<RabbitMqTestPerson>>();
  }

  /// <summary>
  /// RabbitMQ accepts a redeclare only with equivalent settings, so the queue
  /// redeclares with the expected settings, and a declare that names the other
  /// queue type fails with PRECONDITION_FAILED.
  /// </summary>
  private async Task AssertQueueTypeAsync(string queueName, RabbitMqQueueType expected)
  {
    var otherType = expected == RabbitMqQueueType.Quorum ? "classic" : "quorum";
    await using var connection = await RabbitMqHelpers.CreateConnectionFactory(_brokerUri).CreateConnectionAsync();

    await using (var channel = await connection.CreateChannelAsync())
      await RabbitMqHelpers.DeclareQueueAsync(channel, queueName, expected);

    await using (var channel = await connection.CreateChannelAsync())
    {
      var act = () => channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false,
        arguments: new Dictionary<string, object> { ["x-queue-type"] = otherType });
      (await act.Should().ThrowAsync<OperationInterruptedException>())
        .Which.ShutdownReason!.ReplyCode.Should().Be(Constants.PreconditionFailed);
    }
  }
}

[Serializable]
public partial class RabbitMqTestPerson : BusinessBase<RabbitMqTestPerson>
{
  public static readonly PropertyInfo<string> NameProperty = RegisterProperty<string>(nameof(Name));
  public string Name
  {
    get => GetProperty(NameProperty);
    set => SetProperty(NameProperty, value);
  }

  [Fetch]
  private void Fetch(string name)
  {
    using (BypassPropertyChecks)
      Name = name;
  }
}
