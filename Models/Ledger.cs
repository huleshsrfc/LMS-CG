using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LMS_WEB_APP.Models
{
    public class Ledger
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Transaction ID")]
        public string TransactionId { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [Display(Name = "Member ID")]
        public int MemberId { get; set; }

        [Required]
        [Display(Name = "Member Code")]
        public int MemberCode { get; set; }

        [Required]
        [Display(Name = "Member Name")]
        [StringLength(100)]
        public string MemberName { get; set; }

        [Display(Name = "Particulars")]
        [StringLength(50)]
        public string Particulars { get; set; }

        [Required]
        [Display(Name = "Debit Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DebitAmount { get; set; } = 0;

        [Required]
        [Display(Name = "Credit Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal CreditAmount { get; set; } = 0;

        [Required]
        [Display(Name = "Balance")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; }

        [Display(Name = "Loan ID")]
        public int? LoanId { get; set; }

        [Display(Name = "Payment Method")]
        [StringLength(50)]
        public string PaymentMethod { get; set; }

        // Financial Categories
        [Column(TypeName = "decimal(18,2)")]
        public decimal? LoanAmountReceipt { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? InterestAmountReceipt { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? FixAmountReceipt { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? AmanatReceipt { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? KutumbkoshReceipt { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? AnshpunjiReceipt { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? LoanAmountPayment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? InterestAmountPayment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? FixAmountPayment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? AmanatPayment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? KutumbkoshPayment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? AnshpunjiPayment { get; set; }

        [Required]
        public bool Status { get; set; } = true;

        [Required]
        [Display(Name = "Transaction Date")]
        [DataType(DataType.Date)]
        public DateTime TransactionDate { get; set; }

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
        [ForeignKey("MemberId")]
        public virtual Members Member { get; set; }

        [ForeignKey("LoanId")]
        public virtual LoanDetails LoanDetails { get; set; }

        // [ForeignKey("DepositId")]
        // public virtual Deposit Deposit { get; set; }
    }

    // Enums for Ledger
    public enum TransactionTypeEnum
    {
        Deposit,
        Withdrawal,
        LoanDisbursement,
        LoanRepayment,
        InterestPayment,
        FixDeposit,
        Transfer,
        Fee,
        Penalty,
        Other
    }

    public enum TransactionCategoryEnum
    {
        LoanAccount,
        DepositAccount,
        FixDepositAccount,
        AmanatAccount,
        KutumbkoshAccount,
        AnshpunjiAccount,
        InterestAccount,
        FeeAccount,
        PenaltyAccount,
        Other
    }

    public enum ReferenceTypeEnum
    {
        Deposit,
        Loan,
        Transfer,
        Adjustment,
        Fee,
        Penalty,
        Other
    }
}