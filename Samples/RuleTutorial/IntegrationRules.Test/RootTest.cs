using System;
using System.Linq;
using AsyncLookupRule;
using Csla;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IntegrationRules.Test
{
  [TestClass()]
  public class RootTest : IntegrationRuleTest<Root>
  {
    public RootTest()
    {
      // the async rule's lookup command uses the app's static ApplicationContext
      AsyncLookupRule.Program.ApplicationContext = ApplicationContext;
    }

    [TestMethod()]
    public async Task TestSyncRule()
    {
      // using default constructor
      // run the rules and wait for sync and async rules to complete
      await CheckRulesAsync();
      Assert.IsTrue(BusinessObject.BrokenRulesCollection.Any(p => p.Property == Root.NameProperty.Name));
    }

    [TestMethod()]
    public void TestAsyncRule()
    {
      // for async rules that are only allowed to run when a property is changed
      RulesCompletedWaitHandle.Reset();
      BusinessObject.CustomerId = 10;
      // wait for sync and async rules to complete
      RulesCompletedWaitHandle.WaitOne(1000);
      Assert.IsFalse(BusinessObject.BrokenRulesCollection.Any(p => p.Property == Root.NameProperty.Name));
    }
  }
}
