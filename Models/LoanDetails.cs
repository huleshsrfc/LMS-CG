// Models/LoanDetails.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LMS_WEB_APP.Models
{
    public class LoanDetails
    {
        [Key]
        public int Id { get; set; }

        public Guid LoanRequestId { get; set; } = Guid.NewGuid();

        [Required]
        public int MemberId { get; set; }

        [Required]
        [StringLength(50)]
        public string LoanType { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal LoanAmount { get; set; }

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal InterestRate { get; set; }

        [Required]
        public int TenureMonths { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? EMI { get; set; }

        public DateTime? LoanDate { get; set; }

        // Step 1: Clerk (creator)
        [Required]
        public int ClerkId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public int CreatedBy { get; set; }

        // Step 2: Branch Manager Approval
        public int? BranchManagerId { get; set; }
        public DateTime? BranchManagerApprovalAt { get; set; }
        [StringLength(20)]
        public string BranchManagerStatus { get; set; } = "Pending";

        // Step 3: Super Admin Approval
        public int? SuperAdminId { get; set; }
        public DateTime? SuperAdminApprovalAt { get; set; }
        [StringLength(20)]
        public string SuperAdminStatus { get; set; } = "Pending";

        // Step 4: Cashier Disbursement
        public int? CashierId { get; set; }
        public DateTime? DisbursedAt { get; set; }
        [StringLength(20)]
        public string DisbursementStatus { get; set; } = "Pending";

        // Enhanced Disbursement Fields
        [StringLength(100)]
        public string? DisbursementBankName { get; set; }

        [StringLength(50)]
        public string? DisbursementPaymentType { get; set; }

        public DateTime? DisbursementPaymentDate { get; set; }

        [StringLength(100)]
        public string? DisbursementTransactionReference { get; set; }

        [StringLength(50)]
        public string? DisbursementChequeNumber { get; set; }

        [StringLength(500)]
        public string? DisbursementRemarks { get; set; }

        // Overall Loan Status
        public string CurrentStatus { get; set; } = "Pending";
        public DateTime? UpdatedAt { get; set; }

        public int? Guarantor1 { get; set; }
        public int? Guarantor2 { get; set; }
        public decimal? BalanceAmount { get; set; }

        // ========== NEW ADJUSTMENT FIELDS ==========

        // Loan Adjustment Information
        public int? LoanAdjustmentId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? TotalAdjustmentAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? PayableAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? DepositAdjustmentAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? LoanToLoanAdjustmentAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? InterestAdjustmentAmount { get; set; }

        public DateTime? AdjustmentProcessedAt { get; set; }

        [StringLength(500)]
        public string? AdjustmentRemarks { get; set; }

        public bool HasAdjustment { get; set; } = false;

        // Navigation Properties
        [ForeignKey("MemberId")]
        public virtual Members? Member { get; set; }

        [ForeignKey("LoanAdjustmentId")]
        public virtual LoanAdjustment? LoanAdjustment { get; set; }

        // Calculated Properties
        [NotMapped]
        public decimal RequestedAmount => LoanAmount;

        [NotMapped]
        public decimal NetPayableAmount => PayableAmount ?? LoanAmount;

        [NotMapped]
        public decimal TotalSavingsFromAdjustment => TotalAdjustmentAmount ?? 0;

        [NotMapped]
        public decimal TotalPayableAmount => EMI.HasValue && TenureMonths > 0 ? EMI.Value * TenureMonths : 0;

        [NotMapped]
        public decimal TotalInterest => TotalPayableAmount - LoanAmount;

        [NotMapped]
        public string AdjustmentStatus => HasAdjustment ? "Adjusted" : "No Adjustment";

        // Helper method to calculate adjustment summary
        public decimal CalculateAdjustmentPercentage()
        {
            if (LoanAmount <= 0 || !TotalAdjustmentAmount.HasValue) return 0;
            return Math.Round((TotalAdjustmentAmount.Value / LoanAmount) * 100, 2);
        }
    }
    public class EnhancedLoanCreateViewModel
    {
        [Required]
        [Display(Name = "Member")]
        public int MemberId { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Loan Type")]
        public string LoanType { get; set; }

        [Required]
        [Range(1000, 10000000)]
        [Display(Name = "Loan Amount")]
        public decimal LoanAmount { get; set; }

        [Required]
        [Range(1, 50)]
        [Display(Name = "Interest Rate (%)")]
        public decimal InterestRate { get; set; }

        [Required]
        [Range(6, 240)]
        [Display(Name = "Tenure (Months)")]
        public int TenureMonths { get; set; }

        [Display(Name = "EMI")]
        public decimal? EMI { get; set; }

        [Required]
        [Display(Name = "Loan Date")]
        [DataType(DataType.Date)]
        public DateTime LoanDate { get; set; }

        // Guarantor fields (required for Regular and Special loans)
        [Display(Name = "First Guarantor")]
        public int? Guarantor1 { get; set; }

        [Display(Name = "Second Guarantor")]
        public int? Guarantor2 { get; set; }

        // Loan adjustment fields
        [Display(Name = "Net Loan Amount")]
        public decimal? NetLoanAmount { get; set; }

        [Display(Name = "Adjustment Remarks")]
        [StringLength(500)]
        public string? AdjustmentRemarks { get; set; }

        public List<LoanAdjustmentViewModel>? LoanAdjustments { get; set; } = new List<LoanAdjustmentViewModel>();
    }

    public class LoanAdjustmentViewModel
    {
        [Required]
        public int LoanId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal AdjustmentAmount { get; set; }

        public string? LoanRequestId { get; set; }
        public string? LoanType { get; set; }
        public decimal? OriginalAmount { get; set; }
        public decimal? BalanceAmount { get; set; }
    }

    public class MemberDepositSummaryViewModel
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; }
        public string MemberCode { get; set; }
        public decimal Anshpunji { get; set; }
        public decimal Kutumbkosh { get; set; }
        public decimal Amanat { get; set; }
        public decimal FixAmount { get; set; }
        public decimal TotalDeposit { get; set; }
        public decimal MaxEligibleLoan { get; set; }
    }


    // public class LoanAdjustment
    // {
    //     [Key]
    //     public int Id { get; set; }

    //     [Required]
    //     [Display(Name = "New Loan ID")]
    //     public int NewLoanId { get; set; }

    //     [Required]
    //     [Display(Name = "Adjusted Loan ID")]
    //     public int AdjustedLoanId { get; set; }

    //     [Required]
    //     [Display(Name = "Adjustment Amount")]
    //     [Column(TypeName = "decimal(18,2)")]
    //     [Range(0.01, double.MaxValue)]
    //     public decimal AdjustmentAmount { get; set; }

    //     [Required]
    //     [Display(Name = "Adjustment Date")]
    //     public DateTime AdjustmentDate { get; set; }

    //     [Display(Name = "Remarks")]
    //     [StringLength(500)]
    //     public string? Remarks { get; set; }

    //     [Display(Name = "Created By")]
    //     public int CreatedBy { get; set; }

    //     [Display(Name = "Created At")]
    //     public DateTime CreatedAt { get; set; } = DateTime.Now;

    //     [Display(Name = "Status")]
    //     public bool IsActive { get; set; } = true;

    //     // Navigation Properties
    //     [ForeignKey("NewLoanId")]
    //     public virtual LoanDetails NewLoan { get; set; }

    //     [ForeignKey("AdjustedLoanId")]
    //     public virtual LoanDetails AdjustedLoan { get; set; }
    // }
    public class ActiveLoanViewModel
    {
        public int Id { get; set; }
        public Guid LoanRequestId { get; set; }
        public string LoanType { get; set; }
        public decimal LoanAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public decimal? EMI { get; set; }
        public int TenureMonths { get; set; }
    }
    public class DisburseLoanViewModel
    {
        [Required]
        public int LoanId { get; set; }

        [Required]
        [Display(Name = "Bank Name")]
        public string BankName { get; set; } = string.Empty;

        [Display(Name = "Custom Bank Name")]
        public string? CustomBankName { get; set; }

        [Required]
        [Display(Name = "Payment Type")]
        public string PaymentType { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Payment Date")]
        [DataType(DataType.Date)]
        public DateTime PaymentDate { get; set; }

        [Display(Name = "Transaction Reference")]
        public string? TransactionReference { get; set; }

        [Display(Name = "Cheque/DD Number")]
        public string? ChequeNumber { get; set; }

        [Display(Name = "Remarks")]
        [StringLength(500)]
        public string? Remarks { get; set; }
    }

    // Loan Adjustment Request ViewModel
    public class LoanAdjustmentRequestViewModel
    {
        [Required]
        public int LoanId { get; set; }

        [Required]
        public int MemberId { get; set; }

        [Required]
        [Display(Name = "Approved Loan Amount")]
        public decimal ApprovedLoanAmount { get; set; }

        // Member deposit adjustments
        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Fix Amount")]
        public decimal FixAmount { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Amanat")]
        public decimal Amanat { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Anshpunji")]
        public decimal Anshpunji { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Kutumbkosh")]
        public decimal Kutumbkosh { get; set; }

        // Selected loan adjustments
        public List<SelectedLoanAdjustmentViewModel>? SelectedLoanAdjustments { get; set; }

        [Display(Name = "Total Adjustment Amount")]
        public decimal TotalAdjustmentAmount { get; set; }

        [Display(Name = "Payable Amount")]
        public decimal PayableAmount { get; set; }

        [Required]
        [Display(Name = "Payment Date")]
        [DataType(DataType.Date)]
        public DateTime PaymentDate { get; set; }

        [Display(Name = "Remarks")]
        [StringLength(500)]
        public string? Remark { get; set; }

        // Hidden fields for calculation
        public decimal TotalBalanceAmount { get; set; }
        public decimal TotalInterest { get; set; }
        public string? LoanAdjustmentData { get; set; } // JSON serialized data
    }

    // Selected Loan for Adjustment
    public class SelectedLoanAdjustmentViewModel
    {
        [Required]
        public int LoanId { get; set; }

        [Required]
        public string LoanRequestId { get; set; } = string.Empty;

        [Required]
        public string LoanType { get; set; } = string.Empty;

        [Required]
        [Range(0.01, double.MaxValue)]
        [Display(Name = "Loan Amount")]
        public decimal LoanAmount { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Interest")]
        public decimal Interest { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Penalty")]
        public decimal Penalty { get; set; }

        public decimal BalanceAmount { get; set; }
        public bool IsSelected { get; set; }
    }

    // Active Loan for Adjustment Display
    public class ActiveLoanForAdjustmentViewModel
    {
        public int Id { get; set; }
        public string LoanRequestId { get; set; } = string.Empty;
        public string LoanType { get; set; } = string.Empty;
        public decimal LoanAmount { get; set; }
        public decimal BalanceAmount { get; set; }
        public decimal InterestAmount { get; set; }
        public decimal PenaltyAmount { get; set; }
        public DateTime? LastPaymentDate { get; set; }
        public int DaysOverdue { get; set; }
    }

    // Ledger Entry Model for adjustments
    public class LedgerEntry
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MemberId { get; set; }

        public int? LoanId { get; set; }

        [Required]
        [StringLength(50)]
        public string TransactionType { get; set; } = string.Empty;

        [Required]
        public DateTime TransactionDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DebitAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CreditAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; }

        [StringLength(500)]
        public string? Remarks { get; set; }

        public int CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        [ForeignKey("MemberId")]
        public virtual Members? Member { get; set; }

        [ForeignKey("LoanId")]
        public virtual LoanDetails? Loan { get; set; }
    }

    // Enhanced Loan Adjustment Entity
    // Enhanced Loan Adjustment Entity
    public class LoanAdjustment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "New Loan ID")]
        public int NewLoanId { get; set; }

        [Required]
        [Display(Name = "Member ID")]
        public int MemberId { get; set; }

        [Required]
        [Display(Name = "Total Adjustment Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAdjustmentAmount { get; set; }

        [Required]
        [Display(Name = "Payable Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PayableAmount { get; set; }

        [Required]
        [Display(Name = "Approved Loan Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal ApprovedLoanAmount { get; set; }

        // Member Deposit Adjustments
        [Column(TypeName = "decimal(18,2)")]
        public decimal FixAmountAdjustment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AmanatAdjustment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AnshpunjiAdjustment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal KutumbkoshAdjustment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalDepositAdjustment { get; set; }

        // Loan-to-Loan Adjustments Summary
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalLoanAdjustment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalInterestAdjustment { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPenaltyAdjustment { get; set; }

        [Required]
        [Display(Name = "Adjustment Date")]
        public DateTime AdjustmentDate { get; set; }

        [Display(Name = "Payment Date")]
        public DateTime? PaymentDate { get; set; }

        [Display(Name = "Remarks")]
        [StringLength(500)]
        public string? Remarks { get; set; }

        [Display(Name = "Created By")]
        public int CreatedBy { get; set; }

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Status")]
        public bool IsActive { get; set; } = true;

        // Navigation Properties
        [ForeignKey("NewLoanId")]
        public virtual LoanDetails NewLoan { get; set; }

        [ForeignKey("MemberId")]
        public virtual Members Member { get; set; }

        public virtual List<LoanAdjustmentDetail> AdjustmentDetails { get; set; } = new List<LoanAdjustmentDetail>();
    }

    // Member Deposit Balance for Adjustment
    public class MemberDepositBalanceViewModel
    {
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string MemberCode { get; set; } = string.Empty;
        public decimal CurrentFixAmount { get; set; }
        public decimal CurrentAmanat { get; set; }
        public decimal CurrentAnshpunji { get; set; }
        public decimal CurrentKutumbkosh { get; set; }
        public decimal TotalCurrentDeposits { get; set; }
        public decimal AvailableForAdjustment { get; set; }
    }

    // Loan Adjustment Summary ViewModel
    public class LoanAdjustmentSummaryViewModel
    {
        public int LoanId { get; set; }
        public string LoanDisplayId { get; set; } = string.Empty;
        public decimal ApprovedLoanAmount { get; set; }
        public decimal TotalLoanAdjustments { get; set; }
        public decimal TotalDepositAdjustments { get; set; }
        public decimal TotalInterestAdjustments { get; set; }
        public decimal TotalPenaltyAdjustments { get; set; }
        public decimal GrandTotalAdjustments { get; set; }
        public decimal NetPayableAmount { get; set; }
        public DateTime AdjustmentDate { get; set; }
        public string? Remarks { get; set; }
        public List<ActiveLoanForAdjustmentViewModel> AdjustedLoans { get; set; } = new List<ActiveLoanForAdjustmentViewModel>();
    }

    // Response ViewModel for AJAX calls
    public class LoanAdjustmentResponseViewModel
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal TotalAdjustmentAmount { get; set; }
        public decimal PayableAmount { get; set; }
        public string? LoanDisplayId { get; set; }
        public int LoanId { get; set; }
        public object? Data { get; set; }
    }

     // Detailed loan adjustments (for loan-to-loan adjustments)
    public class LoanAdjustmentDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int LoanAdjustmentId { get; set; }

        [Required]
        [Display(Name = "Adjusted Loan ID")]
        public int AdjustedLoanId { get; set; }

        [Required]
        [Display(Name = "Principal Adjustment")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PrincipalAmount { get; set; }

        [Display(Name = "Interest Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal InterestAmount { get; set; }

        [Display(Name = "Penalty Amount")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PenaltyAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount => PrincipalAmount + InterestAmount + PenaltyAmount;

        [Display(Name = "Previous Balance")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PreviousBalance { get; set; }

        [Display(Name = "Remaining Balance")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal RemainingBalance { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        [ForeignKey("LoanAdjustmentId")]
        public virtual LoanAdjustment LoanAdjustment { get; set; }

        [ForeignKey("AdjustedLoanId")]
        public virtual LoanDetails AdjustedLoan { get; set; }
    }
}

// ViewModels/LoanCreateViewModel.cs
namespace LMS_WEB_APP.ViewModels
{
    public class LoanCreateViewModel
    {
        [Required]
        public int MemberId { get; set; }

        [Required]
        [StringLength(50)]
        public string LoanType { get; set; }

        [Required]
        [Range(1000, 10000000)]
        public decimal LoanAmount { get; set; }

        [Required]
        [Range(1, 50)]
        public decimal InterestRate { get; set; }

        [Required]
        [Range(6, 240)]
        public int TenureMonths { get; set; }

        public decimal? EMI { get; set; }

        [Required]
        public DateTime LoanDate { get; set; }
    }

    public class LoanApprovalViewModel
    {
        public int LoanId { get; set; }
        public string ApprovalType { get; set; } // BM or SA
        public string Action { get; set; } // Approve or Reject
        public string? Remarks { get; set; }
    }

    
}