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
        public async Task<ActionResult<PagedResult<VideoFileDto>>> GetVideoList(bool? isPopular,
                     [FromQuery] int pageNum)          // 👈 only page number is client-supplied
        {
            const int pageSize = 10;              // 👈 fixed page size

            try
            {
                // ------------------------------------------------------------------
                // 1.  List objects from Spaces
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
                // 2.  Filter by DB entries
                // ------------------------------------------------------------------
                var allowed = isPopular == true ? await _context.Items.Where(W => W.IsPopular == true).OrderByDescending(O => O.UploadedDate)
                                            .Select(i => i.FileName)
                                            .ToListAsync() : await _context.Items.OrderByDescending(O => O.UploadedDate)
                                            .Select(i => i.FileName)
                                            .ToListAsync();

                var merged = s3Objects
                    .Where(o => IsVideo(o.Key))
                    .Where(o => allowed.Contains(Path.GetFileName(o.Key)))
                    .Select(o =>
                    {
                        var fileName = Path.GetFileName(o.Key);
                        var item = _context.Items.FirstOrDefault(i => i.FileName == fileName);

                        return new VideoFileDto
                        {
                            Key = o.Key,
                            FileName = fileName,
                            Url = $"{_opt.Endpoint}/{o.Key}",
                            SizeBytes = o.Size ?? 0,
                            LastModified = o.LastModified ?? DateTime.MinValue,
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
                    .OrderBy(v => v.FileName)
                    .ToList();

                // ---------------- 3. Pagination ----------------
                int totalItems = merged.Count;               // 6 videos
                int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize); // 1

                // Keep pageNum ≥ 1, but do NOT clamp it down to totalPages
                pageNum = pageNum < 1 ? 1 : pageNum;

                // pageNum = 2  →  skip = 10, take = 10  →  empty list
                var pagedData = merged
                    .Skip((pageNum - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                // -------------- 4. Build result ---------------
                var result = new PagedResult<VideoFileDto>
                {
                    PageInfo = new PageInfo
                    {
                        pageNum = pageNum,        // stays 2
                        pageCount = pageSize,       // 10
                        totalCount = totalItems      // 6
                    },
                    Data = pagedData                // empty when pageNum > totalPages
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
