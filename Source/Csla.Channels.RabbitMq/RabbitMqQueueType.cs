//-----------------------------------------------------------------------
// <copyright file="RabbitMqQueueType.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Type of queue declared by the RabbitMQ data portal channel</summary>
//-----------------------------------------------------------------------

namespace Csla.Channels.RabbitMq;

/// <summary>
/// Type of queue declared by the RabbitMQ data portal channel.
/// </summary>
public enum RabbitMqQueueType
{
  /// <summary>
  /// A durable classic queue. Works with RabbitMQ 3.x and 4.x.
  /// This is the default.
  /// </summary>
  Durable,
  /// <summary>
  /// A quorum queue (<c>x-queue-type: quorum</c>), which is durable and
  /// replicated across the nodes of a cluster. Requires RabbitMQ 3.8 or later.
  /// </summary>
  Quorum,
  /// <summary>
  /// A non-durable (transient) classic queue, as declared by earlier versions
  /// of CSLA. RabbitMQ 4.0 and later deny this queue type unless the broker sets
  /// <c>deprecated_features.permit.transient_nonexcl_queues = true</c>.
  /// </summary>
  Transient
}
