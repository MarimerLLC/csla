//-----------------------------------------------------------------------
// <copyright file="RabbitMqProxyOptions.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Options for RabbitMqProxy</summary>
//-----------------------------------------------------------------------

namespace Csla.Channels.RabbitMq
{
  /// <summary>
  /// Options for RabbitMqProxy
  /// </summary>
  public class RabbitMqProxyOptions
  {
    /// <summary>
    /// Data portal server endpoint URL
    /// </summary>
    public string DataPortalUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the timeout for network
    /// operations (default is 30 seconds).
    /// </summary>
    public TimeSpan Timeout { get; set; } = new(0, 0, 30);

    /// <summary>
    /// Gets or sets the type of the named reply queue
    /// (default is <see cref="RabbitMqQueueType.Durable"/>).
    /// </summary>
    /// <remarks>
    /// Only used when <see cref="DataPortalUrl"/> names a reply queue
    /// with <c>?reply=name</c>. Without it, the client uses a server-named,
    /// exclusive reply queue that is deleted when the client disconnects.
    /// </remarks>
    public RabbitMqQueueType ReplyQueueType { get; set; } = RabbitMqQueueType.Durable;
  }
}
