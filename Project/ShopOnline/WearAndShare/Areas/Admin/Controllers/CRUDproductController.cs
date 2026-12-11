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

namespace WearAndShare.Areas.Admin.Controllers
{
    [Authorize]
    public class CRUDproductController : Controller
    {
        menfashionEntities db = new menfashionEntities();

        public ActionResult Index(int? page, string searching)
        {
            var pageNumber = page ?? 1;
            var pageSize = 10;
            var products = db.Products.Where(model => model.productName.Contains(searching) || searching == null).OrderByDescending(model => model.dateCreate).Include(model => model.Member).Include(model => model.ProductCategory).ToPagedList(pageNumber, pageSize);
            return View(products);
        }

        //CREATE
        [HttpGet]
        [ValidateInput(false)]
        public ActionResult Create()
        {
            ViewBag.categoryId = new SelectList(db.ProductCategories, "categoryId", "categoryName");
            return View();
        }

        private string SaveProductImage(HttpPostedFileBase uploadFile, out string errorMessage, out string savedPhysicalPath)
        {
            errorMessage = null;
            savedPhysicalPath = null;
            string extension = (Path.GetExtension(uploadFile.FileName) ?? "").ToLower();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                errorMessage = "Invalid File Type";
                return null;
            }

            var baseName = Path.GetFileNameWithoutExtension(uploadFile.FileName) ?? "product";
            var safeBaseName = System.Text.RegularExpressions.Regex.Replace(baseName, @"[^a-zA-Z0-9_-]", "_");
            var fileName = safeBaseName + "_" + Guid.NewGuid().ToString("N").Substring(0, 8) + extension;
            var uploadDir = Server.MapPath("~/Content/img/product");
            Directory.CreateDirectory(uploadDir);
            savedPhysicalPath = Path.Combine(uploadDir, fileName);
            return "~/Content/img/product/" + fileName;
        }

        [HttpPost, ValidateInput(false)]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Product product, HttpPostedFileBase uploadFile)
        {
            try
            {
                ViewBag.categoryId = new SelectList(db.ProductCategories, "categoryId", "categoryName", product.categoryId);

                var productName = (product.productName ?? "").Trim();
                // Lấy tên sản phẩm để kiểm tra có trùng k
                var check = db.Products.SingleOrDefault(model => model.productName == productName);
                // Xử lí ảnh
                if (uploadFile == null || uploadFile.ContentLength <= 0)
                {
                    ModelState.AddModelError("", "Vui lòng chọn ảnh sản phẩm.");
                    return View(product);
                }

                string imageError;
                string path;
                var relativeImagePath = SaveProductImage(uploadFile, out imageError, out path);
                if (relativeImagePath == null)
                {
                    ModelState.AddModelError("", imageError);
                }
                else
                {
                    if (check != null)
                    {
                        ModelState.AddModelError("", "Product name already exists");
                    }
                    else
                    {
                        if (product.discount >= 100)
                        {
                            ModelState.AddModelError("", "Discount  percent must less than 100.");
                        }
                        else
                        {
                            product.productName = productName;
                            product.brand = (product.brand ?? "").Trim();
                            product.image = relativeImagePath;
                            product.userName = Session["userNameAdmin"].ToString();
                            product.dateCreate = DateTime.Now;
                            product.status = true;

                            if (product.IsHangKyGui == true)
                            {
                                if (string.IsNullOrEmpty(product.TenNguoiGui))
                                {
                                    ModelState.AddModelError("", "Người gửi không được để trống !");
                                    TempData["msgCreate"] = "Thêm mới sản phẩm không thành công!";
                                    return View(product);
                                }


                                if (product.GiaTriChietKhau < 0)
                                {
                                    ModelState.AddModelError("", "Giá trị chiết khấu phải lớn hơn 0 !");
                                    TempData["msgCreate"] = "Thêm mới sản phẩm không thành công!";
                                    return View(product);
                                }
                            }

                            db.Products.Add(product);
                            if (db.SaveChanges() > 0)
                            {
                                uploadFile.SaveAs(path);
                                ModelState.Clear();
                                TempData["msgCreate"] = "Successfully create a new product!";
                                return RedirectToAction("Index");
                            }
                        }
                    }

                }
                return View(product);
            }
            catch (Exception ex)
            {
                TempData["msgCreatefailed"] = "Create failed! " + ex.Message;
                return RedirectToAction("Create");
            }
        }

        //EDIT
        [HttpGet]
        public ActionResult Edit(int? id)
        {
            Product product = db.Products.Find(id);
            Session["imgPath"] = product.image;
            ViewBag.categoryId = new SelectList(db.ProductCategories, "categoryId", "categoryName", product.categoryId);
            
            if (db.InvoinceDetails.Any(x => x.productId == product.productId))
            {
                TempData["msgEditFailed"] = "Sản phẩm này đã được bán ra và không thể chỉnh sửa !";
                return RedirectToAction("Index", "CRUDProduct");
            }    

            return View(product);
        }

        [HttpPost, ValidateInput(false)]
        public ActionResult Edit(Product product, HttpPostedFileBase uploadFile, FormCollection collection)
        {
            try
            {
                ViewBag.categoryId = new SelectList(db.ProductCategories, "categoryId", "categoryName", product.categoryId);

                var descriptiontemp = collection["des"];

                if (ModelState.IsValid)
                {
                    var oldImageRelative = (Session["imgPath"] as string) ?? product.image;
                    product.description = descriptiontemp;
                    product.image = oldImageRelative;

                    if (product.IsHangKyGui == true)
                    {
                        if (string.IsNullOrEmpty(product.TenNguoiGui))
                        {
                            ModelState.AddModelError("", "Người gửi không được để trống !");
                            TempData["msgEdit"] = "Sửa thông tin sản phẩm không thành công!";
                            return View(product);
                        }


                        if (product.GiaTriChietKhau < 0)
                        {
                            ModelState.AddModelError("", "Giá trị chiết khấu phải lớn hơn 0 !");
                            TempData["msgEdit"] = "Sửa thông tin sản phẩm không thành công!";
                            return View(product);
                        }
                    }

                    if (uploadFile != null && uploadFile.ContentLength > 0)
                    {
                        string imageError;
                        string path;
                        var relativeImagePath = SaveProductImage(uploadFile, out imageError, out path);
                        if (relativeImagePath == null)
                        {
                            ModelState.AddModelError("", imageError);
                            return View(product);
                        }

                        product.image = relativeImagePath;
                        product.description = descriptiontemp;

                        db.Entry(product).State = EntityState.Modified;
                        string oldImgPath = string.IsNullOrEmpty(oldImageRelative) ? null : Request.MapPath(oldImageRelative);
                        if (db.SaveChanges() > 0)
                        {
                            TempData["msgEdit"] = "Successfully edited product " + product.productName;
                            uploadFile.SaveAs(path);
                            if (!string.IsNullOrEmpty(oldImgPath) &&
                                !string.Equals(oldImgPath, path, StringComparison.OrdinalIgnoreCase) &&
                                System.IO.File.Exists(oldImgPath))
                            {
                                System.IO.File.Delete(oldImgPath);
                            }
                        }
                        return RedirectToAction("Index");
                    }
                    else
                    {
                        product.description = descriptiontemp;
                        product.image = oldImageRelative;
                        db.Entry(product).State = EntityState.Modified;
                        if (db.SaveChanges() > 0)
                        {
                            TempData["msgEdit"] = "Successfully edited product has ID: " + product.productId;
                            return RedirectToAction("index");
                        }
                    }
                }
                return View(product);
            }
            catch(Exception ex)
            {
                TempData["msgEditFailed"] = "Edit failed! " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        //DELETE
        public ActionResult Delete(int? id)
        {
            try
            {
                if (id == null)
                {
                    TempData["msgDelete"] = "Không tìm thấy mã sản phẩm!";
                    return RedirectToAction("Index");
                }

                var checkInvoice = db.InvoinceDetails.FirstOrDefault(model => model.productId == id);
                // Kiểm tra xem với mã Product có tồn tại trong bảng InvoinceDetail không?
                if (checkInvoice != null) // Nếu có giá trị thì xuất thông báo lỗi
                {
                    TempData["msgDelete"] = "Sản phẩm này đã được bán ! Không thể xoá !";
                    return RedirectToAction("Index");
                }

                Product product = db.Products.Find(id);
                if (product == null)
                {
                    TempData["msgDelete"] = "Sản phẩm không tồn tại hoặc đã bị xoá!";
                    return RedirectToAction("Index");
                }

                string imagePath = product.image;
                db.Products.Remove(product);
                db.SaveChanges();

                if (!string.IsNullOrWhiteSpace(imagePath) &&
                    (imagePath.StartsWith("~") || imagePath.StartsWith("/")) &&
                    !db.Products.Any(p => p.image == imagePath))
                {
                    try
                    {
                        string currentImg = Request.MapPath(imagePath);
                        if (System.IO.File.Exists(currentImg))
                        {
                            System.IO.File.Delete(currentImg);
                        }
                    }
                    catch
                    {
                        // Ignore file deletion errors after DB record is removed
                    }
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["msgDelete"] = "Can't delete this! " + ex.Message;
                return RedirectToAction("Index");
            }
        }

    }
}