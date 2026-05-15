using DAL;
using Models;
using System.Web;

namespace EmailHandling
{
    public static class AccountsEmailing
    {
        const string ApplicationName = "Registre 420";

        public static string GetServerDomaine()
        {
            return HttpContext.Current.Request.Url.GetLeftPart(System.UriPartial.Authority);
        }

        // Notifier un usager d'un changement de statut (accès, blocage, etc.)
        public static void SendEmailUserStatusChanged(string message, User user)
        {
            string Subject = ApplicationName + " - Message du webmestre...";

            string Body = "Bonjour " + user.Name + @",<br/><br/>";
            Body += message;
            Body += @"<br/><br/>Ce courriel a été généré automatiquement, veuillez ne pas y répondre.";
            Body += @"<br/><br/>Si vous éprouvez des difficultés, veuillez le signaler à <a href='mailto:"
                 + SMTP.OwnerEmail + "'>" + SMTP.OwnerName + "</a>";

            SMTP.SendEmail(user.Name, user.Email, Subject, Body);
        }
    }
}