// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Marimer LLC">
//   Copyright (c) Marimer LLC. All rights reserved. Website: http://www.lhotka.net/cslanet
// </copyright>
//  <summary>
//   The program.
// </summary>
// --------------------------------------------------------------------------------------------------------------------


using System;
using Csla;
using Csla.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AsyncLookupRule
{
  /// <summary>
  /// The program.
  /// </summary>
  public class Program
  {
    public static ApplicationContext ApplicationContext { get; set; }

    /// <summary>
    /// The main.
    /// </summary>
    /// <param name="args">
    /// The args.
    /// </param>
    static async Task Main(string[] args)
    {
      var services = new ServiceCollection();
      services.AddCsla();
      var provider = services.BuildServiceProvider();
      ApplicationContext = provider.GetRequiredService<ApplicationContext>();

      var root = await Root.NewEditableRootAsync();
      root.ValidationComplete += (o, e) =>
                                   {
                                     var obj = (Root) o;
                                     Console.WriteLine("Rules completed, Name=\"{0}\"", obj.Name);
                                   };
      Console.WriteLine("About to set CustomerId, Name=\"{0}\"", root.Name);
      root.CustomerId = 1134;
      Console.WriteLine();
      Console.WriteLine("Press <ENTER> to continue. (Wait while async rule runs)");
      Console.ReadLine();
    }
  }
}
