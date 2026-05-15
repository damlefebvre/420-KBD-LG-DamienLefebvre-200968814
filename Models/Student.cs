using DAL;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Models;

namespace Models
{
    public class Student : Record
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Code { get; set; }
        public string BirthDate { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }

        // -------------------------------------------------------
        // Propriétés calculées
        // -------------------------------------------------------

        [JsonIgnore] public string FullName => LastName + " " + FirstName;
        [JsonIgnore] public string Caption => Code + " " + LastName + " " + FirstName;
        [JsonIgnore] public int Year => int.Parse(Code.Substring(0, 4));

        [JsonIgnore]
        public List<Registration> Registrations =>
            DB.Registrations.ToList().Where(r => r.StudentId == Id).ToList();

        [JsonIgnore]
        public List<Registration> NextSessionRegistrations =>
            DB.Registrations.ToList().Where(r => r.StudentId == Id && r.IsNextSession).ToList();

        [JsonIgnore]
        public List<Course> Courses
        {
            get
            {
                var courses = new List<Course>();
                foreach (var r in Registrations.OrderBy(r => r.Course.Code))
                    courses.Add(r.Course);
                return courses;
            }
        }

        [JsonIgnore]
        public List<Course> NextSessionCourses
        {
            get
            {
                var courses = new List<Course>();
                foreach (var r in NextSessionRegistrations.OrderBy(r => r.Course.Code))
                    courses.Add(r.Course);
                return courses;
            }
        }

        [JsonIgnore]
        public SelectList CoursesSelectList =>
            SelectListUtilities<Course>.Convert(Courses, "Caption");

        [JsonIgnore]
        public SelectList NextSessionCoursesToSelectList =>
            SelectListUtilities<Course>.Convert(NextSessionCourses, "Caption");

        // -------------------------------------------------------
        // Validation
        // -------------------------------------------------------

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(FirstName)
                && !string.IsNullOrWhiteSpace(LastName)
                && !string.IsNullOrWhiteSpace(Email)
                && !string.IsNullOrWhiteSpace(Phone)
                && !string.IsNullOrWhiteSpace(BirthDate);
        }

        // -------------------------------------------------------
        // Génération du code unique : [AnnéeCourante][6 chiffres]
        // -------------------------------------------------------

        public static string GenerateUniqueCode()
        {
            var rng = new Random();
            string code;
            do
            {
                code = DateTime.Now.Year + rng.Next(100000, 999999).ToString();
            }
            while (DB.Students.ToList().Any(s => s.Code == code));
            return code;
        }

        // -------------------------------------------------------
        // Gestion des inscriptions
        // -------------------------------------------------------

        public void DeleteAllRegistrations()
        {
            foreach (Registration r in Registrations.Copy())
                DB.Registrations.Delete(r.Id);
        }

        public void DeleteNextSessionRegistrations()
        {
            foreach (Registration r in NextSessionRegistrations.Copy())
                DB.Registrations.Delete(r.Id);
        }

        public void UpdateRegistrations(List<int> selectedCoursesId)
        {
            DeleteNextSessionRegistrations();
            if (selectedCoursesId != null)
                foreach (int courseId in selectedCoursesId)
                    DB.Registrations.Add(new Registration { StudentId = Id, CourseId = courseId });
        }
    }
}