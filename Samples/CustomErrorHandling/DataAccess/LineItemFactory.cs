using System.Threading.Tasks;
using Csla;
using Csla.Server;
using BusinessLibrary;

namespace DataAccess
{
  public class LineItemFactory : ObjectFactory
  {
    public LineItemFactory(ApplicationContext applicationContext)
      : base(applicationContext) { }

    public async Task<LineItem> Create()
    {
      var obj = ApplicationContext.CreateInstanceDI<LineItem>();
      MarkAsChild(obj);
      MarkNew(obj);
      await CheckRulesAsync(obj);
      return obj;
    }
  }
}
