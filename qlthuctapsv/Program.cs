
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.StaticFiles;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using qlthuctapsv;
using qlthuctapsv.Services;
using qlthuctapsv.Models.sinhvien.taikhoan;
using qlthuctapsv.Models.giaovien.xacthuc;
using System;
using System.Globalization;
using System.IO;

// ==========================================
// CẤU HÌNH CULTURE
// ==========================================
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

// ==========================================
// KHỞI TẠO APPLICATION
// ==========================================
var builder = WebApplication.CreateBuilder(args);

// ==========================================
// CẤU HÌNH FIREBASE
// ==========================================
string firebaseKeyPath;

if (builder.Environment.IsDevelopment())
{
    // Chạy Local
    firebaseKeyPath = Path.Combine(
        builder.Environment.ContentRootPath,
        "Firebase",
        "serviceAccountKey.json"
    );
}
else
{
    // Chạy trên Render
    firebaseKeyPath = "/etc/secrets/serviceAccountKey.json";
}

if (!File.Exists(firebaseKeyPath))
{
    throw new FileNotFoundException(
        "Không tìm thấy file khóa Firebase: " + firebaseKeyPath
    );
}

if (FirebaseApp.DefaultInstance == null)
{
    GoogleCredential firebaseCredential =
        GoogleCredential.FromFile(firebaseKeyPath);

    FirebaseApp.Create(new AppOptions
    {
        Credential = firebaseCredential
    });
}

// ==========================================
// ĐĂNG KÝ SERVICES
// ==========================================
builder.Services.AddSingleton<FirebaseNotificationService>();

builder.Services.AddScoped<taiKhoanSinhVienDBHandle>();
builder.Services.AddScoped<XacThucSinhVienDBHandle>();

builder.Services.AddControllersWithViews();

// ==========================================
// SESSION
// ==========================================
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddAuthorization();

// ==========================================
// RAZOR VIEW ENGINE
// ==========================================
builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.ViewLocationExpanders.Add(
        new ViewLocationByNamespace()
    );
});

// ==========================================
// BUILD APPLICATION
// ==========================================
var app = builder.Build();

// ==========================================
// MIDDLEWARE
// ==========================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// ==========================================
// CONTENT TYPE
// ==========================================
var contentTypeProvider = new FileExtensionContentTypeProvider();

contentTypeProvider.Mappings[".doc"] = "application/msword";

contentTypeProvider.Mappings[".docx"] =
    "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

contentTypeProvider.Mappings[".pdf"] = "application/pdf";

contentTypeProvider.Mappings[".jpg"] = "image/jpeg";

contentTypeProvider.Mappings[".jpeg"] = "image/jpeg";

contentTypeProvider.Mappings[".png"] = "image/png";

contentTypeProvider.Mappings[".webp"] = "image/webp";

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider
});

// ==========================================
// ROUTING + SESSION
// ==========================================
app.UseRouting();

app.UseSession();

app.UseAuthorization();

// ==========================================
// CẤU HÌNH ROUTE
// ==========================================

app.MapControllerRoute(
    "root_home",
    "",
    new
    {
        controller = "TaiKhoanCongTy",
        action = "DangNhap"
    }
);

app.MapControllerRoute(
    "congty_homepage",
    "congty",
    new
    {
        controller = "trangChuCongTy",
        action = "Index"
    }
);

app.MapControllerRoute(
    "congty_login",
    "taiKhoanCongTy/dang-nhap",
    new
    {
        controller = "TaiKhoanCongTy",
        action = "DangNhap"
    }
);

app.MapControllerRoute(
    "congty_logout",
    "taiKhoanCongTy/dang-xuat",
    new
    {
        controller = "TaiKhoanCongTy",
        action = "DangXuat"
    }
);

app.MapControllerRoute(
    "congty_register",
    "taiKhoanCongTy/dang-ky",
    new
    {
        controller = "TaiKhoanCongTy",
        action = "DangKy"
    }
);

app.MapControllerRoute(
    "congty_capnhat",
    "congty/cap-nhat-thong-tin",
    new
    {
        controller = "capNhatThongTinCongTy",
        action = "Index"
    }
);

app.MapControllerRoute(
    "danh_muc_vi_tri",
    "danhMucViTri",
    new
    {
        controller = "danhMucViTri",
        action = "Index"
    }
);

app.MapControllerRoute(
    "thong_tin_tuyen_dung",
    "congty/tuyendung/dang-tuyen-dung",
    new
    {
        controller = "thongTinTuyenDung",
        action = "Index"
    }
);

// ==========================================
// ADMIN
// ==========================================
app.MapControllerRoute(
    "admin_login",
    "admin/dang-nhap",
    new
    {
        controller = "TaiKhoanAdmin",
        action = "DangNhap"
    }
);

app.MapControllerRoute(
    "admin_logout",
    "admin/dang-xuat",
    new
    {
        controller = "TaiKhoanAdmin",
        action = "DangXuat"
    }
);

// ==========================================
// GIÁO VIÊN
// ==========================================
app.MapControllerRoute(
    "giaovien_login",
    "giaovien",
    new
    {
        controller = "taiKhoanGiaoVien",
        action = "DangNhap"
    }
);

app.MapControllerRoute(
    "giaovien_logout",
    "giaovien/dang-xuat",
    new
    {
        controller = "taiKhoanGiaoVien",
        action = "DangXuat"
    }
);

app.MapControllerRoute(
    "giaovien_homepage",
    "giaovien/trang-chu",
    new
    {
        controller = "trangChuGiaoVien",
        action = "Index"
    }
);

app.MapControllerRoute(
    "giaovien_khoa",
    "giaovien/khoa/{action=Index}/{id?}",
    new
    {
        controller = "khoa"
    }
);

app.MapControllerRoute(
    "giaovien_nganh",
    "giaovien/nganh/{action=Index}/{id?}",
    new
    {
        controller = "nganh"
    }
);

app.MapControllerRoute(
    "giaovien_lop",
    "giaovien/lop/{action=Index}/{id?}",
    new
    {
        controller = "lop"
    }
);

// ==========================================
// XÁC THỰC SINH VIÊN (GIÁO VIÊN)
// ==========================================
app.MapControllerRoute(
    "giaovien_sinhvien",
    "giaovien/sinh-vien/{action=Index}/{id?}",
    new
    {
        controller = "XacThucSinhVienGiaoVien"
    }
);

app.MapControllerRoute(
    "giaovien_xacthuc",
    "giaovien/xac-thuc-sinh-vien/{action=Index}/{id?}",
    new
    {
        controller = "XacThucSinhVienGiaoVien"
    }
);

// ==========================================
// ROUTE MẶC ĐỊNH
// ==========================================
app.MapControllers();

app.MapControllerRoute(
    "default",
    "{controller}/{action}/{id?}"
);

// ==========================================
// RUN APPLICATION
// ==========================================
app.Run();
