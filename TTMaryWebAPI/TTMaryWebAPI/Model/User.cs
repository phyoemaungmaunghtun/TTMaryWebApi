using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace TTMaryWebAPI.Model
{
    [Table("PORTAL_USER")]

    public class User
    {
        [Key]
        [Column("USERID")]
        public string UserId { get; set; }

        [Required]
        [Column("USERNAME")]
        public string Username { get; set; }

        [Required]
        [Column("PASSWORD")]
        public string Password { get; set; }
    }

    [Table("APP_USERS")]
    public class AppUser
    {
        [Key]
        [Column("USERID")]
        public Guid UserId { get; set; } = Guid.NewGuid();

        [Column("USERNAME")]
        public string UserName { get; set; }

        [Column("USERPROFILE")]
        public string? UserProfile { get; set; } // Path or file name

        [Column("EMAIL")]
        public string Email { get; set; }

        [Column("DOB")]
        public DateTime DOB { get; set; }

        [Column("GENDER")]
        public string Gender { get; set; }

        [Column("ISSUBSCRIBER")]
        public string IsSubscriber { get; set; }

        [Column("CREATEDON")]
        public DateTime CreatedOn { get; set; }

        [Column("MODIFIEDON")]
        public DateTime ModifiedOn { get; set; }

        [Column("STATUS")]
        public string Status { get; set; }

        [Column("CASH_BALANCE")]
        public decimal Cash_Balance { get; set; }
    }

    [Table("PAYMENT")]
    public class Payment
    {
        public string User { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string Status { get; set; } // "Pending", "Approved", "Rejected"
    }

    [Table("PAYMENTTYPE")]
    public class PaymentType
    {
        public int Id { get; set; }
        [Required] public string Type { get; set; } = null!;   // “Pay” or “Bank”
        [Required] public string PaymentName { get; set; } = null!;

        // Optional / required depending on Type
        public string? QRCodePath { get; set; }
        public string? PhoneNo { get; set; }
        public string? BankAccountNo { get; set; }
        public string? PaymentIconBase64 { get; set; }
        public string? QRCodeBase64 { get; set; } = default!; // Base64-encoded QR code image
        public string Name { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }

      //  public string? QRCodeBase64 { get; set; }
    }

    // Entities/Video.cs

    [Table("ITEM")]
    public class Item
    {
        public Guid Id { get; set; }             // PRIMARY KEY
        public string FileName { get; set; } = default!;
        public string Path { get; set; } = default!; // e.g. "Video/myClip.mp4"
        public string Type { get; set; } = default!; // "Video" or "Ebook"
        public decimal Amount { get; set; }             // price OR file size—your call

        // new columns
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Visibility { get; set; }
        public string? Tags { get; set; }

        // Item-table metadata
      //  public string? Title { get; set; }
        public string? Author { get; set; }
        public string? Publisher { get; set; }
        public DateTime? PublicationDate { get; set; }
        // public decimal? Amount { get; set; }

        public DateTime? UploadedDate { get; set; }

        public bool? IsPopular { get; set; }

        public string? PreviewPath { get; set; }
    }

    [Table("PROMOCODE")]
    public class PromoCode
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public decimal DiscountAmount { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime ExpiredDate { get; set; }
        public int LimitedCount { get; set; }
    }


    [Table("PURCHASE")]
    public class Purchase
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public string FileId { get; set; }
        public DateTime PurchaseDate { get; set; }
        public decimal Amount { get; set; }
        public int? PromoCodeId { get; set; }

        public bool is_freevideo { get; set; }

        //public PromoCode PromoCode { get; set; }
    }

    [Table("SUBITEM")]
    public class SubItem
    {
        public Guid Id { get; set; }
        public Guid ParentItemId { get; set; }  // ✅ change from string to Guid
        public string FileName { get; set; }
        public string Path { get; set; }
        public string Title { get; set; }
        public DateTime UploadedDate { get; set; }
    }


    [Table("TOPUP")]
    public class Topup
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string? UploadedImage { get; set; } // Path or file name
        public DateTime? UploadedDate { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public decimal Amount { get; set; }
        public string? PaymentId { get; set; }

        //public string Status { get; set; } // "Pending", "Approved", "Rejected"
        // Computed status
        public string? Status { get; set; }

        public string? RejectedReason { get; set; }
    }


    [Table("PSYCHOQUESTION")]
    public class PsychoQuestion
    {

        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Question is required.")]
        [StringLength(500)]
        public string Question { get; set; }

        public string? Description { get; set; }
        public string? ImagePath { get; set; } // optional image URL (stored in DigitalOcean)

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;

        // public bool IsDeleted { get; set; } = false;

        // Navigation
        public ICollection<PsychoAnswer> Answers { get; set; }
    }

    [Table("PSYCHOANSWER")]
    public class PsychoAnswer
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Answer is required.")]
        [StringLength(200)]
        public string Title { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        [ForeignKey("Question")]
        public int QuestionId { get; set; }

        public PsychoQuestion Question { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    }

}
