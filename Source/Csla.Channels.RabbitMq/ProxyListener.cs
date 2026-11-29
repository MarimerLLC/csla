//-----------------------------------------------------------------------
// <copyright file="ProxyListener.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Handles replies from data portal server</summary>
//-----------------------------------------------------------------------

using System.Collections.Concurrent;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Csla.Channels.RabbitMq
{
  /// <summary>
  /// Handles replies from data portal server.
  /// </summary>
  /// <remarks>
  /// One listener is shared by every proxy that uses the same broker, reply queue
  /// and reply queue type. Each data portal call acquires the listener before it
  /// sends its request and releases it when it is done; the connection is opened
  /// by the first caller and closed when the last caller releases it.
  /// </remarks>
  internal class ProxyListener
  {
    private static readonly ConcurrentDictionary<string, ProxyListener> _listeners = new();

    private readonly Uri _queueUri;
    private readonly RabbitMqQueueType _replyQueueType;

    private readonly SemaphoreSlim _acquireLock = new(1, 1);
    private int _users;

    private IConnection? _connection;
    private IChannel? _channel;
    private string? _replyQueueName;

    private ProxyListener(Uri queueUri, RabbitMqQueueType replyQueueType)
    {
      _queueUri = queueUri;
      _replyQueueType = replyQueueType;
    }

    /// <summary>
    /// Gets the listener for the given URI and reply queue type, creating it if needed.
    /// </summary>
    /// <param name="queueUri">The data portal URI.</param>
    /// <param name="replyQueueType">Type of the named reply queue, used when the URI has a <c>reply=</c> query.</param>
    /// <exception cref="ArgumentNullException"><paramref name="queueUri"/> is <see langword="null"/>.</exception>
    public static ProxyListener GetListener(Uri queueUri, RabbitMqQueueType replyQueueType)
    {
      if (queueUri is null)
        throw new ArgumentNullException(nameof(queueUri));

      return _listeners.GetOrAdd(GetListenerKey(queueUri, replyQueueType), _ => new ProxyListener(queueUri, replyQueueType));
    }

    /// <summary>
    /// Gets the key that identifies a listener: the broker (scheme, user, host and port),
    /// the query (which names the reply queue) and the reply queue type.
    /// The data portal queue in the path doesn't affect where replies arrive.
    /// </summary>
    internal static string GetListenerKey(Uri queueUri, RabbitMqQueueType replyQueueType) =>
      $"{queueUri.GetComponents(UriComponents.SchemeAndServer | UriComponents.UserInfo, UriFormat.UriEscaped)}{queueUri.Query}|{replyQueueType}";

    /// <summary>
    /// Starts listening if this is the first caller, and registers the caller.
    /// Every successful call must be matched by a call to <see cref="ReleaseAsync"/>.
    /// </summary>
    /// <returns>The name of the reply queue.</returns>
    public async Task<string> AcquireAsync()
    {
      await _acquireLock.WaitAsync().ConfigureAwait(false);
      try
      {
        if (_replyQueueName is null)
        {
          try
          {
            await StartListeningAsync().ConfigureAwait(false);
          }
          catch
          {
            CloseConnection();
            throw;
          }
        }
        _users++;
        return _replyQueueName!;
      }
      finally
      {
        _acquireLock.Release();
      }
    }

    /// <summary>
    /// Unregisters a caller, and stops listening when it was the last one.
    /// </summary>
    public async Task ReleaseAsync()
    {
      await _acquireLock.WaitAsync().ConfigureAwait(false);
      try
      {
        if (_users > 0)
          _users--;
        if (_users == 0)
          CloseConnection();
      }
      finally
      {
        _acquireLock.Release();
      }
    }

    private async Task StartListeningAsync()
    {
      var factory = RabbitMqHelpers.CreateConnectionFactory(_queueUri);
      var connection = await factory.CreateConnectionAsync().ConfigureAwait(false);
      _connection = connection;
      var channel = await connection.CreateChannelAsync().ConfigureAwait(false);
      _channel = channel;

      string[] query;
      if (string.IsNullOrWhiteSpace(_queueUri.Query))
        query = [];
      else
        query = _queueUri.Query[1..].Split('&');

      bool isNamedReplyQueue;
      QueueDeclareOk replyQueue;
      if (query.Length == 0 || !query[0].StartsWith("reply="))
      {
        isNamedReplyQueue = false;
        // server-named, exclusive, auto-delete queue
        replyQueue = await channel.QueueDeclareAsync().ConfigureAwait(false);
      }
      else
      {
        isNamedReplyQueue = true;
        var split = query[0].Split('=');
        replyQueue = await RabbitMqHelpers.DeclareQueueAsync(channel, split[1], _replyQueueType).ConfigureAwait(false);
      }
      var replyQueueName = replyQueue.QueueName;

      var consumer = new AsyncEventingBasicConsumer(channel);
      consumer.ReceivedAsync += async (_, ea) =>
      {
        if (ea.BasicProperties.CorrelationId is null)
        {
          throw new InvalidOperationException($"{nameof(BasicDeliverEventArgs.BasicProperties)}.{nameof(IReadOnlyBasicProperties.CorrelationId)} == null");
        }

        if (Wip.WorkInProgress.TryRemove(ea.BasicProperties.CorrelationId, out WipItem? item))
        {
          item.Response = ea.Body.ToArray();
          item.ResetEvent.Set();
        }
        else
        {
          // reply doesn't match any WIP item on this machine, but
          // if we're using a named reply queue there could be other
          // listeners; if so requeue the message up to 9 times
          if (isNamedReplyQueue && ea.BasicProperties.Priority < 9)
          {
            var updatedBasicProperties = new BasicProperties(ea.BasicProperties);
            ++updatedBasicProperties.Priority;

            await channel.BasicPublishAsync(exchange: "", routingKey: replyQueueName, mandatory: true, basicProperties: updatedBasicProperties, body: ea.Body.ToArray());
          }
        }
      };
      await channel.BasicConsumeAsync(queue: replyQueueName, autoAck: true, consumer: consumer).ConfigureAwait(false);
      _replyQueueName = replyQueueName;
    }

    // Called only while holding _acquireLock
    private void CloseConnection()
    {
      _replyQueueName = null;
      _channel?.Dispose();
      _connection?.Dispose();
      _channel = null;
      _connection = null;
    }
  }
}
