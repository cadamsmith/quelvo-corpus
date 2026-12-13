using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Fenwick.Assets.Data;

namespace Fenwick.Assets.Web.Areas.Admin.Controllers
{
    public class CategoriesController : Controller
    {
        private AssetsEntities db = new AssetsEntities();

        // GET: Admin/Categories
        public ActionResult Index()
        {
            return View(db.AssetCategories.ToList());
        }

        // GET: Admin/Categories/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            AssetCategory assetCategory = db.AssetCategories.Find(id);
            if (assetCategory == null)
            {
                return HttpNotFound();
            }
            return View(assetCategory);
        }

        // GET: Admin/Categories/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: Admin/Categories/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "AssetCategoryId,Name,UsefulLifeYears,DepreciationMethod")] AssetCategory assetCategory)
        {
            if (ModelState.IsValid)
            {
                db.AssetCategories.Add(assetCategory);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(assetCategory);
        }

        // GET: Admin/Categories/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            AssetCategory assetCategory = db.AssetCategories.Find(id);
            if (assetCategory == null)
            {
                return HttpNotFound();
            }
            return View(assetCategory);
        }

        // POST: Admin/Categories/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "AssetCategoryId,Name,UsefulLifeYears,DepreciationMethod")] AssetCategory assetCategory)
        {
            if (ModelState.IsValid)
            {
                db.Entry(assetCategory).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(assetCategory);
        }

        // GET: Admin/Categories/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            AssetCategory assetCategory = db.AssetCategories.Find(id);
            if (assetCategory == null)
            {
                return HttpNotFound();
            }
            return View(assetCategory);
        }

        // POST: Admin/Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            AssetCategory assetCategory = db.AssetCategories.Find(id);
            db.AssetCategories.Remove(assetCategory);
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
