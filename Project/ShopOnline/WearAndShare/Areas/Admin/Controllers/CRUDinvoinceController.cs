using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using WearAndShare.Models;
using System.IO;
using PagedList;
using PagedList.Mvc;
using Rotativa;

namespace WearAndShare.Areas.Admin.Controllers
{
    [Authorize]
    public class CRUDinvoinceController : Controller
    {
        menfashionEntities db = new menfashionEntities();
        public ActionResult Index(int? page)
        {
            var pageNumber = page ?? 1;
            var pageSize = 10;
            var orderlist = db.Invoinces.OrderByDescending(model => model.dateOrder).Include(model => model.Member).Include(model => model.Customer).ToPagedList(pageNumber, pageSize);
            return View(orderlist);
        }
        public ActionResult InvoinceDetail(string invoinceNo)
        {

            var infor = db.Invoinces.Where(model => model.invoinceNo == invoinceNo).Include(model => model.Customer).Include(model => model.Member).FirstOrDefault();
            Session["information"] = infor;
            ViewBag.invoinceNo = invoinceNo;
            var detail = db.InvoinceDetails.Where(model => model.invoinceNo == invoinceNo).Include(model => model.Product).ToList();
            return View(detail);
        }
        public ActionResult Delete(string id)
        {
            List<InvoinceDetail> ctdh = db.InvoinceDetails.Where(model => model.invoinceNo == id).ToList();
            foreach (var i in ctdh)
            {
                db.InvoinceDetails.Remove(i);
            }
            db.SaveChanges();
            Invoince invoince = db.Invoinces.Find(id);
            db.Invoinces.Remove(invoince);
            TempData["DeleteOrder"] = "Successfully delete!";
            db.SaveChanges();
            return RedirectToAction("Index");
        }
        public ActionResult DeliverySuccess(string id)
        {
            var invoince = db.Invoinces.Find(id);

            if (invoince == null)
                return HttpNotFound();

            if (invoince.deliveryStatus == true)
            {
                TempData["Delivery"] = "Đơn hàng đã được xác nhận giao thành công.";
                return RedirectToAction("Index");
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    invoince.deliveryDate = DateTime.Now;
                    invoince.deliveryStatus = true;

                    var details = db.InvoinceDetails
                        .Include(x => x.Product)
                        .Where(x => x.invoinceNo == id)
                        .ToList();

                    foreach (var detail in details)
                    {
                        var product = detail.Product;

                        // Chỉ tính tiền cho sản phẩm ký gửi
                        if (product == null || product.IsHangKyGui != true)
                            continue;

                        // Tránh tạo khoản thanh toán trùng
                        bool existed = db.ThanhToanKyGui.Any(x =>
                            x.invoinceNo == id &&
                            x.productId == product.productId);

                        if (existed)
                            continue;

                        decimal tienBan = Convert.ToDecimal(
                            detail.totalPrice ?? 0);

                        decimal tienChietKhau;

                        if (product.PhuongThucChietKhau == 0)
                        {
                            // Chiết khấu theo phần trăm
                            tienChietKhau = tienBan *
                                Convert.ToDecimal(product.GiaTriChietKhau) / 100;
                        }
                        else
                        {
                            // Chiết khấu số tiền cố định
                            tienChietKhau =
                                Convert.ToDecimal(product.GiaTriChietKhau)
                                * Convert.ToDecimal(detail.quanlityProduct ?? 1);
                        }

                        if (tienChietKhau > tienBan)
                            tienChietKhau = tienBan;

                        decimal tienNhan = tienBan - tienChietKhau;

                        var thanhToan = new ThanhToanKyGui
                        {
                            productId = product.productId,
                            invoinceNo = id,
                            userName = product.userName,
                            SoTienBan = tienBan,
                            TienChietKhau = tienChietKhau,
                            SoTienNguoiGuiNhan = tienNhan,
                            NgayTao = DateTime.Now,
                            TrangThai = 0
                        };

                        db.ThanhToanKyGui.Add(thanhToan);
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["Delivery"] =
                        "Giao hàng thành công! Đã ghi nhận tiền phải trả cho người ký gửi.";
                }
                catch (Exception)
                {
                    transaction.Rollback();
                    TempData["Delivery"] =
                        "Có lỗi khi cập nhật trạng thái giao hàng.";
                }
            }

            return RedirectToAction("Index");
        }

        public ActionResult ExportPDF()
        {
            return new Rotativa.ActionAsPdf("InvoinceDetail");
        }
        // Danh sách thanh toán hàng ký gửi
        public ActionResult ThanhToanKyGui()
        {
            var list = db.ThanhToanKyGui
                .OrderByDescending(x => x.NgayTao)
                .ToList();

            ViewBag.TongTienPhaiTra =
                list.Sum(x => x.SoTienNguoiGuiNhan);

            ViewBag.TongTienDaTra =
                list.Where(x => x.TrangThai == 1)
                    .Sum(x => x.SoTienNguoiGuiNhan);

            ViewBag.TongTienChuaTra =
                list.Where(x => x.TrangThai == 0)
                    .Sum(x => x.SoTienNguoiGuiNhan);

            return View(list);
        }

        // Xác nhận đã thanh toán
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanThanhToan(int id)
        {
            var item = db.ThanhToanKyGui.Find(id);

            if (item == null)
                return HttpNotFound();

            if (item.TrangThai == 1)
            {
                TempData["PaymentMessage"] =
                    "Khoản thanh toán này đã được xác nhận trước đó.";

                return RedirectToAction("ThanhToanKyGui");
            }

            var nhanVien = Session["infoAdmin"] as Member;

            if (nhanVien == null)
                return RedirectToAction("Index");

            item.TrangThai = 1;
            item.NgayThanhToan = DateTime.Now;
            item.NguoiThanhToan = nhanVien.userName;

            db.SaveChanges();

            TempData["PaymentMessage"] =
                "Xác nhận thanh toán thành công!";

            return RedirectToAction("ThanhToanKyGui");
        }
    }
}