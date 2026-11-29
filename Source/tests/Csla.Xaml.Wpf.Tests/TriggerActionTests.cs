//-----------------------------------------------------------------------
// <copyright file="TriggerActionTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Tests for TriggerAction and InvokeMethod target method resolution</summary>
//-----------------------------------------------------------------------

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Csla.Configuration;
using Csla.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Xaml.Wpf.Tests
{
  [TestClass]
  public class TriggerActionTests
  {
    private static CslaTestHost _testHost;

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
      _testHost = CslaTestHost.Create(o => o.ConfigureCsla(c => c.AddXaml()));
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
      _testHost?.Dispose();
    }

    // overriding doesn't add an overload: SaveAsync(), SaveAsync(CancellationToken)
    // and SaveAsync(object, ExecuteEventArgs) are all still public on this type
    private class RecordingViewModel : ViewModel<SavableRoot>
    {
      public object Sender { get; private set; }
      public ExecuteEventArgs Args { get; private set; }

      public override Task SaveAsync(object sender, ExecuteEventArgs e)
      {
        Sender = sender;
        Args = e;
        return Task.CompletedTask;
      }
    }

    private class ParameterlessTarget
    {
      public int Calls { get; private set; }

      public void Go() => Calls++;

      public void Go(int value) => throw new InvalidOperationException("Wrong overload");
    }

    private class UnsupportedTarget
    {
      public void Go(int value) { }

      public void Go(string value) { }
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    [TestMethod]
    public void SaveAsync_OnViewModel_InvokesExecuteEventArgsOverload()
    {
      DispatcherContext.Run(async () =>
      {
        var vm = new RecordingViewModel { Model = await _testHost.GetDataPortal<SavableRoot>().CreateAsync() };
        var button = new Button();
        var trigger = new TriggerAction
        {
          DataContext = vm,
          MethodName = "SaveAsync",
          MethodParameter = "param",
          TargetControl = button
        };

        Click(button);

        Assert.AreSame(trigger, vm.Sender);
        Assert.IsNotNull(vm.Args);
        Assert.AreSame(button, vm.Args.TriggerSource);
        Assert.AreEqual("param", vm.Args.MethodParameter);
      });
    }

    [TestMethod]
    public void SaveAsync_OnPlainViewModel_Saves()
    {
      DispatcherContext.Run(async () =>
      {
        var model = await _testHost.GetDataPortal<SavableRoot>().CreateAsync();
        var vm = new ViewModel<SavableRoot> { Model = model };
        model.Name = "Valid";
        var button = new Button();
        _ = new TriggerAction { DataContext = vm, MethodName = "SaveAsync", TargetControl = button };

        Click(button);
        await DispatcherContext.WaitUntilAsync(() => !vm.IsBusy && !vm.Model.IsDirty);

        Assert.IsNull(vm.Exception);
      });
    }

    [TestMethod]
    public void OverloadedWithoutExecuteArgs_FallsBackToParameterless()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var target = new ParameterlessTarget();
        var button = new Button();
        _ = new TriggerAction { DataContext = target, MethodName = "Go", TargetControl = button };

        Click(button);

        Assert.AreEqual(1, target.Calls);
      });
    }

    [TestMethod]
    public void NoSupportedOverload_ThrowsNotSupported()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var button = new Button();
        _ = new TriggerAction { DataContext = new UnsupportedTarget(), MethodName = "Go", TargetControl = button };

        Assert.ThrowsExactly<NotSupportedException>(() => Click(button));
      });
    }

    [TestMethod]
    public void UnknownMethod_ThrowsMissingMethod()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var button = new Button();
        _ = new TriggerAction { DataContext = new ParameterlessTarget(), MethodName = "DoesNotExist", TargetControl = button };

        Assert.ThrowsExactly<MissingMethodException>(() => Click(button));
      });
    }

    [TestMethod]
    public void InvokeMethod_SaveAsync_OnViewModel_InvokesExecuteEventArgsOverload()
    {
      DispatcherContext.Run(async () =>
      {
        var vm = new RecordingViewModel { Model = await _testHost.GetDataPortal<SavableRoot>().CreateAsync() };
        var button = new Button();
        InvokeMethod.SetTarget(button, vm);
        InvokeMethod.SetMethodName(button, "SaveAsync");
        InvokeMethod.SetMethodParameter(button, "param");
        InvokeMethod.SetTriggerEvent(button, "Click");

        Click(button);

        Assert.IsInstanceOfType<InvokeMethod>(vm.Sender);
        Assert.IsNotNull(vm.Args);
        Assert.AreSame(button, vm.Args.TriggerSource);
        Assert.AreEqual("param", vm.Args.MethodParameter);
      });
    }
  }
}
