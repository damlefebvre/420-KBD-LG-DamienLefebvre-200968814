using DAL;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Models;

namespace Models
{
    public class Teacher : Record
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Code { get; set; }
        public string StartDate { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }

        const string Avatars_Folder = @"/App_Assets/teachers/";
        const string Default_Avatar = @"noAvatar.png";

        [ImageAsset(Avatars_Folder, Default_Avatar)]
        public string Avatar { get; set; } = Avatars_Folder + Default_Avatar;

        // -------------------------------------------------------
        // Propriétés calculées
        // -------------------------------------------------------

        [JsonIgnore] public string FullName => LastName + " " + FirstName;
        [JsonIgnore] public string Caption => Code + " " + LastName + " " + FirstName;

        [JsonIgnore]
        public double Seniority
        {
            get
            {
                if (DateTime.TryParse(StartDate, out DateTime start))
                    return Math.Round((DateTime.Now - start).TotalDays / 365.25, 1);
                return 0;
            }
        }

        [JsonIgnore]
        public string SeniorityCaption => "Embauché le " +
            (DateTime.TryParse(StartDate, out DateTime d)
                ? d.ToString("d MMMM yyyy", new System.Globalization.CultureInfo("fr-CA"))
                : StartDate)
            + "\n" + Seniority + " ans d'ancienneté";

        [JsonIgnore]
        public List<Allocation> Allocations =>
            DB.Allocations.ToList().Where(a => a.TeacherId == Id).ToList();

        [JsonIgnore]
        public List<Allocation> NextSessionAllocations =>
            DB.Allocations.ToList().Where(a => a.TeacherId == Id && a.IsNextSession).ToList();

        [JsonIgnore]
        public List<Course> Courses
        {
            get
            {
                var courses = new List<Course>();
                foreach (var a in Allocations.OrderBy(a => a.Course.Session))
                    courses.Add(a.Course);
                return courses;
            }
        }

        [JsonIgnore]
        public List<Course> NextSessionCourses
        {
            get
            {
                var courses = new List<Course>();
                foreach (var a in NextSessionAllocations.OrderBy(a => a.Course.Session))
                    courses.Add(a.Course);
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
                && !string.IsNullOrWhiteSpace(StartDate);
        }

        // -------------------------------------------------------
        // Génération du code unique : CLG-420-[5 chiffres]
        // -------------------------------------------------------

        public static string GenerateUniqueCode()
        {
            var rng = new Random();
            string code;
            do
            {
                code = "CLG-420-" + rng.Next(10000, 99999);
            }
            while (DB.Teachers.ToList().Any(t => t.Code == code));
            return code;
        }

        // -------------------------------------------------------
        // Gestion des allocations
        // -------------------------------------------------------

        public void DeleteAllAllocations()
        {
            foreach (Allocation a in Allocations.Copy())
                DB.Allocations.Delete(a.Id);
        }

        public void DeleteNextSessionAllocations()
        {
            foreach (Allocation a in NextSessionAllocations.Copy())
                DB.Allocations.Delete(a.Id);
        }

        public void UpdateAllocations(List<int> selectedCoursesId)
        {
            DeleteNextSessionAllocations();
            if (selectedCoursesId != null)
                foreach (int courseId in selectedCoursesId)
                    DB.Allocations.Add(new Allocation { TeacherId = Id, CourseId = courseId });
        }
    }
}