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

    private class TypedSenderTarget
    {
      public ExecuteEventArgs Args { get; private set; }

      public void Go(FrameworkElement sender, ExecuteEventArgs e) => Args = e;

      public void Go() => throw new InvalidOperationException("Wrong overload");
    }

    private class EventArgsOverloadTarget
    {
      public string Called { get; private set; }

      public void Go(object sender, EventArgs e) => Called = nameof(EventArgs);

      public void Go(object sender, ExecuteEventArgs e) => Called = nameof(ExecuteEventArgs);
    }

    private class GenericOverloadTarget
    {
      public int Calls { get; private set; }

      public void Go<T>() => throw new InvalidOperationException("Wrong overload");

      public void Go() => Calls++;
    }

    private class ThrowingTarget
    {
      public bool Thrown { get; private set; }

      public void Go() => throw new InvalidOperationException("Sync failure");

      public async Task GoAsync()
      {
        await Task.Yield();
        Thrown = true;
        throw new InvalidOperationException("Async failure");
      }
    }

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    private static Button WithTrigger(object target, string methodName)
    {
      var button = new Button();
      _ = new TriggerAction { DataContext = target, MethodName = methodName, TargetControl = button };
      return button;
    }

    private static Button WithInvokeMethod(object target, string methodName)
    {
      var button = new Button();
      InvokeMethod.SetTarget(button, target);
      InvokeMethod.SetMethodName(button, methodName);
      InvokeMethod.SetTriggerEvent(button, "Click");
      return button;
    }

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

    [TestMethod]
    public void InvokeMethod_OverloadedWithoutExecuteArgs_FallsBackToParameterless()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var target = new ParameterlessTarget();

        Click(WithInvokeMethod(target, "Go"));

        Assert.AreEqual(1, target.Calls);
      });
    }

    [TestMethod]
    public void InvokeMethod_NoSupportedOverload_ThrowsNotSupported()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var button = WithInvokeMethod(new UnsupportedTarget(), "Go");

        Assert.ThrowsExactly<NotSupportedException>(() => Click(button));
      });
    }

    [TestMethod]
    public void InvokeMethod_UnknownMethod_ThrowsMissingMethod()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var button = WithInvokeMethod(new ParameterlessTarget(), "DoesNotExist");

        Assert.ThrowsExactly<MissingMethodException>(() => Click(button));
      });
    }

    [TestMethod]
    public void TypedSenderOverload_IsPreferredOverParameterless()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var trigger = new TypedSenderTarget();
        var invoke = new TypedSenderTarget();

        Click(WithTrigger(trigger, "Go"));
        Click(WithInvokeMethod(invoke, "Go"));

        Assert.IsNotNull(trigger.Args);
        Assert.IsNotNull(invoke.Args);
      });
    }

    [TestMethod]
    public void ExactExecuteEventArgsOverload_IsPreferredOverEventArgs()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var target = new EventArgsOverloadTarget();

        Click(WithTrigger(target, "Go"));

        Assert.AreEqual(nameof(ExecuteEventArgs), target.Called);
      });
    }

    [TestMethod]
    public void GenericOverload_IsIgnored()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var target = new GenericOverloadTarget();

        Click(WithTrigger(target, "Go"));

        Assert.AreEqual(1, target.Calls);
      });
    }

    [TestMethod]
    public void SyncFailure_IsNotWrappedInTargetInvocationException()
    {
      DispatcherContext.Run(async () =>
      {
        await Task.Yield();
        var button = WithTrigger(new ThrowingTarget(), "Go");

        Assert.ThrowsExactly<InvalidOperationException>(() => Click(button));
      });
    }

    [TestMethod]
    public void AsyncFailure_IsRaisedOnDispatcher()
    {
      Assert.ThrowsExactly<InvalidOperationException>(() => DispatcherContext.Run(async () =>
      {
        var target = new ThrowingTarget();
        Exception raised = null;
        System.Windows.Threading.Dispatcher.CurrentDispatcher.UnhandledException += (_, e) => raised = e.Exception;

        Click(WithTrigger(target, "GoAsync"));
        await DispatcherContext.WaitUntilAsync(() => raised != null);

        Assert.IsTrue(target.Thrown);
      }));
    }
  }
}
