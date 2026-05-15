using DAL;
using System;
using System.Web.Mvc;
using static Controllers.AccessControl;

namespace Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index()
        {
            return View();
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";
            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";
            return View();
        }

        [UserAccess(Models.Access.View)]
        public ActionResult GetData(bool forceRefresh = false)
        {
            return PartialView();
        }

        [UserAccess(Models.Access.View)]
        public ActionResult ProtectedView()
        {
            return View();
        }

        [UserAccess(Models.Access.View)]
        public ActionResult SetCurrentSession(int year, string session)
        {
            int month = session == "Automne" ? 3 : 10;
            NextSession.CurrentDate = new DateTime(year, month, 1);
            return null;
        }
    }
}