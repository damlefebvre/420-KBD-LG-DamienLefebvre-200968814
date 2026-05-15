using DAL;
using Models;
using System;
using System.Linq;
using System.Web.Mvc;
using Wikimedia;
using static Controllers.AccessControl;

namespace Controllers
{
    public class AccountsController : Controller
    {
        public JsonResult EmailExist(string Email)
        {
            return Json(DB.Users.ToList().Where(u => u.Email == Email).Any(), JsonRequestBehavior.AllowGet);
        }

        public JsonResult EmailAvailable(string Email)
        {
            int currentId = Models.User.ConnectedUser != null ? Models.User.ConnectedUser.Id : 0;
            User foundUser = DB.Users.ToList().Where(u => u.Email == Email && u.Id != currentId).FirstOrDefault();
            return Json(foundUser != null, JsonRequestBehavior.AllowGet);
        }

        public ActionResult ExpiredSession()
        {
            return Redirect("/Accounts/Login?message=Session expirée, veuillez vous reconnecter.&success=false");
        }

        public ActionResult Logout()
        {
            if (Models.User.ConnectedUser != null)
            {
                DB.Logins.UpdateLogoutByUserId(Models.User.ConnectedUser.Id);
                Models.User.ConnectedUser.Online = false;
                Models.User.ConnectedUser = null;
            }
            return Redirect("/Accounts/Login");
        }

        public ActionResult Login(string message = "", bool success = true)
        {
            if (Models.User.ConnectedUser != null)
            {
                DB.Logins.UpdateLogoutByUserId(Models.User.ConnectedUser.Id);
                Models.User.ConnectedUser.Online = false;
                Models.User.ConnectedUser = null;
            }

            Session["LoginSuccess"] = success;
            Session["LoginMessage"] = message;
            if (Session["CurrentLoginEmail"] == null) Session["CurrentLoginEmail"] = "";

            LoginCredential credential = new LoginCredential
            {
                Email = (string)Session["CurrentLoginEmail"]
            };

            return View(credential);
        }

        [HttpPost]
        [ValidateAntiForgeryToken()]
        public ActionResult Login(LoginCredential credential)
        {
            DateTime serverDate = DateTime.Now;
            int serverTimeZoneOffset = serverDate.Hour - serverDate.ToUniversalTime().Hour;
            Session["TimeZoneOffset"] = -(credential.TimeZoneOffset + serverTimeZoneOffset);

            credential.Email = credential.Email.Trim();
            credential.Password = credential.Password.Trim();
            Session["CurrentLoginEmail"] = credential.Email;

            User loginUser = DB.Users.GetUser(credential);

            if (loginUser == null)
            {
                Session["LoginSuccess"] = false;
                Session["LoginMessage"] = "Courriel ou mot de passe incorrect";
                return View(credential);
            }

            if (loginUser.Online)
                return Redirect("/Accounts/Login?message=Il y a déjà une session ouverte avec cet usager!&success=false");

            if (loginUser.Blocked)
                return Redirect("/Accounts/Login?message=Votre compte a été bloqué!&success=false");

            if (!loginUser.Verified)
                return Redirect("/Accounts/Login?message=Votre compte n'a pas été vérifié!&success=false");

            Models.User.ConnectedUser = loginUser;
            loginUser.Online = true;
            DB.Logins.Add(Models.User.ConnectedUser.Id);

            return Redirect(RouteConfig.DefaultAction());
        }

        // -------------------------------------------------------
        // Profil
        // -------------------------------------------------------

        [UserAccess(Access.View)]
        public ActionResult EditProfil()
        {
            User connectedUser = Models.User.ConnectedUser;
            if (connectedUser != null)
            {
                Session["CurrentEditingUserPassword"] = DateTime.Now.Ticks.ToString();
                return View(connectedUser);
            }
            return Redirect(RouteConfig.DefaultAction());
        }

        [UserAccess(Access.View)]
        [HttpPost]
        [ValidateAntiForgeryToken()]
        public ActionResult EditProfil(User user, string NotifyCB = "off")
        {
            User connectedUser = Models.User.ConnectedUser;
            user.Id = connectedUser.Id;
            user.Blocked = connectedUser.Blocked;
            user.Access = connectedUser.Access;
            user.Verified = connectedUser.Verified;
            user.Notify = NotifyCB == "on";

            // Vérifier si le mot de passe a changé
            if (user.Password == (string)Session["CurrentEditingUserPassword"])
                user.Password = connectedUser.Password;

            if (DB.Users.Update(user))
                Models.User.ConnectedUser = DB.Users.Get(user.Id);

            return Redirect(RouteConfig.DefaultAction());
        }

        // -------------------------------------------------------
        // Gestion des usagers (admin)
        // -------------------------------------------------------

        [UserAccess(Access.Admin)]
        public ActionResult ManageUsers()
        {
            return View();
        }

        [UserAccess(Access.Write)]
        public ActionResult GetUsers(bool forceRefresh = false)
        {
            if (DB.Users.HasChanged || DB.Logins.HasChanged || forceRefresh)
            {
                return PartialView(DB.Users.ToList()
                    .Where(u => u.Id != Models.User.ConnectedUser.Id)
                    .OrderBy(u => u.Name)
                    .ToList());
            }
            return null;
        }

        [UserAccess(Access.Admin)]
        public ActionResult SetUserAccess(int userid, int access)
        {
            if (userid != 1)
            {
                User user = DB.Users.Get(userid);
                if (user != null)
                {
                    user.Access = (Access)access;
                    DB.Users.Update(user);
                }
            }
            return null;
        }

        [UserAccess(Access.Admin)]
        public ActionResult ToggleBlockUser(int id)
        {
            if (id != 1)
            {
                User user = DB.Users.Get(id);
                if (user != null)
                {
                    user.Blocked = !user.Blocked;
                    user.Online = false;
                    DB.Users.Update(user);
                }
            }
            return null;
        }

        [UserAccess(Access.Admin)]
        public ActionResult ForceVerifyUser(int id)
        {
            if (id != 1)
            {
                User user = DB.Users.Get(id);
                if (user != null)
                {
                    user.Verified = true;
                    DB.Users.Update(user);
                }
            }
            return null;
        }

        [UserAccess(Access.Admin)]
        public ActionResult DeleteUser(int id)
        {
            if (id != 1)
            {
                User user = DB.Users.Get(id);
                if (user != null)
                    DB.Users.Delete(id);
            }
            return null;
        }

        // -------------------------------------------------------
        // Journal de connexions
        // -------------------------------------------------------

        [UserAccess(Access.Admin)]
        public ActionResult LoginsJournal()
        {
            return View();
        }

        [UserAccess(Access.Admin)]
        public ActionResult GetLoginsList(bool forceRefresh = false)
        {
            if (DB.Logins.HasChanged || forceRefresh)
            {
                ViewBag.LoggedUsersId = DB.Users.ToList()
                    .Where(u => u.Online)
                    .Select(u => u.Id)
                    .ToList();
                return PartialView(DB.Logins.ToList()
                    .OrderByDescending(l => l.LoginDate)
                    .ToList());
            }
            return null;
        }
    }
}