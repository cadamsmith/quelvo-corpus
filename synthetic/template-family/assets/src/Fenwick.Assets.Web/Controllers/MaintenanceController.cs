using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Fenwick.Assets.Data;
using System.Configuration;

namespace Fenwick.Assets.Web.Controllers
{
    public class MaintenanceController : Controller
    {
        private AssetsEntities db = new AssetsEntities();

        // GET: Maintenance
        public ActionResult Index()
        {
            var maintenanceRecords = db.MaintenanceRecords.Include(m => m.Asset).Include(m => m.Supplier);
            return View(maintenanceRecords.ToList());
        }

        // GET: Maintenance/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            MaintenanceRecord maintenanceRecord = db.MaintenanceRecords.Find(id);
            if (maintenanceRecord == null)
            {
                return HttpNotFound();
            }
            return View(maintenanceRecord);
        }

        // GET: Maintenance/Create
        public ActionResult Create()
        {
            ViewBag.AssetId = new SelectList(db.Assets, "AssetId", "AssetTag");
            ViewBag.SupplierId = new SelectList(db.Suppliers, "SupplierId", "Name");
            return View();
        }

        // POST: Maintenance/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "MaintenanceRecordId,AssetId,SupplierId,PerformedOn,Description,Cost,PerformedBy")] MaintenanceRecord maintenanceRecord)
        {
            if (ModelState.IsValid)
            {
                db.MaintenanceRecords.Add(maintenanceRecord);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.AssetId = new SelectList(db.Assets, "AssetId", "AssetTag", maintenanceRecord.AssetId);
            ViewBag.SupplierId = new SelectList(db.Suppliers, "SupplierId", "Name", maintenanceRecord.SupplierId);
            return View(maintenanceRecord);
        }

        // GET: Maintenance/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            MaintenanceRecord maintenanceRecord = db.MaintenanceRecords.Find(id);
            if (maintenanceRecord == null)
            {
                return HttpNotFound();
            }
            ViewBag.AssetId = new SelectList(db.Assets, "AssetId", "AssetTag", maintenanceRecord.AssetId);
            ViewBag.SupplierId = new SelectList(db.Suppliers, "SupplierId", "Name", maintenanceRecord.SupplierId);
            return View(maintenanceRecord);
        }

        // POST: Maintenance/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "MaintenanceRecordId,AssetId,SupplierId,PerformedOn,Description,Cost,PerformedBy")] MaintenanceRecord maintenanceRecord)
        {
            if (ModelState.IsValid)
            {
                db.Entry(maintenanceRecord).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.AssetId = new SelectList(db.Assets, "AssetId", "AssetTag", maintenanceRecord.AssetId);
            ViewBag.SupplierId = new SelectList(db.Suppliers, "SupplierId", "Name", maintenanceRecord.SupplierId);
            return View(maintenanceRecord);
        }

        // GET: Maintenance/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            MaintenanceRecord maintenanceRecord = db.MaintenanceRecords.Find(id);
            if (maintenanceRecord == null)
            {
                return HttpNotFound();
            }
            return View(maintenanceRecord);
        }

        // POST: Maintenance/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            MaintenanceRecord maintenanceRecord = db.MaintenanceRecords.Find(id);
            db.MaintenanceRecords.Remove(maintenanceRecord);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // GET: Maintenance/Due?days=30
        public ActionResult Due(int? days)
        {
            var window = days ?? int.Parse(ConfigurationManager.AppSettings["Assets:MaintenanceWindowDays"]);
            ViewBag.Days = window;
            return View(db.usp_AssetsDueForMaintenance(window).ToList());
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
