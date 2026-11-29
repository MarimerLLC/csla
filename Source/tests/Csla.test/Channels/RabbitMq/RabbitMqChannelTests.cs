//-----------------------------------------------------------------------
// <copyright file="RabbitMqChannelTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Tests for RabbitMQ channel connection and queue settings</summary>
//-----------------------------------------------------------------------

using AwesomeAssertions;
using Csla.Channels.RabbitMq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RabbitMQ.Client;

namespace Csla.Test.ChannelsTest.RabbitMq;

[TestClass]
public class RabbitMqChannelTests
{
  [TestMethod]
  public void CreateConnectionFactory_UsesPortFromUri()
  {
    var factory = RabbitMqHelpers.CreateConnectionFactory(new Uri("rabbitmq://broker:5673/myservice"));

    factory.HostName.Should().Be("broker");
    factory.Port.Should().Be(5673);
  }

  [TestMethod]
  public void CreateConnectionFactory_UsesDefaultPortWhenUriHasNone()
  {
    var factory = RabbitMqHelpers.CreateConnectionFactory(new Uri("rabbitmq://broker/myservice"));

    factory.Port.Should().Be(AmqpTcpEndpoint.UseDefaultPort);
  }

  [TestMethod]
  public void CreateConnectionFactory_UsesUserInfoFromUri()
  {
    var factory = RabbitMqHelpers.CreateConnectionFactory(new Uri("rabbitmq://alice:secret@broker/myservice"));

    factory.UserName.Should().Be("alice");
    factory.Password.Should().Be("secret");
  }

  [TestMethod]
  public void CreateConnectionFactory_KeepsDefaultCredentialsWithoutUserInfo()
  {
    var factory = RabbitMqHelpers.CreateConnectionFactory(new Uri("rabbitmq://broker/myservice"));

    factory.UserName.Should().Be(ConnectionFactory.DefaultUser);
    factory.Password.Should().Be(ConnectionFactory.DefaultPass);
  }

  [TestMethod]
  public void GetQueueDeclareSettings_Durable()
  {
    var (durable, arguments) = RabbitMqHelpers.GetQueueDeclareSettings(RabbitMqQueueType.Durable);

    durable.Should().BeTrue();
    arguments.Should().BeNull();
  }

  [TestMethod]
  public void GetQueueDeclareSettings_Quorum()
  {
    var (durable, arguments) = RabbitMqHelpers.GetQueueDeclareSettings(RabbitMqQueueType.Quorum);

    durable.Should().BeTrue();
    arguments.Should().NotBeNull();
    arguments.Should().ContainKey("x-queue-type").WhoseValue.Should().Be("quorum");
  }

  [TestMethod]
  public void GetQueueDeclareSettings_Transient()
  {
    var (durable, arguments) = RabbitMqHelpers.GetQueueDeclareSettings(RabbitMqQueueType.Transient);

    durable.Should().BeFalse();
    arguments.Should().BeNull();
  }

  [TestMethod]
  public void GetQueueDeclareSettings_UndefinedValueThrows()
  {
    var act = () => RabbitMqHelpers.GetQueueDeclareSettings((RabbitMqQueueType)42);

    act.Should().Throw<ArgumentOutOfRangeException>();
  }

  [TestMethod]
  public void PortalOptions_DefaultQueueTypeIsDurable()
  {
    new RabbitMqPortalOptions().QueueType.Should().Be(RabbitMqQueueType.Durable);
  }

  [TestMethod]
  public void ProxyOptions_DefaultReplyQueueTypeIsDurable()
  {
    new RabbitMqProxyOptions().ReplyQueueType.Should().Be(RabbitMqQueueType.Durable);
  }
}
