using Amazon.S3.Model;
using Amazon.S3;
using Microsoft.AspNetCore.Mvc;
using TTMaryWebAPI.Model;
using Microsoft.Extensions.Options;
using TTMaryWebAPI.Data;
using Microsoft.EntityFrameworkCore;

namespace TTMaryWebAPI.Controllers
{
    public class VideosController : ControllerBase
    {
        private readonly ISpacesService _spaces;
        private readonly SpacesOptions _opt;
        private readonly ApplicationDbContext _context;
        public VideosController(IOptions<SpacesOptions> options, ISpacesService spaces, ApplicationDbContext context)
        {
            _spaces = spaces;
            _opt = options.Value;
            _context = context;
        }

        /// <summary>Returns every video + metadata from DigitalOcean Spaces.</summary>
        //[HttpGet("GetVideoList")]
        //public async Task<ActionResult<IEnumerable<VideoFileDto>>> GetVideoList()
        //{
        //    var videos = await _spaces.ListVideosAsync();
        //    return Ok(videos);
        //}

        [HttpGet("GetVideoList")]
        public async Task<ActionResult<PagedResult<VideoFileDto>>> GetVideoList(bool? isPopular, [FromQuery] int pageNum)
        {
            const int pageSize = 10;

            try
            {
                // ------------------------------------------------------------------
                // 1. List all objects from DigitalOcean Spaces
                // ------------------------------------------------------------------
                using var client = new AmazonS3Client(
                    _opt.SpacesAccessKey,
                    _opt.SpacesSecretKey,
                    new AmazonS3Config
                    {
                        ServiceURL = $"https://{_opt.Region}.digitaloceanspaces.com",
                        ForcePathStyle = false,
                        DisableS3ExpressSessionAuth = true
                    });

                var resp = await client.ListObjectsV2Async(new ListObjectsV2Request
                {
                    BucketName = _opt.SpaceName
                });

                var s3Objects = resp.S3Objects ?? new List<S3Object>();

                // ------------------------------------------------------------------
                // 2. Get allowed videos from DB
                // ------------------------------------------------------------------
                var allowedQuery = _context.Items
                    .OrderByDescending(o => o.UploadedDate)
                    .AsQueryable();

                if (isPopular == true)
                    allowedQuery = allowedQuery.Where(w => w.IsPopular == true);

                var allowedItems = await allowedQuery.ToListAsync();
                var allowedFileNames = allowedItems.Select(i => i.FileName).ToList();

                // ------------------------------------------------------------------
                // 3. Merge S3 + DB
                // ------------------------------------------------------------------
                var merged = s3Objects
                 .Where(o => IsVideo(o.Key))
                 .Where(o => allowedFileNames.Contains(Path.GetFileName(o.Key)))
                 .Select(o =>
                 {
                     var fileName = Path.GetFileName(o.Key);
                     var item = allowedItems.FirstOrDefault(i => i.FileName == fileName);

                     return new VideoFileDto
                     {
                         Key = o.Key,
                         FileName = fileName,
                         Url = $"{_opt.Endpoint}/{o.Key}",
                         SizeBytes = o.Size ?? 0,
                         LastModified = o.LastModified ?? DateTime.MinValue,
                         UploadedDate = item?.UploadedDate,
                         ItemId = item?.Id,
                         Type = item?.Type,
                         Price = item?.Amount,
                         Description = item?.Description,
                         Tags = item?.Tags,
                         Category = item?.Category,
                         Title = item?.Title,
                         Visibility = item?.Visibility
                     };
                 })
                 .OrderByDescending(v => v.UploadedDate ?? DateTime.MinValue)
                 .ToList();

                // ------------------------------------------------------------------
                // 4. Attach SubVideos for each parent video
                // ------------------------------------------------------------------
                var parentIds = merged
                    .Where(v => v.ItemId.HasValue)
                    .Select(v => v.ItemId.Value)
                    .ToList();

                var subVideos = await _context.SubItems
                    .Where(s => parentIds.Contains(s.ParentItemId))
                    .ToListAsync();

                foreach (var video in merged)
                {
                    if (video.ItemId.HasValue)
                    {
                        //var subs = subVideos
                        //    .Where(s => s.ParentItemId == video.ItemId.Value)
                        //    .Select(s => new SubVideoDto
                        //    {
                        //        Id = s.Id,
                        //        Title = s.Title,
                        //        FileName = s.FileName,
                        //        Url = $"{_opt.Endpoint}/rainbow-storage/{s.Path}"
                        //    })
                        //    .ToList();

                        var subs = subVideos
                            .Where(s => s.ParentItemId == video.ItemId.Value)
                            .OrderBy(s => s.UploadedDate)
                            .Select(s => new SubVideoDto
                            {
                                Id = s.Id,
                                Title = s.Title,
                                FileName = s.FileName,
                                Url = $"{_opt.Endpoint}/rainbow-storage/{s.Path}"
                            })
                            .ToList();

                        video.SubVideos = subs;
                    }
                }

                // ------------------------------------------------------------------
                // 5. Pagination
                // ------------------------------------------------------------------
                int totalItems = merged.Count;
                int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
                pageNum = pageNum < 1 ? 1 : pageNum;

                var pagedData = merged
                    .Skip((pageNum - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                // ------------------------------------------------------------------
                // 6. Return PagedResult
                // ------------------------------------------------------------------
                var result = new PagedResult<VideoFileDto>
                {
                    PageInfo = new PageInfo
                    {
                        pageNum = pageNum,
                        pageCount = totalPages,
                        totalCount = totalItems
                    },
                    Data = pagedData
                };

                return Ok(result);
            }
            catch (AmazonS3Exception ex)
            {
                return StatusCode(500, $"DigitalOcean error: {ex.Message}");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal error: {ex.Message}");
            }
        }


        //[HttpGet("GetVideoList")]
        //public async Task<ActionResult<List<VideoFileDto>>> GetVideoList()
        //{
        //    try
        //    {
        //        var client = new AmazonS3Client(
        //            _opt.SpacesAccessKey,
        //            _opt.SpacesSecretKey,
        //            new AmazonS3Config
        //            {
        //                ServiceURL = "https://sgp1.digitaloceanspaces.com",
        //                ForcePathStyle = true,
        //                DisableS3ExpressSessionAuth = true // 🧠 IMPORTANT for AWSSDK 3.10+
        //            });

        //        var request = new ListObjectsV2Request
        //        {
        //            BucketName = _opt.SpaceName
        //        };

        //        var resp = await client.ListObjectsV2Async(request);

        //        var videoFiles = resp.S3Objects
        //          .Where(o => IsVideo(o.Key))
        //          .Select(o =>
        //          {
        //              //  var thumbKey = Path.ChangeExtension(o.Key, ".jpg");

        //              return new VideoFileDto
        //              {
        //                  Key = o.Key,
        //                  FileName = Path.GetFileName(o.Key),
        //                  Url = $"https://{_opt.SpaceName}.sgp1.digitaloceanspaces.com/{o.Key}",
        //                  SizeBytes = o.Size ?? 0,
        //                  LastModified = o.LastModified ?? DateTime.MinValue
        //              };
        //          })
        //            .ToList();

        //        return Ok(videoFiles);
        //    }
        //    catch (AmazonS3Exception ex)
        //    {
        //        return StatusCode(500, $"DigitalOcean error: {ex.Message}");
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, $"Internal error: {ex.Message}");
        //    }
        //}

        private bool IsVideo(string key)
        {
            var ext = Path.GetExtension(key).ToLowerInvariant();
            return ext is ".mp4" or ".webm" or ".ogg" or ".mov" or ".mkv" or ".avi";
        }
        //public IActionResult Index()
        //{
        //    return View();
        //}
    }
}
