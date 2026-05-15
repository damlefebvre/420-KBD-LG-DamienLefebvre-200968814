using DAL;
using System;
using System.Linq;
using System.Web;

namespace Models
{
    public class LoginsRepository : Repository<Login>
    {
        public int Add(int userId)
        {
            try
            {
                Login login = new Login();
                login.LoginDate = login.LogoutDate = DateTime.Now;
                login.UserId = userId;
                login.IpAddress = HttpContext.Current.Request.UserHostAddress;
                login.Id = Add(login);
                return login.Id;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AddLogin failed : {ex.Message}");
                return 0;
            }
        }

        public bool UpdateLogout(int loginId)
        {
            try
            {
                Login login = Get(loginId);
                if (login != null)
                {
                    login.LogoutDate = DateTime.Now;
                    return Update(login);
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateLogout failed : {ex.Message}");
                return false;
            }
        }

        public bool UpdateLogoutByUserId(int userId)
        {
            try
            {
                Login login = ToList()
                    .Where(l => l.UserId == userId)
                    .OrderByDescending(l => l.LoginDate)
                    .FirstOrDefault();
                if (login != null)
                {
                    login.LogoutDate = DateTime.Now;
                    return Update(login);
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateLogoutByUserId failed : {ex.Message}");
                return false;
            }
        }
    }
}