using Models;

namespace DAL
{
    public sealed class DB
    {
        #region singleton setup
        private static readonly DB instance = new DB();
        public static DB Instance { get { return instance; } }
        #endregion

        // -------------------------------------------------------
        // Repositories du projet 420
        // -------------------------------------------------------
        static public Repository<Student> Students { get; set; } = new Repository<Student>();
        static public Repository<Course> Courses { get; set; } = new Repository<Course>();
        static public Repository<Teacher> Teachers { get; set; } = new Repository<Teacher>();
        static public Repository<Registration> Registrations { get; set; } = new Repository<Registration>();
        static public Repository<Allocation> Allocations { get; set; } = new Repository<Allocation>();

        // -------------------------------------------------------
        // Repositories des usagers (réutilisés de Wikimedia)
        // -------------------------------------------------------
        static public UsersRepository Users { get; set; } = new UsersRepository();
        static public LoginsRepository Logins { get; set; } = new LoginsRepository();
    }
}
