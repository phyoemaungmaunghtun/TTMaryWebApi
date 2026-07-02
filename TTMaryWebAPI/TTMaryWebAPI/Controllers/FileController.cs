using Amazon.S3.Model;
using Amazon.S3;
using Microsoft.AspNetCore.Mvc;
using TTMaryWebAPI.Model;
using Microsoft.Extensions.Options;
using TTMaryWebAPI.Data;
using Microsoft.EntityFrameworkCore;

namespace TTMaryWebAPI.Controllers
{
    public class FileController : ControllerBase
    {
        private readonly ISpacesService _spaces;
        private readonly SpacesOptions _opt;
        private readonly ApplicationDbContext _context;
        public FileController(IOptions<SpacesOptions> options, ISpacesService spaces, ApplicationDbContext context)
        {
            _spaces = spaces;
            _opt = options.Value;
            _context = context;
        }

        [HttpGet("GetEbookList")]
        public async Task<ActionResult<PagedResult<PdfListItemVm>>> GetEbookList(bool? isPopular, [FromQuery] int pageNum = 1)
        {
            const int pageSize = 10;

            try
            {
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

                var dbMap = isPopular == true ?  await _context.Items
                                     .Where(i => i.Type == "Ebook" && i.IsPopular == true).OrderByDescending(O => O.UploadedDate)
                                     .ToDictionaryAsync(i => i.FileName, i => i) :
                                     await _context.Items
                                     .Where(i => i.Type == "Ebook").OrderByDescending(O => O.UploadedDate)
                                     .ToDictionaryAsync(i => i.FileName, i => i);

                //var merged = s3Objects
                //    .Where(o => o.Key.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                //    .Select(o =>
                //    {
                //        var fileName = Path.GetFileName(o.Key);
                //        dbMap.TryGetValue(fileName, out var item);

                //        return new PdfListItemVm
                //        {
                //            Key = o.Key,
                //            FileName = fileName,
                //            Url = $"https://{_opt.SpaceName}.sgp1.digitaloceanspaces.com/{o.Key}",
                //            Title = item?.Title,
                //            Author = item?.Author,
                //            Publisher = item?.Publisher,
                //            PublicationDate = item?.PublicationDate,
                //            Amount = item?.Amount
                //        };
                //    })
                //    .OrderBy(e => e.Title ?? e.FileName)
                //    .ToList();

                var merged = s3Objects
                            .Where(o => o.Key.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                            .Where(o => o.Key.StartsWith("rainbow-storage/Ebook/Main/", StringComparison.OrdinalIgnoreCase))
                            .Where(o => dbMap.ContainsKey(Path.GetFileName(o.Key))) // ⬅️ filter: must exist in DB
                            .Select(o =>
                            {
                                var fileName = Path.GetFileName(o.Key);
                                var item = dbMap[fileName];

                                return new PdfListItemVm
                                {
                                    Key = o.Key,
                                    FileName = fileName,
                                    Url = $"https://{_opt.SpaceName}.sgp1.digitaloceanspaces.com/{o.Key}",
                                    ItemId = item?.Id,
                                    Title = item.Title,
                                    Author = item.Author,
                                    Publisher = item.Publisher,
                                    PublicationDate = item.PublicationDate,
                                    Amount = item.Amount,
                                    PreviewPath = item.PreviewPath != null? $"https://{_opt.SpaceName}.sgp1.digitaloceanspaces.com/rainbow-storage/" + item.PreviewPath : null,
                                };
                            })
                            .ToList();

                int totalItems = merged.Count;
                int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
                pageNum = pageNum < 1 ? 1 : pageNum;

                var pagedData = merged
                    .Skip((pageNum - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var result = new PagedResult<PdfListItemVm>
                {
                    PageInfo = new PageInfo
                    {
                        pageNum = pageNum,
                        pageCount = pageSize,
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



        private bool IsEbook(string key)
        {
            var ext = Path.GetExtension(key).ToLowerInvariant();
            return ext is ".pdf";
        }

    }
}
