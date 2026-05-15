using DAL;
using Models;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using static Controllers.AccessControl;

namespace Controllers
{
    [UserAccess(Models.Access.View)]
    public class TeachersController : Controller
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
            ViewBag.PageTitle = "Enseignants";
            ViewBag.CurrentSession = NextSession.ShortCaption;
            return View();
        }

        // -------------------------------------------------------
        // GetTeachers — rafraîchissement AJAX de la liste
        // -------------------------------------------------------
        public ActionResult GetTeachers(bool forceRefresh = false)
        {
            try
            {
                if (DB.Teachers.HasChanged || DB.Allocations.HasChanged || forceRefresh)
                {
                    InitSessionVariables();
                    string searchString = ((string)Session["SearchString"]).ToLower();

                    IEnumerable<Teacher> result = DB.Teachers.ToList()
                        .OrderBy(t => t.LastName);

                    if (!string.IsNullOrEmpty(searchString))
                        result = result.Where(t =>
                            t.LastName.ToLower().Contains(searchString) ||
                            t.FirstName.ToLower().Contains(searchString) ||
                            t.Code.ToLower().Contains(searchString));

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
            Session["CurrentTeacherId"] = id;
            Teacher teacher = DB.Teachers.Get(id);
            if (teacher != null)
            {
                ViewBag.PageTitle = "Prof - Details";
                Session["CurrentItemId"] = id;
                Session["DeleteConfirmMessage"] = "Effacer " + teacher.FullName + " et ses allocations?";
                ViewBag.CurrentSession = NextSession.ShortCaption;
                return View(teacher);
            }
            return RedirectToAction("Index");
        }

        // -------------------------------------------------------
        // GetTeacherDetails — rafraîchissement AJAX des détails
        // -------------------------------------------------------
        public ActionResult GetTeacherDetails(bool forceRefresh = false)
        {
            try
            {
                if (DB.Teachers.HasChanged || DB.Allocations.HasChanged || forceRefresh)
                {
                    int id = Session["CurrentTeacherId"] != null ? (int)Session["CurrentTeacherId"] : 0;
                    Teacher teacher = DB.Teachers.Get(id);
                    if (teacher != null)
                        return PartialView(teacher);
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
            ViewBag.PageTitle = "Prof - Ajout";
            ViewBag.CurrentSession = NextSession.ShortCaption;
            Teacher teacher = new Teacher { Code = Teacher.GenerateUniqueCode() };
            return View(teacher);
        }

        [UserAccess(Models.Access.Write)]
        [HttpPost]
        [ValidateAntiForgeryToken()]
        public ActionResult Create(Teacher teacher)
        {
            if (teacher.IsValid())
            {
                teacher.Code = Teacher.GenerateUniqueCode();
                DB.Teachers.Add(teacher);
                return RedirectToAction("Index");
            }
            ViewBag.CurrentSession = NextSession.ShortCaption;
            return View(teacher);
        }

        // -------------------------------------------------------
        // Edit
        // -------------------------------------------------------
        [UserAccess(Models.Access.Write)]
        public ActionResult Edit(int id)
        {
            Session["CurrentTeacherId"] = id;
            Teacher teacher = DB.Teachers.Get(id);
            if (teacher != null)
            {
                // Cours de la prochaine session non encore attribués à un autre enseignant
                var allocatedCourseIds = DB.Allocations.ToList()
                    .Where(a => a.Year == NextSession.Year && a.TeacherId != id)
                    .Select(a => a.CourseId)
                    .ToList();

                var availableCourses = DB.Courses.ToList()
                    .Where(c => NextSession.ValidSessions.Contains(c.Session)
                             && !allocatedCourseIds.Contains(c.Id))
                    .OrderBy(c => c.Session).ThenBy(c => c.Code)
                    .ToList();

                ViewBag.Allocations = teacher.NextSessionCoursesToSelectList;
                ViewBag.Courses = SelectListUtilities<Course>.Convert(availableCourses, "Caption");
                ViewBag.CurrentSession = NextSession.ShortCaption;
                ViewBag.PageTitle = "Prof - Modification";
                return View(teacher);
            }
            return Redirect(IllegalAccessUrl);
        }

        [UserAccess(Models.Access.Write)]
        [HttpPost]
        [ValidateAntiForgeryToken()]
        public ActionResult Edit(Teacher teacher, List<int> selectedCoursesId)
        {
            if (teacher.IsValid())
            {
                int id = Session["CurrentTeacherId"] != null ? (int)Session["CurrentTeacherId"] : 0;
                Teacher storedTeacher = DB.Teachers.Get(id);
                if (storedTeacher != null)
                {
                    teacher.Id = id;
                    teacher.Code = storedTeacher.Code;
                    DB.Teachers.Update(teacher);
                    teacher.UpdateAllocations(selectedCoursesId);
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
            Teacher teacher = DB.Teachers.Get(id);
            if (teacher != null)
            {
                teacher.DeleteAllAllocations();
                DB.Teachers.Delete(id);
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
        public JsonResult EmailAvailable(string email)
        {
            int id = Session["CurrentTeacherId"] != null ? (int)Session["CurrentTeacherId"] : 0;
            bool conflict = DB.Teachers.ToList().Any(t => t.Email == email && t.Id != id);
            return Json(conflict, JsonRequestBehavior.AllowGet);
        }
    }
}