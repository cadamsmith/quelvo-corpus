using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Fenwick.Visitors.Web.Data;
using System.IO;
using System.Text;
using Fenwick.Visitors.Web.Infrastructure;

namespace Fenwick.Visitors.Web.Controllers
{
    public class VisitsController : Controller
    {
        private VisitorsEntities db = new VisitorsEntities();

        // GET: Visits
        public ActionResult Index()
        {
            var visits = db.Visits.Include(v => v.Visitor).Include(v => v.Host).Include(v => v.Site).Include(v => v.Badge);
            return View(visits.ToList());
        }

        // GET: Visits/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Visit visit = db.Visits.Find(id);
            if (visit == null)
            {
                return HttpNotFound();
            }
            return View(visit);
        }

        // GET: Visits/Create
        public ActionResult Create()
        {
            ViewBag.VisitorId = new SelectList(db.Visitors, "VisitorId", "LastName");
            ViewBag.HostId = new SelectList(db.Hosts, "HostId", "FullName");
            ViewBag.SiteId = new SelectList(db.Sites, "SiteId", "Name");
            ViewBag.BadgeId = new SelectList(db.Badges, "BadgeId", "BadgeNumber");
            return View();
        }

        // POST: Visits/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "VisitId,VisitorId,HostId,SiteId,BadgeId,Purpose,ExpectedOn,SignedInOn,SignedOutOn,VehicleRegistration,Notes")] Visit visit)
        {
            if (ModelState.IsValid)
            {
                db.Visits.Add(visit);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.VisitorId = new SelectList(db.Visitors, "VisitorId", "LastName", visit.VisitorId);
            ViewBag.HostId = new SelectList(db.Hosts, "HostId", "FullName", visit.HostId);
            ViewBag.SiteId = new SelectList(db.Sites, "SiteId", "Name", visit.SiteId);
            ViewBag.BadgeId = new SelectList(db.Badges, "BadgeId", "BadgeNumber", visit.BadgeId);
            return View(visit);
        }

        // GET: Visits/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Visit visit = db.Visits.Find(id);
            if (visit == null)
            {
                return HttpNotFound();
            }
            ViewBag.VisitorId = new SelectList(db.Visitors, "VisitorId", "LastName", visit.VisitorId);
            ViewBag.HostId = new SelectList(db.Hosts, "HostId", "FullName", visit.HostId);
            ViewBag.SiteId = new SelectList(db.Sites, "SiteId", "Name", visit.SiteId);
            ViewBag.BadgeId = new SelectList(db.Badges, "BadgeId", "BadgeNumber", visit.BadgeId);
            return View(visit);
        }

        // POST: Visits/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "VisitId,VisitorId,HostId,SiteId,BadgeId,Purpose,ExpectedOn,SignedInOn,SignedOutOn,VehicleRegistration,Notes")] Visit visit)
        {
            if (ModelState.IsValid)
            {
                db.Entry(visit).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.VisitorId = new SelectList(db.Visitors, "VisitorId", "LastName", visit.VisitorId);
            ViewBag.HostId = new SelectList(db.Hosts, "HostId", "FullName", visit.HostId);
            ViewBag.SiteId = new SelectList(db.Sites, "SiteId", "Name", visit.SiteId);
            ViewBag.BadgeId = new SelectList(db.Badges, "BadgeId", "BadgeNumber", visit.BadgeId);
            return View(visit);
        }

        // GET: Visits/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Visit visit = db.Visits.Find(id);
            if (visit == null)
            {
                return HttpNotFound();
            }
            return View(visit);
        }

        // POST: Visits/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Visit visit = db.Visits.Find(id);
            db.Visits.Remove(visit);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // POST: Visits/SignOut/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SignOut(int id)
        {
            Visit visit = db.Visits.Find(id);
            if (visit == null)
            {
                return HttpNotFound();
            }
            visit.SignedOutOn = DateTime.Now;
            if (visit.Badge != null)
            {
                visit.Badge.IsIssued = false;
            }
            db.SaveChanges();
            return RedirectToAction("Index", "Home");
        }

        // GET: Visits/Export
        public ActionResult Export()
        {
            var csv = new StringBuilder();
            csv.AppendLine("Visitor,Company,Host,Site,Expected,SignedIn,SignedOut");
            var visits = db.Visits.Include(v => v.Visitor).Include(v => v.Host).Include(v => v.Site).OrderBy(v => v.ExpectedOn);
            foreach (var v in visits)
            {
                csv.AppendLine(string.Join(",", new[]
                {
                    ExportFiles.Quote(v.Visitor.FirstName + " " + v.Visitor.LastName),
                    ExportFiles.Quote(v.Visitor.Company),
                    ExportFiles.Quote(v.Host.FullName),
                    ExportFiles.Quote(v.Site.Name),
                    ExportFiles.Quote(v.ExpectedOn),
                    ExportFiles.Quote(v.SignedInOn),
                    ExportFiles.Quote(v.SignedOutOn)
                }));
            }
            var path = ExportFiles.Write("visits", csv.ToString());
            return File(path, "text/csv", Path.GetFileName(path));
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
