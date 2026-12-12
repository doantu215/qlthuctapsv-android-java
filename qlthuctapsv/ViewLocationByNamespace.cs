using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Razor;
using System;
using System.Collections.Generic;

namespace qlthuctapsv
{
    public class ViewLocationByNamespace : IViewLocationExpander
    {
        public void PopulateValues(ViewLocationExpanderContext context)
        {
            var descriptor = context.ActionContext.ActionDescriptor as ControllerActionDescriptor;
            context.Values["controllerNamespace"] = descriptor?.ControllerTypeInfo.Namespace ?? "";
            context.Values["controllerName"] = descriptor?.ControllerName ?? "";
        }

        public IEnumerable<string> ExpandViewLocations(
            ViewLocationExpanderContext context,
            IEnumerable<string> viewLocations)
        {
            var ns = context.Values["controllerNamespace"] ?? "";
            var controller = context.Values["controllerName"] ?? "";

            string[] paths = Array.Empty<string>();

            // 1. ADMIN
            if (controller.Equals("TaiKhoanAdmin", StringComparison.OrdinalIgnoreCase)
                || ns.Contains(".admin", StringComparison.OrdinalIgnoreCase))
            {
                paths = new[]
                {
                    "/Views/admin/taikhoan/{0}.cshtml",
                    "/Views/admin/layout/{0}.cshtml",
                    "/Views/admin/{1}/{0}.cshtml",
                    "/Views/admin/{0}.cshtml"
                };
            }
            // 2. GIÁO VIÊN - THÔNG TIN TRƯỜNG
            else if (ns.Contains(".giaovien.thongtintruong", StringComparison.OrdinalIgnoreCase))
            {
                paths = new[]
                {
                    "/Views/giaovien/thongtintruong/{0}.cshtml",
                    "/Views/giaovien/thongtintruong/{1}/{0}.cshtml",
                    "/Views/giaovien/{1}/{0}.cshtml",
                    "/Views/giaovien/{0}.cshtml"
                };
            }
            // 3. GIÁO VIÊN - XÁC THỰC SINH VIÊN
            else if (controller.Equals("taiKhoanGiaoVien", StringComparison.OrdinalIgnoreCase)
                || controller.Equals("XacThucSinhVienGiaoVien", StringComparison.OrdinalIgnoreCase)
                || ns.Contains(".giaovien", StringComparison.OrdinalIgnoreCase))
            {
                paths = new[]
                {
                    "/Views/giaovien/xacthuc/{0}.cshtml",
                    "/Views/giaovien/taikhoan/{0}.cshtml",
                    "/Views/giaovien/layout/{0}.cshtml",
                    "/Views/giaovien/{1}/{0}.cshtml",
                    "/Views/giaovien/{0}.cshtml"
                };
            }
            // 4. NHÂN VIÊN THỰC TẬP
            else if (controller.Equals("nhanVienThucTap", StringComparison.OrdinalIgnoreCase)
                || ns.Contains(".congty.nhanvienthuctap", StringComparison.OrdinalIgnoreCase))
            {
                paths = new[]
                {
                    "/Views/congty/nhanvienthuctap/{0}.cshtml",
                    "/Views/congty/{1}/{0}.cshtml",
                    "/Views/congty/{0}.cshtml"
                };
            }
            // 5. NHIỆM VỤ
            else if (controller.Equals("nhiemVu", StringComparison.OrdinalIgnoreCase)
                || ns.Contains(".congty.nhiemvu", StringComparison.OrdinalIgnoreCase))
            {
                paths = new[]
                {
                    "/Views/congty/nhiemvu/{0}.cshtml",
                    "/Views/congty/nhiemvu/{1}/{0}.cshtml",
                    "/Views/congty/layout/{0}.cshtml",
                    "/Views/congty/{0}.cshtml"
                };
            }
            // 6. CÔNG TY
            else if (controller.Equals("TaiKhoanCongTy", StringComparison.OrdinalIgnoreCase)
                || ns.Contains(".congty", StringComparison.OrdinalIgnoreCase))
            {
                paths = new[]
                {
                    "/Views/congty/hoso/{0}.cshtml",
                    "/Views/congty/taikhoan/{0}.cshtml",
                    "/Views/congty/layout/{0}.cshtml",
                    "/Views/congty/tuyendung/{0}.cshtml",
                    "/Views/congty/{1}/{0}.cshtml",
                    "/Views/congty/{0}.cshtml"
                };
            }

            foreach (var path in paths)
                yield return path;

            foreach (var location in viewLocations)
                yield return location;
        }
    }
}