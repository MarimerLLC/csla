//-----------------------------------------------------------------------
// <copyright file="PageModelTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Tests for the Razor Pages PageModel</summary>
//-----------------------------------------------------------------------

using AwesomeAssertions;
using Csla.AspNetCore.RazorPages;
using Csla.Configuration;
using Csla.Rules;
using Csla.Rules.CommonRules;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.AspNetCore.Test.RazorPages;

[TestClass]
public class PageModelTests
{
  private ServiceProvider _provider;
  private ApplicationContext _applicationContext;

  [TestInitialize]
  public void Setup()
  {
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddCsla();
    _provider = services.BuildServiceProvider();
    _applicationContext = _provider.GetRequiredService<ApplicationContext>();
  }

  [TestCleanup]
  public void Cleanup() => _provider?.Dispose();

  [TestMethod]
  public async Task SaveAsync_PropertyRuleWithoutModelStateEntry_IsKeyedToTheItemProperty()
  {
    var page = new TestPageModel(_applicationContext) { Item = CreateItem() };

    var saved = await page.SaveAsync();

    saved.Should().BeFalse();
    page.ModelState.Should().ContainKey("Item.Name");
    page.ModelState["Item.Name"].Errors.Should().ContainSingle(e => e.ErrorMessage == PageModelTarget.NameRequiredMessage);
    page.ModelState.Should().NotContainKey(string.Empty);
  }

  [TestMethod]
  public async Task SaveAsync_PropertyRuleWithModelStateEntry_UsesTheExistingKey()
  {
    var page = new TestPageModel(_applicationContext) { Item = CreateItem() };
    page.ModelState.SetModelValue("Input.Name", null, null);

    await page.SaveAsync();

    page.ModelState["Input.Name"].Errors.Should().ContainSingle(e => e.ErrorMessage == PageModelTarget.NameRequiredMessage);
    page.ModelState.Should().NotContainKey("Item.Name");
  }

  [TestMethod]
  public async Task SaveAsync_ObjectRule_IsAModelLevelError()
  {
    var item = CreateItem();
    item.Name = "name";
    item.Fail = true;
    ((Core.ICheckRules)item).CheckRules();
    var page = new TestPageModel(_applicationContext) { Item = item };

    await page.SaveAsync();

    page.ModelState[string.Empty].Errors.Should().ContainSingle(e => e.ErrorMessage == PageModelTarget.ObjectRuleMessage);
  }

  private PageModelTarget CreateItem() =>
    _provider.GetRequiredService<IDataPortal<PageModelTarget>>().Create();

  private sealed class TestPageModel : PageModel<PageModelTarget>
  {
    public TestPageModel(ApplicationContext applicationContext)
      : base(applicationContext)
    { }
  }
}

[Serializable]
public class PageModelTarget : BusinessBase<PageModelTarget>
{
  public const string NameRequiredMessage = "Name is required";
  public const string ObjectRuleMessage = "Object is not valid";

  public static readonly PropertyInfo<string> NameProperty = RegisterProperty<string>(nameof(Name));
  public string Name
  {
    get => GetProperty(NameProperty);
    set => SetProperty(NameProperty, value);
  }

  public static readonly PropertyInfo<bool> FailProperty = RegisterProperty<bool>(nameof(Fail));
  public bool Fail
  {
    get => GetProperty(FailProperty);
    set => SetProperty(FailProperty, value);
  }

  protected override void AddBusinessRules()
  {
    base.AddBusinessRules();
    BusinessRules.AddRule(new Required(NameProperty, () => NameRequiredMessage));
    BusinessRules.AddRule(new FailRule { Priority = 1 });
  }

  [Create]
  private void Create() => BusinessRules.CheckRules();

  private sealed class FailRule : BusinessRule
  {
    public FailRule()
    {
      InputProperties.Add(FailProperty);
    }

    protected override void Execute(IRuleContext context)
    {
      if ((bool)context.InputPropertyValues[FailProperty])
        context.AddErrorResult(ObjectRuleMessage);
    }
  }
}
