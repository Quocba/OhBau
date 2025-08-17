using Microsoft.AspNetCore.Mvc;
using OhBau.Model.Enum;
using OhBau.Model.Payload.Request.Upload;
using OhBau.Model.Utils;
using OhBau.Service.CloudinaryService;

namespace OhBau.API.Controllers
{
    [ApiController]
    [Route("api/v1/upload")]
    public class UploadController(ICloudinaryService _cloudinaryService, ILogger<UploadController> _logger) : Controller
    {
        [HttpPost("upload")]
        public async Task<IActionResult> UploadFile([FromForm] UploadRequest request)
        {
            if (request.file == null || request.file.Length == 0)
                return BadRequest("File is required.");

            var extension = Path.GetExtension( request.file.FileName).ToLowerInvariant();

            FolderPathEnum folder = extension switch
            {
                ".mp4" => FolderPathEnum.Video,
                ".jpg" or ".jpeg" or ".png" or ".gif" => FolderPathEnum.Images,
                _ => throw new NotSupportedException("Unsupported file type.")
            };

            var folderPath = UploadUtil.GetFolderPath(folder);
            var relativePath = await UploadUtil.SaveImageToRootAsync(request.file, folderPath);

            return Ok(new
            {
                path = relativePath
            });
        }

        //[HttpPost("upload")]
        //public async Task<IActionResult> Upload([FromForm]UploadRequest request)
        //{
        //    try
        //    {
        //        var response = await _cloudinaryService.Upload(request.file);
        //        return StatusCode(int.Parse(response.status),response);
        //    }
        //    catch (Exception ex) { 
            
        //        _logger.LogError("[Upload API] " + ex.Message,ex.StackTrace);
        //        return StatusCode(500,ex.ToString());
        //    }
        //}

        [HttpPost("upload-video")] 
        public async Task<IActionResult> UploadVideo([FromForm]UploadRequest request)
        {
            try
            {
                var response = await _cloudinaryService.UploadVideo(request.file);
                return StatusCode(int.Parse(response.status), response);
            }
            catch (Exception ex)
            {
                _logger.LogError("[Upload Video API] " + ex.Message, ex.StackTrace);
                return StatusCode(500, ex.ToString());
            }
        }
    }
}
