using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WearAndShare.Models;

namespace WearAndShare.Controllers
{
    public class ConsignmentController : Controller
    {
        private menfashionEntities db = new menfashionEntities();

        // Kiểm tra khách hàng đã đăng nhập
        private Member GetCurrentMember()
        {
            var sessionMember = Session["info"] as Member;

            if (sessionMember == null)
                return null;

            return db.Members.Find(sessionMember.userName);
        }

        // Hiển thị form ký gửi
        [HttpGet]
        public ActionResult Create()
        {
            var member = GetCurrentMember();

            if (member == null)
                return RedirectToAction("Login", "User");

            ViewBag.categoryId = new SelectList(
                db.ProductCategories,
                "categoryId",
                "categoryName"
            );

            return View();
        }

        // Khách hàng gửi sản phẩm
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult Create(Product product, HttpPostedFileBase uploadFile)
        {
            var member = GetCurrentMember();

           
            if (member == null)
                return RedirectToAction("Login", "User");

            // userName không được lấy từ form khách hàng
            product.userName = member.userName;
            product.IsHangKyGui = true;
            product.status = false;
            product.dateCreate = DateTime.Now;
            product.IsHangKyGui = true;
            product.discount = 0;
            // Chờ nhân viên duyệt
            product.TrangThaiKyGui = 0;

            // Chưa được đăng bán
            product.status = false;

            product.LyDoTuChoi = null;
            product.NgayDuyet = null;
            product.NguoiDuyet = null;

            product.userName = member.userName;
            product.dateCreate = DateTime.Now;
            // Bỏ lỗi Required của userName do model binding
            ModelState.Remove("userName");

            ViewBag.categoryId = new SelectList(
                db.ProductCategories,
                "categoryId",
                "categoryName",
                product.categoryId
            );

            // Kiểm tra dữ liệu
            if (string.IsNullOrWhiteSpace(product.productName))
                ModelState.AddModelError("productName", "Vui lòng nhập tên sản phẩm.");

            if (product.price == null || product.price <= 0)
                ModelState.AddModelError("price", "Giá sản phẩm phải lớn hơn 0.");

            if (product.categoryId <= 0 ||
                !db.ProductCategories.Any(x => x.categoryId == product.categoryId))
                ModelState.AddModelError("categoryId", "Vui lòng chọn danh mục hợp lệ.");
            if (string.IsNullOrWhiteSpace(product.TenNguoiGui))
                ModelState.AddModelError("TenNguoiGui", "Vui lòng nhập tên người ký gửi.");

            if (string.IsNullOrWhiteSpace(product.SoDTNguoiGui))
                ModelState.AddModelError("SoDTNguoiGui", "Vui lòng nhập số điện thoại.");

            if (product.GiaTriChietKhau < 0)
                ModelState.AddModelError("GiaTriChietKhau", "Chiết khấu không được âm.");

            if (product.PhuongThucChietKhau != 0 &&
                product.PhuongThucChietKhau != 1)
                ModelState.AddModelError("PhuongThucChietKhau", "Phương thức chiết khấu không hợp lệ.");

            if (product.PhuongThucChietKhau == 0 &&
                product.GiaTriChietKhau > 100)
                ModelState.AddModelError("GiaTriChietKhau", "Chiết khấu phần trăm không được vượt quá 100%.");

            // Kiểm tra ảnh
            if (uploadFile == null || uploadFile.ContentLength == 0)
            {
                ModelState.AddModelError("", "Vui lòng chọn ảnh sản phẩm.");
            }
            else
            {
                string extension = Path.GetExtension(uploadFile.FileName).ToLower();

                if (extension != ".jpg" &&
                    extension != ".jpeg" &&
                    extension != ".png")
                {
                    ModelState.AddModelError("", "Chỉ chấp nhận ảnh JPG, JPEG hoặc PNG.");
                }

                if (uploadFile.ContentLength > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("", "Ảnh không được vượt quá 5MB.");
                }
            }

            if (!ModelState.IsValid)
                return View(product);

            string fileName = Guid.NewGuid().ToString("N")
                + Path.GetExtension(uploadFile.FileName).ToLower();

            string uploadDirectory = Server.MapPath("~/Content/img/product/");

            Directory.CreateDirectory(uploadDirectory);

            string physicalPath = Path.Combine(uploadDirectory, fileName);

            try
            {
                product.productName = product.productName.Trim();
                product.brand = (product.brand ?? "").Trim();
                product.image = "~/Content/img/product/" + fileName;

                // Mặc định sản phẩm ký gửi chưa được công khai
                product.status = false;
                product.IsHangKyGui = true;
                product.userName = member.userName;
                product.dateCreate = DateTime.Now;
                product.discount = 0;
                uploadFile.SaveAs(physicalPath);

                db.Products.Add(product);
                db.SaveChanges();

                TempData["ConsignmentSuccess"] =
                    "Gửi sản phẩm ký gửi thành công! Vui lòng chờ Admin duyệt.";

                return RedirectToAction("Create");
            }
            catch (Exception)
            {
                if (System.IO.File.Exists(physicalPath))
                    System.IO.File.Delete(physicalPath);

                ModelState.AddModelError("", "Có lỗi xảy ra khi gửi sản phẩm. Vui lòng thử lại.");
                return View(product);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
        // Danh sách sản phẩm ký gửi của khách hàng
        public ActionResult MyConsignments()
        {
            var member = Session["info"] as Member;

            if (member == null)
                return RedirectToAction("Login", "User");

            var products = db.Products
                .Where(p => p.IsHangKyGui &&
                            p.userName == member.userName)
                .OrderByDescending(p => p.dateCreate)
                .ToList();

            return View(products);
        }
    }
}
