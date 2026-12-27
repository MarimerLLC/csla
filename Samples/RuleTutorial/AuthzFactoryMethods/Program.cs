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

namespace AuthzFactoryMethods
{
  /// <summary>
  /// The program.
  /// </summary>
  class Program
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

      Console.WriteLine("AuthzFactoryMethods");
      Console.WriteLine("Root DataPortal will automatically check for authorization.");
      Console.WriteLine("Child dataportal does not check authorization.");
      try
      {
        await Root.NewEditableRootAsync();
      }
      catch (Exception ex)
      {
        Console.WriteLine("Root.NewEditableObject: \"{0}\"", ex.Message);
      }

      try
      {
        Root.GetEditableRoot(1);
      }
      catch (Exception ex)
      {
        Console.WriteLine("Root.GetEditableRoot(): \"{0}\"", ex.Message);
      }

      try
      {
        Root.DeleteEditableRoot(1);
      }
      catch (Exception ex)
      {
        Console.WriteLine("Root.DeleteEditableRoot: \"{0}\"", ex.Message);
      }
      
      try
      {
        var root = await Root2.NewEditableRootAsync();
        root = root.Save(true);
      }
      catch (Exception ex)
      {
        Console.WriteLine("Root2.Save(): \"{0}\"", ex.Message);
      }
 

      Console.WriteLine("Press <enter> to continue.");
      Console.ReadLine();
    }
  }
}
