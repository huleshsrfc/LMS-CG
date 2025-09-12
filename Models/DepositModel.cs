using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LMS_WEB_APP.Models
{
    public class Deposit
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Member User Code")]
        public string MemberUserCode { get; set; }

        [Required]
        [Display(Name = "Member ID")]
        public int MemberId { get; set; }

        [Required]
        [Display(Name = "Member Name")]
        [StringLength(100)]
        public string MemberName { get; set; }

        [Required]
        [Display(Name = "Member Mobile Number")]
        [StringLength(15)]
        public string MemberMobileNumber { get; set; }

        [Display(Name = "Particulars")]
        [StringLength(50)]
        public string Particulars { get; set; }

        [Required]
        [Display(Name = "Receipt Type")]
        [StringLength(50)]
        public string ReceiptType { get; set; }

        [Display(Name = "Check/Transaction No")]
        [StringLength(100)]
        public string? CheckTransactionNo { get; set; }

        [Display(Name = "Loan ID")]
        public int? LoanId { get; set; }

        [Display(Name = "Loan Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? LoanAmount { get; set; }

        [Display(Name = "Interest")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Interest { get; set; }

        [Display(Name = "Fix Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? FixAmount { get; set; }

        [Display(Name = "Amanat/अमानत")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Amanat { get; set; }

        [Display(Name = "Kutumbkosh/कुटुंबकोश")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Kutumbkosh { get; set; }

        [Display(Name = "Anshpunji/अंशपूंजी")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Anshpunji { get; set; }

        [Required]
        [Display(Name = "Amount")]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }

        [Required]
        [Display(Name = "Deposit Date")]
        [DataType(DataType.Date)]
        public DateTime DepositDate { get; set; }

        [Display(Name = "Description")]
        [StringLength(500)]
        public string Description { get; set; }

        [Required]
        public bool Status { get; set; } = true;

        [Display(Name = "Created Date")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Updated Date")]
        public DateTime? UpdatedDate { get; set; }

        [Display(Name = "Created By")]
        [StringLength(100)]
        public string CreatedBy { get; set; }

        [Display(Name = "Updated By")]
        [StringLength(100)]
        public string? UpdatedBy { get; set; }

        // Navigation Properties
        [ForeignKey("LoanId")]
        public virtual LoanDetails LoanDetails { get; set; }

        [ForeignKey("MemberId")]
        public virtual Members Member { get; set; }
    }

    // Enums for better type safety
    public enum ReceiptTypeEnum
    {
        Cash,
        Cheque,
        BankTransfer,
        UPI,
        Other
    }

    public enum DepositTypeEnum
    {
        LoanRepayment,
        FixDeposit,
        Amanat,
        Kutumbkosh,
        Anshpunji,
        Interest,
        Other
    }
}