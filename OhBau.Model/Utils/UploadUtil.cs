using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using OhBau.Model.Enum;
using OhBau.Model.Payload.Request.Upload;

namespace OhBau.Model.Utils
{
    public static class UploadUtil
    {
        public static async Task<string> SaveImageToRootAsync(IFormFile file, string folderPath)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("File is empty.");

            var rootPath = Directory.GetCurrentDirectory();
            var basePath = Path.Combine(rootPath, "wwwroot", "OhBauFile");

            var fullFolderPath = Path.Combine(basePath, folderPath);

            if (!Directory.Exists(fullFolderPath))
                Directory.CreateDirectory(fullFolderPath);

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var fullPath = Path.Combine(fullFolderPath, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var relativePath = Path.Combine("OhBauFile", folderPath, fileName).Replace("\\", "/");
            return relativePath;
        }

        public static string GetFolderPath(FolderPathEnum folder)
        {
            return folder switch
            {
                FolderPathEnum.Images => "Images",
                FolderPathEnum.Video => "Video",
                _ => throw new ArgumentOutOfRangeException(nameof(folder), folder, null)
            };
        }
    }
}
