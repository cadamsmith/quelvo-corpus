using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Fenwick.Permits.Web.Data;
using Tidewater.Platform;

namespace Fenwick.Permits.Web.Controllers
{
    public class InspectionsController : Controller
    {
        private PermitsEntities db = new PermitsEntities();

        // GET: Inspections
        public ActionResult Index()
        {
            var inspections = db.Inspections.Include(i => i.Permit);
            return View(inspections.ToList());
        }

        // GET: Inspections/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Inspection inspection = db.Inspections.Find(id);
            if (inspection == null)
            {
                return HttpNotFound();
            }
            return View(inspection);
        }

        // GET: Inspections/Create
        public ActionResult Create()
        {
            ViewBag.PermitId = new SelectList(db.Permits, "PermitId", "PermitNumber");
            return View();
        }

        // POST: Inspections/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "InspectionId,PermitId,ScheduledFor,InspectorUserName,Outcome,CompletedOn,Notes")] Inspection inspection)
        {
            if (ModelState.IsValid)
            {
                db.Inspections.Add(inspection);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.PermitId = new SelectList(db.Permits, "PermitId", "PermitNumber", inspection.PermitId);
            return View(inspection);
        }

        // GET: Inspections/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Inspection inspection = db.Inspections.Find(id);
            if (inspection == null)
            {
                return HttpNotFound();
            }
            ViewBag.PermitId = new SelectList(db.Permits, "PermitId", "PermitNumber", inspection.PermitId);
            return View(inspection);
        }

        // POST: Inspections/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "InspectionId,PermitId,ScheduledFor,InspectorUserName,Outcome,CompletedOn,Notes")] Inspection inspection)
        {
            if (ModelState.IsValid)
            {
                db.Entry(inspection).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.PermitId = new SelectList(db.Permits, "PermitId", "PermitNumber", inspection.PermitId);
            return View(inspection);
        }

        // GET: Inspections/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Inspection inspection = db.Inspections.Find(id);
            if (inspection == null)
            {
                return HttpNotFound();
            }
            return View(inspection);
        }

        // POST: Inspections/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Inspection inspection = db.Inspections.Find(id);
            db.Inspections.Remove(inspection);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // POST: Inspections/Complete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Complete(int id, string outcome, string notes)
        {
            if (!PlatformUser.IsInRole("Permits.Inspector"))
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }
            var inspection = db.Inspections.Find(id);
            if (inspection == null)
            {
                return HttpNotFound();
            }
            inspection.Outcome = outcome;
            inspection.Notes = notes;
            inspection.CompletedOn = DateTime.Now;
            inspection.InspectorUserName = User.Identity.Name;
            db.SaveChanges();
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
