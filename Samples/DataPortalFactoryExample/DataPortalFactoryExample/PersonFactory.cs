using Csla;

namespace DataPortalFactoryExample
{
  public class PersonFactory : Csla.Server.ObjectFactory
  {
    public PersonFactory(ApplicationContext applicationContext)
      : base(applicationContext) { }

    public async Task<PersonEdit> Create()
    {
      var result = ApplicationContext.CreateInstanceDI<PersonEdit>();
      LoadProperty(result, PersonEdit.NameProperty, "Xiaoping");
      await CheckRulesAsync(result);
      MarkNew(result);
      return result;
    }

    public async Task<PersonEdit> Fetch()
    {
      var result = ApplicationContext.CreateInstanceDI<PersonEdit>();
      LoadProperty(result, PersonEdit.NameProperty, "Xiaoping");
      await CheckRulesAsync(result);
      MarkOld(result);
      return result;
    }
  }
}
