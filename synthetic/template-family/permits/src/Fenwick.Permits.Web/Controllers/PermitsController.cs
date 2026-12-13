using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Fenwick.Permits.Web.Data;
using System.Configuration;
using System.Data.Entity.Core.Objects;
using Tidewater.Platform;

namespace Fenwick.Permits.Web.Controllers
{
    public class PermitsController : Controller
    {
        private PermitsEntities db = new PermitsEntities();

        // GET: Permits
        public ActionResult Index()
        {
            var permits = db.Permits.Include(p => p.PermitType).Include(p => p.Applicant).Include(p => p.Parcel);
            return View(permits.ToList());
        }

        // GET: Permits/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Permit permit = db.Permits.Find(id);
            if (permit == null)
            {
                return HttpNotFound();
            }
            return View(permit);
        }

        // GET: Permits/Create
        public ActionResult Create()
        {
            ViewBag.PermitTypeId = new SelectList(db.PermitTypes, "PermitTypeId", "Name");
            ViewBag.ApplicantId = new SelectList(db.Applicants, "ApplicantId", "FullName");
            ViewBag.ParcelId = new SelectList(db.Parcels, "ParcelId", "Reference");
            return View();
        }

        // POST: Permits/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "PermitId,PermitNumber,PermitTypeId,ApplicantId,ParcelId,Description,Status,SubmittedOn,DecidedOn,DecidedBy,ValidUntil")] Permit permit)
        {
            if (ModelState.IsValid)
            {
                db.Permits.Add(permit);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.PermitTypeId = new SelectList(db.PermitTypes, "PermitTypeId", "Name", permit.PermitTypeId);
            ViewBag.ApplicantId = new SelectList(db.Applicants, "ApplicantId", "FullName", permit.ApplicantId);
            ViewBag.ParcelId = new SelectList(db.Parcels, "ParcelId", "Reference", permit.ParcelId);
            return View(permit);
        }

        // GET: Permits/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Permit permit = db.Permits.Find(id);
            if (permit == null)
            {
                return HttpNotFound();
            }
            ViewBag.PermitTypeId = new SelectList(db.PermitTypes, "PermitTypeId", "Name", permit.PermitTypeId);
            ViewBag.ApplicantId = new SelectList(db.Applicants, "ApplicantId", "FullName", permit.ApplicantId);
            ViewBag.ParcelId = new SelectList(db.Parcels, "ParcelId", "Reference", permit.ParcelId);
            return View(permit);
        }

        // POST: Permits/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "PermitId,PermitNumber,PermitTypeId,ApplicantId,ParcelId,Description,Status,SubmittedOn,DecidedOn,DecidedBy,ValidUntil")] Permit permit)
        {
            if (ModelState.IsValid)
            {
                db.Entry(permit).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.PermitTypeId = new SelectList(db.PermitTypes, "PermitTypeId", "Name", permit.PermitTypeId);
            ViewBag.ApplicantId = new SelectList(db.Applicants, "ApplicantId", "FullName", permit.ApplicantId);
            ViewBag.ParcelId = new SelectList(db.Parcels, "ParcelId", "Reference", permit.ParcelId);
            return View(permit);
        }

        // GET: Permits/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Permit permit = db.Permits.Find(id);
            if (permit == null)
            {
                return HttpNotFound();
            }
            return View(permit);
        }

        // POST: Permits/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Permit permit = db.Permits.Find(id);
            db.Permits.Remove(permit);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // POST: Permits/Submit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Submit(int id)
        {
            var permit = db.Permits.Include(p => p.PermitType).SingleOrDefault(p => p.PermitId == id);
            if (permit == null)
            {
                return HttpNotFound();
            }
            if (permit.PermitNumber == null)
            {
                var number = new ObjectParameter("PermitNumber", typeof(string));
                db.usp_NextPermitNumber(permit.PermitType.Code, number);
                permit.PermitNumber = (string)number.Value;
            }
            permit.Status = "Submitted";
            permit.SubmittedOn = DateTime.Now;
            db.Fees.Add(new Fee { PermitId = permit.PermitId, FeeCode = "BASE", Amount = permit.PermitType.BaseFee, RaisedOn = DateTime.Now });
            db.SaveChanges();
            return RedirectToAction("Details", new { id = id });
        }

        // POST: Permits/Decide/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Decide(int id, bool approve)
        {
            PlatformUser.RequireRole("Permits.Officer");
            var permit = db.Permits.Find(id);
            if (permit == null)
            {
                return HttpNotFound();
            }
            permit.Status = approve ? "Approved" : "Refused";
            permit.DecidedOn = DateTime.Now;
            permit.DecidedBy = User.Identity.Name;
            if (approve)
            {
                permit.ValidUntil = DateTime.Today.AddYears(int.Parse(ConfigurationManager.AppSettings["Permits:ValidityYears"]));
            }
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
