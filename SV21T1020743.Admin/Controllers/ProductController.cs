using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV21T1020743.BusinessLayers;
using SV21T1020743.Models.Catalog;

namespace SV21T1020743.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến mặt hàng
    /// </summary>
    [Authorize]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        /// <summary>
        /// Hiển thị form tìm kiếm với điều kiện được khôi phục từ session
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả về kết quả dạng partial (không có layout)
        /// </summary>
        /// <param name="input">Điều kiện tìm kiếm và phân trang</param>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        /// <summary>
        /// Hiển thị chi tiết mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng</param>
        public async Task<IActionResult> Detail(int id)
        {
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Bổ sung mặt hàng mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";
            var model = new Product()
            {
                ProductID = 0,
                IsSelling = true
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Cập nhật thông tin mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần cập nhật</param>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Lưu thông tin mặt hàng (thêm mới hoặc cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật thông tin mặt hàng";

                // Validation
                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");

                if (string.IsNullOrWhiteSpace(data.Unit))
                    ModelState.AddModelError(nameof(data.Unit), "Vui lòng nhập đơn vị tính");

                if (data.CategoryID == 0 || data.CategoryID == null)
                    ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

                if (data.SupplierID == 0 || data.SupplierID == null)
                    ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

                if (data.Price <= 0)
                    ModelState.AddModelError(nameof(data.Price), "Giá mặt hàng phải lớn hơn 0");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // Xử lý upload ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                // Tiền xử lý dữ liệu
                //if (string.IsNullOrEmpty(data.ProductDescription)) data.ProductDescription = "";
                //if (string.IsNullOrEmpty(data.Photo)) data.Photo = "nophoto.png";
                // Nếu là thêm mới mà KHÔNG chọn ảnh, hãy để trống hoặc một file no-image cố định
                if (string.IsNullOrEmpty(data.Photo))
                    data.Photo = "nophoto.png";
                // Save
                if (data.ProductID == 0)
                {
                    await CatalogDataService.AddProductAsync(data);
                }
                else
                {
                    await CatalogDataService.UpdateProductAsync(data);
                }

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa mặt hàng (hiển thị trang xác nhận xóa)
        /// </summary>
        /// <param name="id">Mã mặt hàng cần xóa</param>
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string dummy = "")
        {
            await CatalogDataService.DeleteProductAsync(id);
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Hiển thị danh sách thuộc tính của mặt hàng
        /// </summary>
        public IActionResult ListAttribute(int id)
        {
            return View("ListAttributes");
        }

        /// <summary>
        /// Bổ sung thuộc tính mới cho mặt hàng
        /// </summary>
        public IActionResult CreateAttribute(int id)
        {
            return View("EditAttribute");
        }

        /// <summary>
        /// Cập nhật thuộc tính của mặt hàng
        /// </summary>
        public IActionResult EditAttribute(int id, int attributeId)
        {
            return View();
        }

        /// <summary>
        /// Xóa thuộc tính của mặt hàng
        /// </summary>
        public IActionResult DeleteAttribute(int id, int attributeId)
        {
            return RedirectToAction("ListAttribute", new { id });
        }

        /// <summary>
        /// Hiển thị danh sách hình ảnh của mặt hàng
        /// </summary>
        public IActionResult ListPhoto(int id)
        {
            return View("ListPhotos");
        }

        /// <summary>
        /// Bổ sung hình ảnh mới cho mặt hàng
        /// </summary>
        public IActionResult CreatePhoto(int id)
        {
            return View("EditPhoto");
        }

        /// <summary>
        /// Cập nhật hình ảnh của mặt hàng
        /// </summary>
        public IActionResult EditPhoto(int id, int photoId)
        {
            return View();
        }

        /// <summary>
        /// Xóa hình ảnh của mặt hàng
        /// </summary>
        public IActionResult DeletePhoto(int id, int photoId)
        {
            return RedirectToAction("ListPhoto", new { id });
        }
    }
}
