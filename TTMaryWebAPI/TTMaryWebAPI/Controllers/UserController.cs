using Amazon.S3.Model;
using Amazon.S3;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using TTMaryWebAPI.Data;
using TTMaryWebAPI.Model;
using Microsoft.Extensions.Options;
using Amazon.S3.Transfer;

namespace TTMaryWebAPI.Controllers
{
    public class UserController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        //  private readonly SignInManager<IdentityUser> _signInManager;
        private readonly ISpacesService _spaces;
        private readonly SpacesOptions _opt;
        public UserController(IOptions<SpacesOptions> options, ISpacesService spaces, ApplicationDbContext context)
        {
            _spaces = spaces;
            _opt = options.Value;
            _context = context;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest("Email is required.");
            }

            var users = _context.AppUsers.ToList(); // Loads all users (be cautious)
            AppUser user = users.FirstOrDefault(u =>
                string.Equals(u.Email, request.Email, StringComparison.OrdinalIgnoreCase));

            if (user != null)
            {
                user.ModifiedOn = DateTime.Now;
                _context.AppUsers.Update(user);
                _context.SaveChanges();

                return Ok(new LoginResponse
                {
                    IsRegister = true,
                    UserName = user.UserName,
                    UserID = user.UserId,
                    IsSubScriber = user.IsSubscriber == "Y" ? true : false,
                });
            }

            return Ok(new LoginResponse
            {
                IsRegister = false,
                UserName = "",
                UserID = Guid.Empty,
                IsSubScriber = false,
            });
        }

        [HttpPost("register")]
        public IActionResult Register([FromBody] RegisterRequest request)
        {
            // Check for existing user by email (no need to call ToList)
            var existingUser = _context.AppUsers
                .FirstOrDefault(u => u.Email.ToLower() == request.Email.ToLower());

            if (existingUser != null)
            {
                return Conflict(new { StatusCode = 409, Status = "Email already registered" });
            }

            // Parse DOB
            if (!DateTime.TryParse(request.DOB, out DateTime parsedDob))
            {
                return BadRequest(new { StatusCode = 400, Status = "Invalid DOB format" });
            }

            var newUser = new AppUser
            {
                Email = request.Email,
                UserName = request.UserName,
                DOB = parsedDob,
                Gender = request.Gender,
                IsSubscriber = "N",
                CreatedOn = DateTime.Now,
                ModifiedOn = DateTime.Now,
                Status = "ACTIVE",
                Cash_Balance = 5000
            };

            _context.AppUsers.Add(newUser);
            _context.SaveChanges();

            //var defaultTopup = new Topup
            //{
            //    UserId = newUser.UserId.ToString(),
            //    UploadedDate = ,
            //    Amount = 5000
            //};

            //_context.Topups.Add(defaultTopup);
            //_context.SaveChanges();

            return Ok(new RegisterResponse
            {
                StatusCode = 200,
                Status = "Success",
                UserID = newUser.UserId
            });
           
        }

        [HttpGet("GetUserProfile/{userId}")]
        public async Task<IActionResult> GetUserProfile(string userId)
        {
            try
            {
                // ------------------------------------------------------------------
                // 1. Get User Info
                // ------------------------------------------------------------------
                var user = await _context.AppUsers
                    .FirstOrDefaultAsync(u => u.UserId.ToString() == userId);

                if (user == null)
                    return NotFound("User not found.");

                // ------------------------------------------------------------------
                // 2. Get Purchases
                // ------------------------------------------------------------------
                var purchases = await _context.Purchases
                    .Where(p => p.UserId == userId)
                    .ToListAsync();

                var fileIds = purchases.Select(p => p.FileId).Distinct().ToList();

                var items = await _context.Items
                    .Where(i => fileIds.Contains(i.Id.ToString()))
                    .ToListAsync();

                var pending = await _context.Topups
                    .Where(p => p.UserId == userId && p.Status == "Pending")
                    .ToListAsync();

                bool isPending = pending.Any();

                var itemMap = items.ToDictionary(i => i.FileName, i => i);

                // ------------------------------------------------------------------
                // 3. Connect to S3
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
                // 4. Load SubVideos from DB
                // ------------------------------------------------------------------
                var parentIds = items.Select(i => i.Id).ToList();

                var subVideos = await _context.SubItems
                    .Where(s => parentIds.Contains(s.ParentItemId))
                    .ToListAsync();
                // ------------------------------------------------------------------
                // 5. Build Video List with SubVideos (✅ corrected)
                // ------------------------------------------------------------------
                var videoList = s3Objects
                    .Where(o => IsVideo(o.Key))
                    .Select(o =>
                    {
                        var fileName = Path.GetFileName(o.Key);
                        itemMap.TryGetValue(fileName, out var item);

                        if (item?.Type != "Video")
                            return null;

                        // ✅ Use Path from SubItem table (e.g. "Video/Sub/Day1.mp4")
                        var subs = subVideos
                            .Where(s => s.ParentItemId == item.Id)
                            .Select(s => new
                            {
                                s.Id,
                                s.Title,
                                s.FileName,
                                Path = s.Path, // store key as-is
                                Url = $"{_opt.Endpoint}/{s.Path}" // ✅ build real DigitalOcean URL
                            })
                            .ToList();

                        return new
                        {
                            Key = o.Key,
                          //  FileName = fileName,
                           // Url = $"{_opt.Endpoint}/{o.Key}",
                            //PreviewPath = item.PreviewPath != null? $"https://{_opt.SpaceName}.sgp1.digitaloceanspaces.com/rainbow-storage/" + item.PreviewPath: null,
                         //   SizeBytes = o.Size ?? 0,
                          //  LastModified = o.LastModified ?? DateTime.MinValue,
                            ItemId = item?.Id,
                          //  Type = item?.Type,
                          //  Price = item?.Amount,
                       //     Description = item?.Description,
                        //    Tags = item?.Tags,
                          //  Category = item?.Category,
                        //    Title = item?.Title,
                        //    Visibility = item?.Visibility,
                        //    SubVideoList = subs // ✅ include full path + URL
                        };
                    })
                    .Where(v => v != null)
                    .ToList();

                // ------------------------------------------------------------------
                // 6. Build Ebook List
                // ------------------------------------------------------------------
                var ebookList = s3Objects
                    .Where(o => o.Key.StartsWith("rainbow-storage/Ebook/Main/", StringComparison.OrdinalIgnoreCase)) // ✅ Only Ebook/Main folder
                    .Where(o => IsEbook(o.Key))
                    .Select(o =>
                    {
                        var fileName = Path.GetFileName(o.Key);
                        itemMap.TryGetValue(fileName, out var item);

                        if (item?.Type != "Ebook")
                            return null;

                        return new
                        {
                            Key = o.Key,
                           // FileName = fileName,
                          //  PreviewPath = item.PreviewPath != null
                            //    ? $"https://{_opt.SpaceName}.sgp1.digitaloceanspaces.com/rainbow-storage/" + item.PreviewPath
                             //   : null,
                          //  Url = $"{_opt.Endpoint}/{o.Key}",
                         //   SizeBytes = o.Size ?? 0,
                          //  LastModified = o.LastModified ?? DateTime.MinValue,
                            ItemId = item?.Id
                         //   Type = item?.Type,
                         //   Price = item?.Amount,
                         //   Description = item?.Description,
                          //  Tags = item?.Tags,
                          //  Category = item?.Category,
                         //   Title = item?.Title,
                           // Visibility = item?.Visibility
                        };
                    })
                    .Where(v => v != null)
                    .ToList();

                AppVersion appversion = await _context.AppVersions
                   .FirstOrDefaultAsync();

                string version = appversion != null? appversion.Version : "";
                // ------------------------------------------------------------------
                // 7. Return Combined User Profile
                // ------------------------------------------------------------------
                return Ok(new
                {
                    UserName = user.UserName,
                    DOB = user.DOB,
                    Gender = user.Gender,
                    UserProfile = user.UserProfile,
                    TopupAmount = user.Cash_Balance,
                    IsPending = isPending,
                    VideoList = videoList,
                    EbookList = ebookList,
                    CurrentAppVestion = version
                });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }


        [HttpPost("UpdateUserProfile/{userId}")]
        public async Task<IActionResult> UpdateUserProfile(string userId, [FromBody] UpdateUserProfileDto model)
        {
            if (model == null)
                return BadRequest("Invalid request data.");

            try
            {
                var user = await _context.AppUsers
                    .FirstOrDefaultAsync(u => u.UserId.ToString() == userId);

                if (user == null)
                    return NotFound("User not found.");

                // Update allowed fields only
                user.UserName = model.UserName ?? user.UserName;
                user.DOB = model.DOB ?? user.DOB;
                user.Gender = model.Gender ?? user.Gender;
                //user.UserProfile = model.UserProfile ?? user.UserProfile;
                // 1️⃣ Upload to DigitalOcean if image exists

                if (model.UserProfile != null && model.UserProfile.Length > 0)
                {
                    var imageBytes = Convert.FromBase64String(model.UserProfile);

                    // Create unique file name
                    var fileName = $"profiles/{Guid.NewGuid()}.jpg";

                    using var client = new AmazonS3Client(
                        _opt.SpacesAccessKey,
                        _opt.SpacesSecretKey,
                        new AmazonS3Config
                        {
                            ServiceURL = $"https://{_opt.Region}.digitaloceanspaces.com",
                            ForcePathStyle = false,
                            DisableS3ExpressSessionAuth = true
                        });

                    using var ms = new MemoryStream(imageBytes);

                    var putRequest = new PutObjectRequest
                    {
                        BucketName = _opt.SpaceName,
                        Key = fileName,
                        InputStream = ms,
                        ContentType = "image/jpeg", // adjust if needed
                        CannedACL = S3CannedACL.PublicRead // make it publicly accessible
                    };

                    await client.PutObjectAsync(putRequest);

                    // Save URL to DB
                    user.UserProfile = $"{_opt.Endpoint}/{fileName}";
                }
                user.ModifiedOn = DateTime.UtcNow; // optional if you track changes
                //  user.ModifiedBy = model.ModifiedBy ?? user.ModifiedBy;

                _context.AppUsers.Update(user);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    Message = "Profile updated successfully.",
                    UpdatedProfile = new
                    {
                        user.UserId,
                        user.UserName,
                        user.DOB,
                        user.Gender,
                        user.UserProfile
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }


        private bool IsVideo(string key)
        {
            var ext = Path.GetExtension(key).ToLowerInvariant();
            return ext is ".mp4" or ".webm" or ".ogg" or ".mov" or ".mkv" or ".avi";
        }
        private bool IsEbook(string key)
        {
            var ext = Path.GetExtension(key).ToLowerInvariant();
            return ext is ".pdf";
        }

        [HttpGet("GetAppInfo")]
        public async Task<IActionResult> GetAppInfo()
        {
            var latest = await _context.AppVersions
                .OrderByDescending(v => v.CreatedOn)
                .FirstOrDefaultAsync();

            if (latest == null)
                return NotFound("No version found.");

            return Ok(latest);
        }
    }
}
