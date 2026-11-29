//-----------------------------------------------------------------------
// <copyright file="RabbitMqHelpers.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Shared RabbitMQ connection and queue helpers</summary>
//-----------------------------------------------------------------------

using RabbitMQ.Client;

namespace Csla.Channels.RabbitMq;

/// <summary>
/// Shared RabbitMQ connection and queue helpers.
/// </summary>
internal static class RabbitMqHelpers
{
  /// <summary>
  /// Creates a connection factory from a <c>rabbitmq://</c> URI,
  /// using its host, port and user information.
  /// </summary>
  /// <param name="uri">The data portal URI.</param>
  /// <remarks>
  /// The user name and password are percent-decoded, so reserved characters
  /// such as <c>@</c>, <c>:</c> or <c>/</c> can be given as <c>%40</c>, <c>%3A</c> or <c>%2F</c>.
  /// </remarks>
  public static ConnectionFactory CreateConnectionFactory(Uri uri)
  {
    if (uri is null)
      throw new ArgumentNullException(nameof(uri));

    var factory = new ConnectionFactory { HostName = uri.Host };
    // Uri.Port is -1 when the URI has no port and no default port for its scheme
    if (uri.Port > 0)
      factory.Port = uri.Port;
    // Uri.UserInfo is still percent-encoded; the password is everything after the first ':'
    var userInfo = uri.UserInfo;
    var separator = userInfo.IndexOf(':');
    var userName = separator < 0 ? userInfo : userInfo.Substring(0, separator);
    if (!string.IsNullOrWhiteSpace(userName))
      factory.UserName = Uri.UnescapeDataString(userName);
    if (separator >= 0)
      factory.Password = Uri.UnescapeDataString(userInfo.Substring(separator + 1));
    return factory;
  }

  /// <summary>
  /// Gets the durable flag and arguments used to declare a queue of the given type.
  /// </summary>
  /// <param name="queueType">The queue type.</param>
  /// <exception cref="ArgumentOutOfRangeException"><paramref name="queueType"/> is not a defined value.</exception>
  public static (bool Durable, IDictionary<string, object?>? Arguments) GetQueueDeclareSettings(RabbitMqQueueType queueType) =>
    queueType switch
    {
      RabbitMqQueueType.Durable => (true, null),
      RabbitMqQueueType.Quorum => (true, new Dictionary<string, object?> { ["x-queue-type"] = "quorum" }),
      RabbitMqQueueType.Transient => (false, null),
      _ => throw new ArgumentOutOfRangeException(nameof(queueType), queueType, null)
    };

  /// <summary>
  /// Declares a named, non-exclusive queue of the given type.
  /// </summary>
  /// <param name="channel">The channel.</param>
  /// <param name="queueName">The queue name.</param>
  /// <param name="queueType">The queue type.</param>
  public static Task<QueueDeclareOk> DeclareQueueAsync(IChannel channel, string queueName, RabbitMqQueueType queueType)
  {
    if (channel is null)
      throw new ArgumentNullException(nameof(channel));

    var (durable, arguments) = GetQueueDeclareSettings(queueType);
    return channel.QueueDeclareAsync(queue: queueName, durable: durable, exclusive: false, autoDelete: false, arguments: arguments);
  }
}
