using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Csla;
using BusinessLibrary;

namespace CslaMvcExample.Controllers
{
  public class PersonController : Csla.Web.Mvc.Controller
  {
    public PersonController(
      ApplicationContext applicationContext,
      IDataPortal<PersonList> personListPortal,
      IDataPortal<PersonEdit> personEditPortal,
      IDataPortal<PersonInfo> personInfoPortal)
      : base(applicationContext)
    {
      PersonListPortal = personListPortal;
      PersonEditPortal = personEditPortal;
      PersonInfoPortal = personInfoPortal;
    }

    private IDataPortal<PersonList> PersonListPortal;
    private IDataPortal<PersonEdit> PersonEditPortal;
    private IDataPortal<PersonInfo> PersonInfoPortal;

    // GET: Person
    public async Task<ActionResult> Index()
    {
      var list = await PersonListPortal.FetchAsync();
      return View(list);
    }

    // GET: Person/Details/5
    public async Task<ActionResult> Details(int id)
    {
      return await ViewOrNotFoundAsync(() => PersonInfoPortal.FetchAsync(id));
    }

    // GET: Person/Create
    public async Task<ActionResult> Create()
    {
      var obj = await PersonEditPortal.CreateAsync();
      return View(obj);
    }

    // POST: Person/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Create(PersonEdit person)
    {
      try
      {
        if (await SaveObjectAsync<PersonEdit>(person, false))
          return RedirectToAction(nameof(Index));
        else
          return View(person);
      }
      catch
      {
        return View(person);
      }
    }

    // GET: Person/Edit/5
    public async Task<ActionResult> Edit(int id)
    {
      return await ViewOrNotFoundAsync(() => PersonEditPortal.FetchAsync(id));
    }

    // POST: Person/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Edit(int id, PersonEdit person)
    {
      try
      {
        LoadProperty(person, PersonEdit.IdProperty, id);
        if (await SaveObjectAsync<PersonEdit>(person, true))
          return RedirectToAction(nameof(Index));
        else
          return View(person);
      }
      catch
      {
        return View(person);
      }
    }

    // GET: Person/Delete/5
    public async Task<ActionResult> Delete(int id)
    {
      return await ViewOrNotFoundAsync(() => PersonInfoPortal.FetchAsync(id));
    }

    // POST: Person/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName(nameof(Delete))]
    public async Task<ActionResult> DeleteConfirmed(int id)
    {
      // Don't take a PersonInfo parameter here. The delete form posts no
      // fields, and MVC can't create a read-only business object itself.
      try
      {
        await PersonEditPortal.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
      }
      catch (Exception ex)
      {
        ModelState.AddModelError(string.Empty, $"Delete failed: {ex.Message}");
      }

      // show the delete page again with the error; if the person
      // can't be loaded either (already deleted), go back to the list
      try
      {
        var obj = await PersonInfoPortal.FetchAsync(id);
        return View(obj);
      }
      catch
      {
        return RedirectToAction(nameof(Index));
      }
    }

    // the DAL throws KeyNotFoundException for an unknown id; show that
    // as a 404 instead of a server error
    private async Task<ActionResult> ViewOrNotFoundAsync<T>(Func<Task<T>> fetch)
    {
      try
      {
        return View(await fetch());
      }
      catch (DataPortalException ex) when (ex.BusinessException is KeyNotFoundException)
      {
        return NotFound();
      }
    }
  }
}