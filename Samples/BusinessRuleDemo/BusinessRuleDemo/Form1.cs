using System.Runtime.Versioning;
using System.Windows.Forms;
using Csla;

namespace BusinessRuleDemo
{
  [SupportedOSPlatform("windows")]
  public partial class Form1 : Form
  {
    public Form1()
    {
      InitializeComponent();
    }

    protected override async void OnLoad(System.EventArgs e)
    {
      base.OnLoad(e);

      var root = await App.ApplicationContext.GetRequiredService<IDataPortal<Root>>().CreateAsync();
      statesNVLBindingSource.DataSource = App.ApplicationContext.GetRequiredService<IDataPortal<StatesNVL>>().Fetch();
      countryNVLBindingSource.DataSource = App.ApplicationContext.GetRequiredService<IDataPortal<CountryNVL>>().Fetch();
      rootBindingSource.DataSource = root;
    }

    private void rootBindingSource_CurrentItemChanged(object sender, System.EventArgs e)
    {
      readWriteAuthorization1.ResetControlAuthorization();
    }
  }
}
