using DAL;
using Models;
using System;
using System.Globalization;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace Wikimedia
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            var culture = new CultureInfo("fr-CA");
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;

            // Nettoyage au démarrage — retirer les logins orphelins
            foreach (var login in DB.Logins.ToList().Copy())
            {
                if (login.User == null) DB.Logins.Delete(login.Id);
            }

            // Retirer les registrations orphelines
            foreach (var registration in DB.Registrations.ToList().Copy())
            {
                if (registration.Student == null || registration.Course == null)
                    DB.Registrations.Delete(registration.Id);
            }

            // Retirer les allocations orphelines
            foreach (var allocation in DB.Allocations.ToList().Copy())
            {
                if (allocation.Teacher == null || allocation.Course == null)
                    DB.Allocations.Delete(allocation.Id);
            }
        }

        protected void Session_Start()
        {
            // Initialisation de session
        }

        protected void Session_End()
        {
            var connectedUser = Models.User.ConnectedUser;
            if (connectedUser != null)
                connectedUser.Online = false;
        }

        protected void Application_End(object sender, EventArgs e)
        {
        }
    }
}