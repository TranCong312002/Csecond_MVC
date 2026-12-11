using System;
using System.Linq;
using System.Data.Entity;
using System.Web.Mvc;
using WearAndShare.Models;
using System.Text.RegularExpressions;
using System.Web;

namespace WearAndShare.Areas.Admin.Controllers
{
    [Authorize]
    public class DuyetHangKyGuiController : Controller
    {
        private menfashionEntities db = new menfashionEntities();

        // Kiểm tra Admin hoặc nhân viên đã đăng nhập
        private Member GetStaff()
        {
            return Session["infoAdmin"] as Member;
        }

        private bool HasStaffPermission()
        {
            var staff = GetStaff();

            return staff != null &&
                   (staff.roleId == 1 || staff.roleId == 2);
        }

        // Danh sách yêu cầu ký gửi
        // mặc định hiển thị yêu cầu đang chờ duyệt
        public ActionResult Index(int trangThai = 0)
        {
            if (!HasStaffPermission())
                return new HttpStatusCodeResult(403);

            var products = db.Products
                .Where(p => p.IsHangKyGui &&
                            p.TrangThaiKyGui == trangThai)
                .OrderByDescending(p => p.dateCreate)
                .ToList();

            ViewBag.TrangThai = trangThai;

            return View(products);
        }

        // Xem chi tiết yêu cầu
        public ActionResult Details(int id)
        {
            if (!HasStaffPermission())
                return new HttpStatusCodeResult(403);

            var product = db.Products.FirstOrDefault(p =>
                p.productId == id && p.IsHangKyGui);

            if (product == null)
                return HttpNotFound();

            return View(product);
        }

        // Nhân viên/Admin duyệt sản phẩm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(int id)
        {
            var staff = GetStaff();

            if (staff == null ||
                (staff.roleId != 1 && staff.roleId != 2))
                return new HttpStatusCodeResult(403);

            var product = db.Products.FirstOrDefault(p =>
                p.productId == id && p.IsHangKyGui);

            if (product == null)
                return HttpNotFound();

            if (product.TrangThaiKyGui != 0)
            {
                TempData["Error"] =
                    "Yêu cầu này đã được xử lý trước đó.";

                return RedirectToAction("Index");
            }

            product.TrangThaiKyGui = 1;
            product.status = true;
            product.NgayDuyet = DateTime.Now;
            product.NguoiDuyet = staff.userName;
            product.LyDoTuChoi = null;

            db.SaveChanges();

            TempData["Success"] =
                "Đã duyệt sản phẩm ký gửi thành công.";

            return RedirectToAction("Index");
        }

        // Nhân viên/Admin từ chối sản phẩm


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reject(int id, string lyDoTuChoi)
        {
            var staff = GetStaff();

            if (staff == null ||
                (staff.roleId != 1 && staff.roleId != 2))
                return new HttpStatusCodeResult(403);

            var product = db.Products.FirstOrDefault(p =>
                p.productId == id && p.IsHangKyGui);

            if (product == null)
                return HttpNotFound();

            if (product.TrangThaiKyGui != 0)
            {
                TempData["Error"] = "Yêu cầu này đã được xử lý trước đó.";
                return RedirectToAction("Index");
            }

            // Loại bỏ nội dung HTML từ TinyMCE
            lyDoTuChoi = lyDoTuChoi ?? "";

            lyDoTuChoi = Regex.Replace(
                lyDoTuChoi,
                @"<script\b[^>]*>.*?</script>",
                "",
                RegexOptions.IgnoreCase | RegexOptions.Singleline
            );

            lyDoTuChoi = Regex.Replace(lyDoTuChoi, "<[^>]*>", "");

            // Giải mã các ký tự HTML như &aacute;
            lyDoTuChoi = HttpUtility.HtmlDecode(lyDoTuChoi).Trim();

            if (string.IsNullOrWhiteSpace(lyDoTuChoi))
            {
                TempData["Error"] = "Vui lòng nhập lý do từ chối.";
                return RedirectToAction("Details", new { id = id });
            }

            try
            {
                product.TrangThaiKyGui = 2;
                product.status = false;
                product.LyDoTuChoi = lyDoTuChoi;
                product.NgayDuyet = DateTime.Now;
                product.NguoiDuyet = staff.userName;

                db.SaveChanges();

                TempData["Success"] = "Đã từ chối yêu cầu ký gửi.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi khi từ chối: " + ex.Message;
                return RedirectToAction("Details", new { id = id });
            }
        }



        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}