using DAL;
using Models;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using static Controllers.AccessControl;

namespace Controllers
{
    [UserAccess(Models.Access.View)]
    public class CoursesController : Controller
    {
        const string IllegalAccessUrl = "/Accounts/Login?message=Tentative d'accès illégal!&success=false";

        private void InitSessionVariables()
        {
            if (Session["Search"] == null) Session["Search"] = false;
            if (Session["SearchString"] == null) Session["SearchString"] = "";
        }

        // -------------------------------------------------------
        // Index — vue principale
        // -------------------------------------------------------
        public ActionResult Index()
        {
            InitSessionVariables();
            ViewBag.PageTitle = "Cours";
            ViewBag.CurrentSession = NextSession.ShortCaption;
            return View();
        }

        // -------------------------------------------------------
        // GetCourses — rafraîchissement AJAX de la liste
        // -------------------------------------------------------
        public ActionResult GetCourses(bool forceRefresh = false)
        {
            try
            {
                if (DB.Courses.HasChanged || DB.Registrations.HasChanged || forceRefresh)
                {
                    InitSessionVariables();
                    string searchString = ((string)Session["SearchString"]).ToLower();

                    IEnumerable<Course> result = DB.Courses.ToList()
                        .OrderBy(c => c.Session).ThenBy(c => c.Code);

                    if (!string.IsNullOrEmpty(searchString))
                        result = result.Where(c =>
                            c.Title.ToLower().Contains(searchString) ||
                            c.Code.ToLower().Contains(searchString));

                    return PartialView(result.ToList());
                }
                return null;
            }
            catch (System.Exception ex)
            {
                return Content("Erreur interne : " + ex.Message, "text/html");
            }
        }

        // -------------------------------------------------------
        // Details
        // -------------------------------------------------------
        public ActionResult Details(int id)
        {
            Session["CurrentCourseId"] = id;
            Course course = DB.Courses.Get(id);
            if (course != null)
            {
                ViewBag.PageTitle = "Cours - Details";
                Session["CurrentItemId"] = id;
                Session["DeleteConfirmMessage"] = "Effacer " + course.FullTitle + " et ses inscriptions?";
                ViewBag.CurrentSession = NextSession.ShortCaption;
                return View(course);
            }
            return RedirectToAction("Index");
        }

        // -------------------------------------------------------
        // GetCourseDetails — rafraîchissement AJAX des détails
        // -------------------------------------------------------
        public ActionResult GetCourseDetails(bool forceRefresh = false)
        {
            try
            {
                if (DB.Courses.HasChanged || DB.Registrations.HasChanged || DB.Allocations.HasChanged || forceRefresh)
                {
                    int id = Session["CurrentCourseId"] != null ? (int)Session["CurrentCourseId"] : 0;
                    Course course = DB.Courses.Get(id);
                    if (course != null)
                        return PartialView(course);
                }
                return null;
            }
            catch (System.Exception ex)
            {
                return Content("Erreur interne : " + ex.Message, "text/html");
            }
        }

        // -------------------------------------------------------
        // Create
        // -------------------------------------------------------
        [UserAccess(Models.Access.Write)]
        public ActionResult Create()
        {
            ViewBag.PageTitle = "Cours - Ajout";
            ViewBag.CurrentSession = NextSession.ShortCaption;
            return View(new Course());
        }

        [UserAccess(Models.Access.Write)]
        [HttpPost]
        [ValidateAntiForgeryToken()]
        public ActionResult Create(Course course)
        {
            if (course.IsValid())
            {
                DB.Courses.Add(course);
                return RedirectToAction("Index");
            }
            ViewBag.CurrentSession = NextSession.ShortCaption;
            return View(course);
        }

        // -------------------------------------------------------
        // Edit
        // -------------------------------------------------------
        [UserAccess(Models.Access.Write)]
        public ActionResult Edit(int id)
        {
            Session["CurrentCourseId"] = id;
            Course course = DB.Courses.Get(id);
            if (course != null)
            {
                ViewBag.PageTitle = "Cours - Modification";
                ViewBag.Registrations = course.NextSessionStudentsToSelectList;
                ViewBag.Students = SelectListUtilities<Student>.Convert(
                    DB.Students.ToList().OrderBy(s => s.LastName).ToList(), "Caption");
                ViewBag.CurrentSession = NextSession.ShortCaption;
                return View(course);
            }
            return Redirect(IllegalAccessUrl);
        }

        [UserAccess(Models.Access.Write)]
        [HttpPost]
        [ValidateAntiForgeryToken()]
        public ActionResult Edit(Course course, List<int> selectedStudentsId)
        {
            if (course.IsValid())
            {
                int id = Session["CurrentCourseId"] != null ? (int)Session["CurrentCourseId"] : 0;
                Course storedCourse = DB.Courses.Get(id);
                if (storedCourse != null)
                {
                    course.Id = id;
                    DB.Courses.Update(course);
                    course.UpdateRegistrations(selectedStudentsId);
                    return RedirectToAction("Details/" + id);
                }
            }
            return Redirect(IllegalAccessUrl);
        }

        // -------------------------------------------------------
        // Delete
        // -------------------------------------------------------
        [UserAccess(Models.Access.Write)]
        public ActionResult Delete(int id)
        {
            Course course = DB.Courses.Get(id);
            if (course != null)
            {
                course.DeleteAllRegistrations();
                DB.Courses.Delete(id);
                return RedirectToAction("Index");
            }
            return Redirect(IllegalAccessUrl);
        }

        // -------------------------------------------------------
        // Recherche
        // -------------------------------------------------------
        public ActionResult ToggleSearch()
        {
            InitSessionVariables();
            Session["Search"] = !(bool)Session["Search"];
            if (!(bool)Session["Search"])
                Session["SearchString"] = "";
            return RedirectToAction("Index");
        }

        public ActionResult SetSearch(string searchString)
        {
            Session["SearchString"] = searchString ?? "";
            return null;
        }

        public ActionResult About()
        {
            ViewBag.PageTitle = "A propos";
            return View();
        }

        // -------------------------------------------------------
        // Validation AJAX
        // -------------------------------------------------------
        public JsonResult CodeAvailable(string code)
        {
            int id = Session["CurrentCourseId"] != null ? (int)Session["CurrentCourseId"] : 0;
            bool conflict = DB.Courses.ToList().Any(c => c.Code == code && c.Id != id);
            return Json(conflict, JsonRequestBehavior.AllowGet);
        }
    }
}