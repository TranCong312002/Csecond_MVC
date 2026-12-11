using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WearAndShare.Models;
using PagedList;

namespace WearAndShare.Controllers
{
    public class ShopController : Controller
    {
        menfashionEntities db = new menfashionEntities();
        // GET: Shop
        public ActionResult ProductList()
        {

            return View();
        }
        public PartialViewResult ListItem(
            string brand,
            int? categories,
            int? page,
            string searching,
            string sortOrder)
        {
            int pageNumber = page ?? 1;
            int pageSize = 9;

            // Chỉ lấy sản phẩm đang được hiển thị
            var products = db.Products.Where(p => p.status == true);

            // Tìm kiếm sản phẩm
            if (!string.IsNullOrWhiteSpace(searching))
            {
                searching = searching.Trim();

                products = products.Where(p =>
                    p.productName.Contains(searching) ||
                    p.brand.Contains(searching) ||
                    p.description.Contains(searching)
                );
            }
            // Lọc theo thương hiệu
            else if (!string.IsNullOrEmpty(brand))
            {
                products = products.Where(p => p.brand == brand);
            }
            // Lọc theo danh mục
            else if (categories != null)
            {
                products = products.Where(p => p.categoryId == categories);
            }

            // Sắp xếp sản phẩm theo giá sau khi giảm
            if (sortOrder == "low")
            {
                products = products.OrderBy(p =>
                    (p.price ?? 0) * (100 - (p.discount ?? 0)));
            }
            else if (sortOrder == "high")
            {
                products = products.OrderByDescending(p =>
                    (p.price ?? 0) * (100 - (p.discount ?? 0)));
            }
            else
            {
                products = products.OrderByDescending(p => p.dateCreate);
            }

            ViewBag.categories = categories;
            ViewBag.Brand = brand;
            ViewBag.Searching = searching;
            ViewBag.SortOrder = sortOrder;

            var list = products.ToPagedList(pageNumber, pageSize);

            return PartialView(list);
        }
        public PartialViewResult Categories() // List categories
        {
            var list = db.ProductCategories.ToList();
            return PartialView(list);
        }
        public PartialViewResult Brand() // List brand
        {
            List<String> brand = new List<string>();
            foreach (Product i in this.db.Products)
            {
                if (!brand.Contains(i.brand.Trim()))
                    brand.Add(i.brand.Trim());
            }
            return PartialView(brand);
        }        
        public PartialViewResult RelationProduct(int? category) // List brand
        {
            var categories = db.Products.Where(x => x.status == true).Where(model => model.categoryId == category).Take(4).ToList();
            return PartialView(categories);
        }

        public ActionResult ProductDetail(int? id, int? category)
        {
            if (id == null)
            {
                return RedirectToAction("Error", "Home");
            }
            var detail = db.Products.Where(model => model.productId == id).Single();
            ViewBag.NewPrice = detail.price - ((detail.price * detail.discount) / 100);
            if (detail == null)
            {
                return RedirectToAction("Error", "Home");
            }
            return View(detail);
        }
    }
}