using DAL;
using Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using static Controllers.AccessControl;

namespace Controllers
{
    [UserAccess(Models.Access.View)]
    public class StudentsController : Controller
    {
        const string IllegalAccessUrl = "/Accounts/Login?message=Tentative d'accès illégal!&success=false";

        private void InitSessionVariables()
        {
            if (Session["Search"] == null) Session["Search"] = false;
            if (Session["SearchString"] == null) Session["SearchString"] = "";
            if (Session["SelectedYear"] == null) Session["SelectedYear"] = 0;
            if (Session["StudentsYearsList"] == null)
                Session["StudentsYearsList"] = DB.Students.ToList()
                    .Select(s => s.Year).Distinct().OrderByDescending(y => y).ToList();
        }

        // -------------------------------------------------------
        // Index — vue principale
        // -------------------------------------------------------
        public ActionResult Index()
        {
            InitSessionVariables();
            ViewBag.PageTitle = "Étudiants";
            ViewBag.CurrentSession = NextSession.ShortCaption;
            return View();
        }

        // -------------------------------------------------------
        // GetStudents — rafraîchissement AJAX de la liste
        // -------------------------------------------------------
        public ActionResult GetStudents(bool forceRefresh = false)
        {
            try
            {
                if (DB.Students.HasChanged || DB.Registrations.HasChanged || forceRefresh)
                {
                    InitSessionVariables();
                    string searchString = ((string)Session["SearchString"]).ToLower();
                    int selectedYear = (int)Session["SelectedYear"];

                    IEnumerable<Student> result = DB.Students.ToList()
                        .OrderBy(s => s.LastName);

                    if (!string.IsNullOrEmpty(searchString))
                        result = result.Where(s =>
                            s.LastName.ToLower().Contains(searchString) ||
                            s.FirstName.ToLower().Contains(searchString) ||
                            s.Code.ToLower().Contains(searchString));

                    if (selectedYear != 0)
                        result = result.Where(s => s.Year == selectedYear);

                    // Mettre à jour la liste des années
                    Session["StudentsYearsList"] = DB.Students.ToList()
                        .Select(s => s.Year).Distinct().OrderByDescending(y => y).ToList();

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
            Session["CurrentStudentId"] = id;
            Student student = DB.Students.Get(id);
            if (student != null)
            {
                ViewBag.PageTitle = "Etudiant - Details";
                Session["CurrentItemId"] = id;
                Session["DeleteConfirmMessage"] = "Effacer " + student.FullName + " et ses inscriptions?";
                ViewBag.CurrentSession = NextSession.ShortCaption;
                return View(student);
            }
            return RedirectToAction("Index");
        }

        // -------------------------------------------------------
        // GetStudentDetails — rafraîchissement AJAX des détails
        // -------------------------------------------------------
        public ActionResult GetStudentDetails(bool forceRefresh = false)
        {
            try
            {
                if (DB.Students.HasChanged || DB.Registrations.HasChanged || forceRefresh)
                {
                    int id = Session["CurrentStudentId"] != null ? (int)Session["CurrentStudentId"] : 0;
                    Student student = DB.Students.Get(id);
                    if (student != null)
                        return PartialView(student);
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
            ViewBag.PageTitle = "Étudiant - Ajout";
            ViewBag.CurrentSession = NextSession.ShortCaption;
            Student student = new Student { Code = Student.GenerateUniqueCode() };
            return View(student);
        }

        [UserAccess(Models.Access.Write)]
        [HttpPost]
        [ValidateAntiForgeryToken()]
        public ActionResult Create(Student student)
        {
            if (student.IsValid())
            {
                student.Code = Student.GenerateUniqueCode();
                DB.Students.Add(student);
                return RedirectToAction("Index");
            }
            ViewBag.CurrentSession = NextSession.ShortCaption;
            return View(student);
        }

        // -------------------------------------------------------
        // Edit
        // -------------------------------------------------------
        [UserAccess(Models.Access.Write)]
        public ActionResult Edit(int id)
        {
            Session["CurrentStudentId"] = id;
            Student student = DB.Students.Get(id);
            if (student != null)
            {
                ViewBag.PageTitle = "Étudiant - Modification";
                ViewBag.Registrations = student.NextSessionCoursesToSelectList;
                ViewBag.Courses = SelectListUtilities<Course>.Convert(
                    DB.Courses.ToList()
                        .Where(c => NextSession.ValidSessions.Contains(c.Session))
                        .OrderBy(c => c.Code).ToList(), "Caption");
                ViewBag.CurrentSession = NextSession.ShortCaption;
                return View(student);
            }
            return Redirect(IllegalAccessUrl);
        }

        [UserAccess(Models.Access.Write)]
        [HttpPost]
        [ValidateAntiForgeryToken()]
        public ActionResult Edit(Student student, List<int> selectedCoursesId)
        {
            if (student.IsValid())
            {
                int id = Session["CurrentStudentId"] != null ? (int)Session["CurrentStudentId"] : 0;
                Student storedStudent = DB.Students.Get(id);
                if (storedStudent != null)
                {
                    student.Id = id;
                    student.Code = storedStudent.Code;
                    DB.Students.Update(student);
                    student.UpdateRegistrations(selectedCoursesId);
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
            Student student = DB.Students.Get(id);
            if (student != null)
            {
                student.DeleteAllRegistrations();
                DB.Students.Delete(id);
                return RedirectToAction("Index");
            }
            return Redirect(IllegalAccessUrl);
        }

        // -------------------------------------------------------
        // Recherche / Filtres
        // -------------------------------------------------------
        public ActionResult ToggleSearch()
        {
            InitSessionVariables();
            Session["Search"] = !(bool)Session["Search"];
            if (!(bool)Session["Search"])
            {
                Session["SearchString"] = "";
                Session["SelectedYear"] = 0;
            }
            return RedirectToAction("Index");
        }

        public ActionResult SetSearch(string searchString)
        {
            Session["SearchString"] = searchString ?? "";
            return null;
        }

        public ActionResult SetSelectedYear(int year)
        {
            Session["SelectedYear"] = year;
            return null;
        }

        public ActionResult SetYear()
        {
            ViewBag.PageTitle = "Session courrante";
            ViewBag.Year = NextSession.Year;
            ViewBag.Session = NextSession.ValidSessions.Contains(1) ? "Automne" : "Hiver";
            return View();
        }

        [HttpPost]
        public ActionResult SetYear(int year, string session)
        {
            NextSession.CurrentDate = new DateTime(year, (session == "Automne" ? 8 : 1), 15);
            return RedirectToAction("Index");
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
            int id = Session["CurrentStudentId"] != null ? (int)Session["CurrentStudentId"] : 0;
            bool conflict = DB.Students.ToList().Any(s => s.Code == code && s.Id != id);
            return Json(conflict, JsonRequestBehavior.AllowGet);
        }

        public JsonResult EmailAvailable(string email)
        {
            int id = Session["CurrentStudentId"] != null ? (int)Session["CurrentStudentId"] : 0;
            bool conflict = DB.Students.ToList().Any(s => s.Email == email && s.Id != id);
            return Json(conflict, JsonRequestBehavior.AllowGet);
        }
    }
}