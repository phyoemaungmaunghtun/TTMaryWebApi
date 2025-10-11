using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using System.Linq;
using TTMaryWebAPI.Model;

namespace TTMaryWebAPI
{
    public class SpacesOptions
    {
        public string SpacesAccessKey { get; set; } = default!;
        public string SpacesSecretKey { get; set; } = default!;
        public string SpaceName { get; set; } = default!;
        public string Endpoint { get; set; } = default!;

        public string Region { get; set; } = default!; // ← add this
        public string VideoPrefix { get; set; } = "";           // optional
    }

    public interface ISpacesService
    {
        Task<List<VideoFileDto>> ListVideosAsync();
    }

    public class SpacesService : ISpacesService
    {
        private readonly IAmazonS3 _s3;
        private readonly SpacesOptions _opt;

        public SpacesService(IOptions<SpacesOptions> opt)
        {
            _opt = opt.Value;

            _s3 = new AmazonS3Client(
                _opt.SpacesAccessKey,
                _opt.SpacesSecretKey,
                new AmazonS3Config
                {
                    ServiceURL = _opt.Endpoint, // https://sgp1.digitaloceanspaces.com
                    ForcePathStyle = true           // required by DO Spaces
                });
        }

        //public async Task<List<VideoFileDto>> ListVideosAsync()
        //{
        //    var request = new ListObjectsV2Request
        //    {
        //        BucketName = _opt.SpaceName,
        //        Prefix = _opt.VideoPrefix?.Trim('/') + "/" // Ensure proper prefix like "videos/"
        //    };

        //    var response = await _s3.ListObjectsV2Async(request);

        //    if (response.S3Objects == null || !response.S3Objects.Any())
        //        return new List<VideoFileDto>();

        //    return response.S3Objects
        //                  .Where(o => IsVideo(o.Key))
        //                  .Select(o => new VideoFileDto
        //                  {
        //                      Key = o.Key,
        //                      FileName = Path.GetFileName(o.Key),
        //                      Url = $"https://{_opt.SpaceName}.{_opt.Endpoint.Replace("https://", "")}/{o.Key}",
        //                      SizeBytes = o.Size ?? 0,
        //                      LastModified = o.LastModified ?? DateTime.MinValue
        //                  }).ToList();
        //}

        public async Task<List<VideoFileDto>> ListVideosAsync()
        {
            // No Prefix because files sit at bucket root
            var req = new ListObjectsV2Request
            {
                BucketName = _opt.SpaceName
            };

            var resp = await _s3.ListObjectsV2Async(req);

            if (resp.S3Objects == null || resp.S3Objects.Count == 0)
                return new List<VideoFileDto>();

            return resp.S3Objects
                       .Where(o => IsVideo(o.Key))                 // .mp4 / .webm / .ogg …
                      .Select(o => new VideoFileDto
                      {
                          Key = o.Key,
                          FileName = Path.GetFileName(o.Key),
                          Url = $"https://{_opt.SpaceName}.{_opt.Endpoint.Replace("https://", "")}/{o.Key}",
                          SizeBytes = o.Size ?? 0,
                          LastModified = o.LastModified ?? DateTime.MinValue
                      })
                       .ToList();
        }

        private static bool IsVideo(string key)
        {
            var ext = Path.GetExtension(key).ToLowerInvariant();
            return ext is ".mp4" or ".webm" or ".ogg" or ".mov" or ".mkv" or ".avi";
        }
        //private static bool IsVideo(string key) =>
        //    key.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
        //    key.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase) ||
        //    key.EndsWith(".avi", StringComparison.OrdinalIgnoreCase);
    }
}
