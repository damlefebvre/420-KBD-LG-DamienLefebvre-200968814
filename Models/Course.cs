using DAL;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Models;

namespace Models
{
    public class Course : Record
    {
        public string Code { get; set; }
        public string Title { get; set; }
        public int Session { get; set; }

        // -------------------------------------------------------
        // Propriétés calculées
        // -------------------------------------------------------

        [JsonIgnore] public string FullTitle => Code + " " + Title;
        [JsonIgnore] public string Caption => "[" + Session + "] " + Code + " " + Title;

        [JsonIgnore]
        public List<Registration> Registrations =>
            DB.Registrations.ToList().Where(r => r.CourseId == Id).ToList();

        [JsonIgnore]
        public List<Registration> NextSessionRegistrations =>
            DB.Registrations.ToList().Where(r => r.CourseId == Id && r.IsNextSession).ToList();

        [JsonIgnore]
        public List<Student> Students
        {
            get
            {
                var students = new List<Student>();
                foreach (var r in Registrations.OrderBy(r => r.Student.LastName))
                    students.Add(r.Student);
                return students;
            }
        }

        [JsonIgnore]
        public List<Student> NextSessionStudents
        {
            get
            {
                var students = new List<Student>();
                foreach (var r in NextSessionRegistrations.OrderBy(r => r.Student.LastName))
                    students.Add(r.Student);
                return students;
            }
        }

        // Retourne le prof assigné pour une année donnée (null si aucun)
        public Teacher TeacherForYear(int year)
        {
            var alloc = DB.Allocations.ToList()
                .FirstOrDefault(a => a.CourseId == Id && a.Year == year);
            return alloc?.Teacher;
        }

        [JsonIgnore]
        public SelectList NextSessionStudentsToSelectList =>
            SelectListUtilities<Student>.Convert(NextSessionStudents, "Caption");

        // -------------------------------------------------------
        // Validation
        // -------------------------------------------------------

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(Code)
                && !string.IsNullOrWhiteSpace(Title)
                && Session >= 1 && Session <= 6;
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

        public void UpdateRegistrations(List<int> selectedStudentsId)
        {
            DeleteNextSessionRegistrations();
            if (selectedStudentsId != null)
                foreach (int studentId in selectedStudentsId)
                    DB.Registrations.Add(new Registration { StudentId = studentId, CourseId = Id });
        }
    }
}