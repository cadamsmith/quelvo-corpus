using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Fenwick.Training.Web.Data;
using Fenwick.Training.Web.Services;

namespace Fenwick.Training.Web.Controllers
{
    public class SessionsController : Controller
    {
        private TrainingEntities db = new TrainingEntities();

        // GET: Sessions
        public ActionResult Index()
        {
            var courseSessions = db.CourseSessions.Include(c => c.Course).Include(c => c.Trainer);
            return View(courseSessions.ToList());
        }

        // GET: Sessions/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            CourseSession courseSession = db.CourseSessions.Find(id);
            if (courseSession == null)
            {
                return HttpNotFound();
            }
            return View(courseSession);
        }

        // GET: Sessions/Create
        public ActionResult Create()
        {
            ViewBag.CourseId = new SelectList(db.Courses, "CourseId", "Title");
            ViewBag.TrainerId = new SelectList(db.Trainers, "TrainerId", "FullName");
            return View();
        }

        // POST: Sessions/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "CourseSessionId,CourseId,TrainerId,StartsOn,EndsOn,Location,Capacity,Status")] CourseSession courseSession)
        {
            if (ModelState.IsValid)
            {
                db.CourseSessions.Add(courseSession);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.CourseId = new SelectList(db.Courses, "CourseId", "Title", courseSession.CourseId);
            ViewBag.TrainerId = new SelectList(db.Trainers, "TrainerId", "FullName", courseSession.TrainerId);
            return View(courseSession);
        }

        // GET: Sessions/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            CourseSession courseSession = db.CourseSessions.Find(id);
            if (courseSession == null)
            {
                return HttpNotFound();
            }
            ViewBag.CourseId = new SelectList(db.Courses, "CourseId", "Title", courseSession.CourseId);
            ViewBag.TrainerId = new SelectList(db.Trainers, "TrainerId", "FullName", courseSession.TrainerId);
            return View(courseSession);
        }

        // POST: Sessions/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "CourseSessionId,CourseId,TrainerId,StartsOn,EndsOn,Location,Capacity,Status")] CourseSession courseSession)
        {
            if (ModelState.IsValid)
            {
                db.Entry(courseSession).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.CourseId = new SelectList(db.Courses, "CourseId", "Title", courseSession.CourseId);
            ViewBag.TrainerId = new SelectList(db.Trainers, "TrainerId", "FullName", courseSession.TrainerId);
            return View(courseSession);
        }

        // GET: Sessions/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            CourseSession courseSession = db.CourseSessions.Find(id);
            if (courseSession == null)
            {
                return HttpNotFound();
            }
            return View(courseSession);
        }

        // POST: Sessions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            CourseSession courseSession = db.CourseSessions.Find(id);
            db.CourseSessions.Remove(courseSession);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // GET: Sessions/Enrol/5
        public ActionResult Enrol(int id)
        {
            var courseSession = db.CourseSessions.Include(s => s.Course).SingleOrDefault(s => s.CourseSessionId == id);
            if (courseSession == null)
            {
                return HttpNotFound();
            }
            var training = DependencyResolver.Current.GetService<ITrainingService>();
            ViewBag.EmployeeId = new SelectList(training.EmployeesWithoutCourse(courseSession.CourseId), "EmployeeId", "FullName");
            return View(courseSession);
        }

        // POST: Sessions/Enrol/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Enrol(int id, int employeeId)
        {
            var training = DependencyResolver.Current.GetService<ITrainingService>();
            var enrollmentId = training.Enrol(id, employeeId);
            TempData["Message"] = "Enrolled (enrolment " + enrollmentId + ").";
            return RedirectToAction("Details", new { id = id });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
