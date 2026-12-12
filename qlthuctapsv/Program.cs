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

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

if (FirebaseApp.DefaultInstance == null)
{
    string? firebaseJson = Environment.GetEnvironmentVariable("FIREBASE_CREDENTIALS");
    GoogleCredential firebaseCredential;

    if (!string.IsNullOrWhiteSpace(firebaseJson))
    {
        firebaseCredential = GoogleCredential.FromJson(firebaseJson);
    }
    else
    {
        string firebaseKeyPath = builder.Environment.IsDevelopment()
            ? Path.Combine(builder.Environment.ContentRootPath, "Firebase", "serviceAccountKey.json")
            : "/etc/secrets/serviceAccountKey.json";

        if (!File.Exists(firebaseKeyPath))
            throw new FileNotFoundException("Không tìm thấy file khóa Firebase: " + firebaseKeyPath);

        firebaseCredential = GoogleCredential.FromFile(firebaseKeyPath);
    }

    FirebaseApp.Create(new AppOptions { Credential = firebaseCredential });
}

builder.Services.AddSingleton<FirebaseNotificationService>();
builder.Services.AddScoped<taiKhoanSinhVienDBHandle>();
builder.Services.AddScoped<XacThucSinhVienDBHandle>();
builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddAuthorization();

builder.Services.Configure<RazorViewEngineOptions>(options =>
{
    options.ViewLocationExpanders.Add(new ViewLocationByNamespace());
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

var contentTypeProvider = new FileExtensionContentTypeProvider();

contentTypeProvider.Mappings[".doc"] = "application/msword";
contentTypeProvider.Mappings[".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
contentTypeProvider.Mappings[".pdf"] = "application/pdf";
contentTypeProvider.Mappings[".jpg"] = "image/jpeg";
contentTypeProvider.Mappings[".jpeg"] = "image/jpeg";
contentTypeProvider.Mappings[".png"] = "image/png";
contentTypeProvider.Mappings[".webp"] = "image/webp";

app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = contentTypeProvider });

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute("root_home", "", new { controller = "TaiKhoanCongTy", action = "DangNhap" });

app.MapControllerRoute("congty_homepage", "congty", new { controller = "trangChuCongTy", action = "Index" });

app.MapControllerRoute("congty_login", "taiKhoanCongTy/dang-nhap", new { controller = "TaiKhoanCongTy", action = "DangNhap" });

app.MapControllerRoute("congty_logout", "taiKhoanCongTy/dang-xuat", new { controller = "TaiKhoanCongTy", action = "DangXuat" });

app.MapControllerRoute("congty_register", "taiKhoanCongTy/dang-ky", new { controller = "TaiKhoanCongTy", action = "DangKy" });

app.MapControllerRoute("congty_capnhat", "congty/cap-nhat-thong-tin", new { controller = "capNhatThongTinCongTy", action = "Index" });

app.MapControllerRoute("danh_muc_vi_tri", "danhMucViTri", new { controller = "danhMucViTri", action = "Index" });

app.MapControllerRoute("thong_tin_tuyen_dung", "congty/tuyendung/dang-tuyen-dung", new { controller = "thongTinTuyenDung", action = "Index" });

app.MapControllerRoute("admin_login", "admin/dang-nhap", new { controller = "TaiKhoanAdmin", action = "DangNhap" });

app.MapControllerRoute("admin_logout", "admin/dang-xuat", new { controller = "TaiKhoanAdmin", action = "DangXuat" });

app.MapControllerRoute("giaovien_login", "giaovien", new { controller = "taiKhoanGiaoVien", action = "DangNhap" });

app.MapControllerRoute("giaovien_logout", "giaovien/dang-xuat", new { controller = "taiKhoanGiaoVien", action = "DangXuat" });

app.MapControllerRoute("giaovien_homepage", "giaovien/trang-chu", new { controller = "trangChuGiaoVien", action = "Index" });

app.MapControllerRoute("giaovien_khoa", "giaovien/khoa/{action=Index}/{id?}", new { controller = "khoa" });

app.MapControllerRoute("giaovien_nganh", "giaovien/nganh/{action=Index}/{id?}", new { controller = "nganh" });

app.MapControllerRoute("giaovien_lop", "giaovien/lop/{action=Index}/{id?}", new { controller = "lop" });

app.MapControllerRoute("giaovien_sinhvien", "giaovien/sinh-vien/{action=Index}/{id?}", new { controller = "XacThucSinhVienGiaoVien" });

app.MapControllerRoute("giaovien_xacthuc", "giaovien/xac-thuc-sinh-vien/{action=Index}/{id?}", new { controller = "XacThucSinhVienGiaoVien" });

app.MapControllers();

app.MapControllerRoute("default", "{controller}/{action}/{id?}");

app.Run();