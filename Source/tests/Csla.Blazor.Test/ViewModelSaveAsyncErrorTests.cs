using Csla.Blazor.Test.Fakes;
using Csla.Core;
using Csla.Testing;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Blazor.Test
{
  [TestClass]
  public class ViewModelSaveAsyncErrorTests
  {
    private static CslaTestHost _testHost;

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
      _testHost = CslaTestHost.Create();
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
      _testHost?.Dispose();
    }

    [TestMethod]
    public async Task SavingFailure_ErrorEventIsInvoked()
    {
      // Arrange
      var person = GetValidFakePerson();
      var appCntxt = _testHost.ApplicationContext;
      var vm = new ViewModel<FakePerson>(appCntxt)
      {
        Model = person,
      };
      var error = 0;
      vm.Error += (o, e) =>
      {
        error++;
        Assert.IsNotNull(e.Error);
        // these fields should be populated when Error event is triggered
        Assert.IsNotNull(vm.Exception);
        Assert.IsNotNull(vm.ViewModelErrorText);
        Assert.AreSame(e.Error, vm.Exception);
        Assert.AreSame(o, vm);
      };
      person.FirstName = FakePerson.FirstNameFailOnInsertValue;

      // Act
      await vm.SaveAsync();

      // Assert
      Assert.AreEqual(1, error); // Error event should have been triggered only once
      Assert.IsNotNull(vm.Exception);
      Assert.IsNotNull(vm.ViewModelErrorText);
    }

    [TestMethod]
    public async Task SavingSuccess_ErrorEventIsNotInvoked()
    {
      // Arrange
      var person = GetValidFakePerson();
      var appCntxt = _testHost.ApplicationContext;
      var vm = new ViewModel<FakePerson>(appCntxt)
      {
        Model = person,
      };
      var error = false;
      vm.Error += (o, e) =>
      {
        error = true;
      };

      // Act
      await vm.SaveAsync();

      using (new AssertionScope())
      {
        error.Should().BeFalse(); // Error event shouldn't have been triggered
        vm.Exception.Should().BeNull();
        vm.ViewModelErrorText.Should().BeEmpty();
      }
    }


    [TestMethod]
    public async Task SavingWithCancellationToken_Success()
    {
      // Arrange
      var person = GetValidFakePerson();
      var appCntxt = _testHost.ApplicationContext;
      var vm = new ViewModel<FakePerson>(appCntxt)
      {
        Model = person,
      };
      var cancellationToken = new CancellationToken();

      // Act
      await vm.SaveAsync(cancellationToken);

      using (new AssertionScope())
      {
        vm.Exception.Should().BeNull();
        vm.ViewModelErrorText.Should().BeEmpty();
      }
    }

    [TestMethod]
    public async Task SavingWithCancelledCancellationToken_ErrorEventIsInvoked()
    {

      // Arrange
      var person = new FakeBusy();
      person.IsBusy = true;
      person.IsSavable = false;

      var appCntxt = _testHost.ApplicationContext;
      var vm = new ViewModel<FakeBusy>(appCntxt)
      {
        Model = person,
      };

      var cancellationTokenSource = new CancellationTokenSource();
      cancellationTokenSource.Cancel();
      // Act
      await vm.SaveAsync(cancellationTokenSource.Token);

      // Assert
      Assert.IsNotNull(vm.Exception);
      Assert.IsNotNull(vm.ViewModelErrorText);
    }


    private class FakeBusy : Core.ITrackStatus
    {
      public bool IsValid { get; set; }

      public bool IsSelfValid { get; set; }

      public bool IsDirty { get; set; }

      public bool IsSelfDirty { get; set; }

      public bool IsDeleted { get; set; }

      public bool IsNew { get; set; }

      public bool IsSavable { get; set; }

      public bool IsChild { get; set; }

      private bool _IsBusy;
      public bool IsBusy
      {
        get
        {
          UnhandledAsyncException?.Invoke(this, new Core.ErrorEventArgs(this, new Exception()));
          return _IsBusy;
        }
        set
        {
          _IsBusy = value;
          BusyChanged?.Invoke(value, new BusyChangedEventArgs(nameof(IsBusy), value));
        }
      }

      public bool IsSelfBusy { get; set; }

      public event BusyChangedEventHandler BusyChanged;
      public event EventHandler<Core.ErrorEventArgs> UnhandledAsyncException;
    }


    [TestMethod]
    public async Task SavingSuccess_BusyHelper()
    {
      // Arrange
      IDataPortal<Person> dataPortal;
      Person person;

      // Create an instance of a DataPortal that can be used for instantiating objects
      dataPortal = _testHost.GetDataPortal<Person>();
      person = dataPortal.Create();
      person.Name = "TestTest";

      var appCntxt = _testHost.ApplicationContext;
      var vm = new ViewModel<Person>(appCntxt)
      {
        Model = person,
        // Generous timeout: Person has a 2 second async rule, and a tight
        // timeout makes this test fail on slow CI agents
        BusyTimeout = TimeSpan.FromSeconds(30)
      };

      await vm.SaveAsync();
      Assert.IsNull(vm.Exception);
    }

    [TestMethod]
    public async Task SavingFailure_ErrorTimeOut()
    {
      // Arrange
      IDataPortal<Person> dataPortal;
      Person person;

      // Create an instance of a DataPortal that can be used for instantiating objects
      dataPortal = _testHost.GetDataPortal<Person>();
      person = dataPortal.Create();
      person.Name = "TestTest";

      var appCntxt = _testHost.ApplicationContext;
      var vm = new ViewModel<Person>(appCntxt)
      {
        Model = person,
        BusyTimeout = TimeSpan.FromSeconds(0)
      };

      await vm.SaveAsync();
      Assert.IsNotNull(vm.Exception);
      Assert.IsInstanceOfType<TimeoutException>(vm.Exception);
    }

    [TestMethod]
    public async Task InvalidSave_ModelFixed_ViewModelErrorTextIsCleared()
    {
      var person = GetValidFakePerson();
      person.LastName = string.Empty;
      var vm = new ViewModel<FakePerson>(_testHost.ApplicationContext)
      {
        Model = person,
      };
      await vm.SaveAsync();
      vm.ViewModelErrorText.Should().NotBeEmpty();

      var errorTextChanged = 0;
      vm.PropertyChanged += (_, e) =>
      {
        if (e.PropertyName == nameof(vm.ViewModelErrorText))
          errorTextChanged++;
      };
      string errorTextInModelPropertyChanged = null;
      vm.ModelPropertyChanged += (_, _) => errorTextInModelPropertyChanged ??= vm.ViewModelErrorText;

      person.LastName = "Smith";

      using (new AssertionScope())
      {
        vm.ViewModelErrorText.Should().BeEmpty();
        vm.Exception.Should().BeNull();
        errorTextChanged.Should().Be(1);
        errorTextInModelPropertyChanged.Should().BeEmpty();
      }
    }

    [TestMethod]
    public async Task InvalidSave_OneOfTwoErrorsFixed_ViewModelErrorTextShowsTheRemainingError()
    {
      var person = GetValidFakePerson();
      person.LastName = string.Empty;
      person.HomeTelephone = string.Empty;
      var vm = new ViewModel<FakePerson>(_testHost.ApplicationContext)
      {
        Model = person,
      };
      await vm.SaveAsync();
      var bothErrors = vm.ViewModelErrorText;

      person.LastName = "Smith";

      using (new AssertionScope())
      {
        vm.ViewModelErrorText.Should().NotBeEmpty();
        vm.ViewModelErrorText.Should().NotBe(bothErrors);
        vm.ViewModelErrorText.Should().Be(((System.ComponentModel.IDataErrorInfo)person).Error);
      }
    }

    [TestMethod]
    public async Task FailedSave_ModelChanged_ExceptionErrorTextIsKept()
    {
      var person = GetValidFakePerson();
      person.FirstName = FakePerson.FirstNameFailOnInsertValue;
      var vm = new ViewModel<FakePerson>(_testHost.ApplicationContext)
      {
        Model = person,
      };
      await vm.SaveAsync();
      var errorText = vm.ViewModelErrorText;
      errorText.Should().NotBeEmpty();

      vm.Model.LastName = "Jones";

      using (new AssertionScope())
      {
        vm.ViewModelErrorText.Should().Be(errorText);
        vm.Exception.Should().NotBeNull();
      }
    }

    #region Helper Methods

    FakePerson GetValidFakePerson()
    {
      IDataPortal<FakePerson> dataPortal;
      FakePerson person;

      // Create an instance of a DataPortal that can be used for instantiating objects
      dataPortal = _testHost.GetDataPortal<FakePerson>();
      person = dataPortal.Create();

      person.FirstName = "John";
      person.LastName = "Smith";
      person.HomeTelephone = "01234 567890";

      return person;
    }

    #endregion

  }

}
