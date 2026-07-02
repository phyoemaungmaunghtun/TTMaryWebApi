using Amazon.S3.Model;
using Amazon.S3;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TTMaryWebAPI.Data;
using TTMaryWebAPI.Model;

namespace TTMaryWebAPI.Controllers
{
    public class PuzzleController : ControllerBase
    {
        private readonly ISpacesService _spaces;
        private readonly SpacesOptions _opt;
        private readonly ApplicationDbContext _context;

        public PuzzleController(IOptions<SpacesOptions> options, ISpacesService spaces, ApplicationDbContext context)
        {
            _spaces = spaces;
            _opt = options.Value;
            _context = context;
        }

        [HttpGet("GetPuzzleList")]
        public async Task<ActionResult<PagedResult<PdfListItemVm>>> GetPuzzleList([FromQuery] int pageNum = 1)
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

                // Fetch questions with answers
                var questions = await _context.PsychoQuestions
                    .Include(q => q.Answers) // if you want answer count
                    .OrderByDescending(q => q.CreatedDate)
                    .Skip((pageNum - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var totalCount = await _context.PsychoQuestions.CountAsync();

                var resultItems = questions.Select(q => new PdfListItemPuzzle
                {
                    Id = q.Id,
                    Title = q.Question,
                    Description = q.Description,
                    ImageUrl = GetS3UrlIfExists(s3Objects, q.ImagePath),
                    AnswerCount = q.Answers?.Count ?? 0,
                    CreatedDate = q.CreatedDate,
                    AnswerGroups = q.Answers != null? q.Answers.Select(a => new PsychoAnswerViewModel
                    {
                        Title = a.Title,
                        Description = a.Description
                    }).ToList() : new List<PsychoAnswerViewModel>()

                }).ToList();

                var result = new PagedResultPuzzle<PdfListItemPuzzle>
                {
                    Items = resultItems,
                    PageNumber = pageNum,
                    PageSize = pageSize,
                    TotalCount = totalCount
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

        private string? GetS3UrlIfExists(List<S3Object> s3Objects, string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return null;

            if (!imagePath.Contains("rainbow-storage/"))
            {
                imagePath = imagePath.TrimStart('/'); // remove leading slash, if any
                imagePath = string.Concat("rainbow-storage/", imagePath);
            }

            var key = imagePath.TrimStart('/'); // remove leading slash, if any

            var exists = s3Objects.Any(o => o.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

            if (!exists) return null;

            // construct the full public S3 URL
            return $"https://{_opt.SpaceName}.{_opt.Region}.digitaloceanspaces.com/{key}";
        }


    }
}
