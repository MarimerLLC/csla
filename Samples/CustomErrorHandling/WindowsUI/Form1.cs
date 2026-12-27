using System;
using System.Windows.Forms;
using BusinessLibrary;
using Csla;

namespace WindowsUI
{
  public partial class Form1 : Form
  {
    public Form1()
    {
      InitializeComponent();
    }

    private async void Form1_Load(object sender, EventArgs e)
    {
      var portal = App.ApplicationContext.GetRequiredService<IDataPortal<Order>>();
      try
      {
        var result = await portal.CreateAsync();
        this.cslaActionExtender1.ResetActionBehaviors(result);
      }
      catch (DataPortalException ex)
      {
        MessageBox.Show(ex.Message, "Initial data load failure");
      }
      catch (Exception ex)
      {
        MessageBox.Show(ex.Message, "Initial data load failure");
      }
    }

    private void button1_Click(object sender, EventArgs e)
    {
      var portal = App.ApplicationContext.GetRequiredService<IDataPortal<Order>>();
      try
      {
        // Delete method will always throw a non-serializable exception
        portal.Delete(101);
      }
      catch (DataPortalException ex)
      {
        ShowServerError(ex);
      }
      catch (Exception ex)
      {
        MessageBox.Show(ex.ToString(), "Client error:" + ex.Message);
      }
    }

    private void button2_Click(object sender, EventArgs e)
    {
      var portal = App.ApplicationContext.GetRequiredService<IDataPortal<Order>>();
      try
      {
        // Delete method will always throw a non-serializable exception
        portal.Delete(202);
      }
      catch (DataPortalException ex)
      {
        ShowServerError(ex);
      }
      catch (Exception ex)
      {
        MessageBox.Show(ex.ToString(), "Client error:" + ex.Message);
      }
    }

    private void button3_Click(object sender, EventArgs e)
    {
      var portal = App.ApplicationContext.GetRequiredService<IDataPortal<Order>>();
      try
      {
        var order = portal.Fetch(1);
      }
      catch (DataPortalException ex)
      {
        MessageBox.Show(ex.ToString(), "Server error:" + ex.Message);
      }
      catch (Exception ex)
      {
        MessageBox.Show(ex.ToString(), "Client error:" + ex.Message);
      }
    }

    private static void ShowServerError(DataPortalException ex)
    {
      // Over a remote data portal the server exception isn't sent to the
      // client, so BusinessException is null. The proxy's DataPortalException
      // (an inner exception of the one DataPortal<T> throws) carries the
      // server-side error details in ErrorInfo instead.
      var errorInfo = FindErrorInfo(ex)?.BusinessErrorInfo;
      if (errorInfo != null)
        MessageBox.Show(errorInfo.Message, "Server error:" + errorInfo.ExceptionTypeName);
      else if (ex.BusinessException != null)
        MessageBox.Show(ex.BusinessException.ToString(), "Server error:" + ex.BusinessException.Message);
      else
        MessageBox.Show(ex.ToString(), "Server error:" + ex.Message);
    }

    private static DataPortalException FindErrorInfo(Exception ex)
    {
      for (var current = ex; current != null; current = current.InnerException)
      {
        if (current is DataPortalException dpe && dpe.ErrorInfo != null)
          return dpe;
      }
      return null;
    }
  }
}
