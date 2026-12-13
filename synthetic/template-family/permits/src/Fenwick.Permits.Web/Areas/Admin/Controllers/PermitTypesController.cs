using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Fenwick.Permits.Web.Data;

namespace Fenwick.Permits.Web.Areas.Admin.Controllers
{
    public class PermitTypesController : Controller
    {
        private PermitsEntities db = new PermitsEntities();

        // GET: Admin/PermitTypes
        public ActionResult Index()
        {
            return View(db.PermitTypes.ToList());
        }

        // GET: Admin/PermitTypes/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            PermitType permitType = db.PermitTypes.Find(id);
            if (permitType == null)
            {
                return HttpNotFound();
            }
            return View(permitType);
        }

        // GET: Admin/PermitTypes/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: Admin/PermitTypes/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "PermitTypeId,Code,Name,BaseFee,InspectionsRequired,IsActive")] PermitType permitType)
        {
            if (ModelState.IsValid)
            {
                db.PermitTypes.Add(permitType);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(permitType);
        }

        // GET: Admin/PermitTypes/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            PermitType permitType = db.PermitTypes.Find(id);
            if (permitType == null)
            {
                return HttpNotFound();
            }
            return View(permitType);
        }

        // POST: Admin/PermitTypes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "PermitTypeId,Code,Name,BaseFee,InspectionsRequired,IsActive")] PermitType permitType)
        {
            if (ModelState.IsValid)
            {
                db.Entry(permitType).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(permitType);
        }

        // GET: Admin/PermitTypes/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            PermitType permitType = db.PermitTypes.Find(id);
            if (permitType == null)
            {
                return HttpNotFound();
            }
            return View(permitType);
        }

        // POST: Admin/PermitTypes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            PermitType permitType = db.PermitTypes.Find(id);
            db.PermitTypes.Remove(permitType);
            db.SaveChanges();
            return RedirectToAction("Index");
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
