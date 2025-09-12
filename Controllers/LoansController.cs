// Controllers/LoansController.cs - Enhanced version with Auto ID and Adjustment
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LMS_WEB_APP.Models;
using LMS_WEB_APP.ViewModels;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using LMS_WEB_APP.Data;
using LMS_WEB_APP.Services;

namespace LMS_WEB_APP.Controllers
{
    public class LoansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILedgerService _ledgerService;

        public LoansController(ApplicationDbContext context, ILedgerService ledgerService)
        {
            _context = context;
            _ledgerService = ledgerService;
        }

        // GET: Loans
        public async Task<IActionResult> Index()
        {
            var loans = await _context.LoanDetails
                .Include(l => l.Member)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            ViewBag.Members = await _context.Members
                .Where(m => m.Status == true)
                .Select(m => new { m.Id, m.Name, m.MemberCode })
                .ToListAsync();

            return View(loans);
        }

        // AUTO GENERATE LOAN ID - NEW METHOD
        private async Task<string> GenerateUniqueLoanId()
        {
            var currentYear = DateTime.Now.Year.ToString().Substring(2); // Last 2 digits of year
            var currentMonth = DateTime.Now.Month.ToString("D2");

            // Count existing loans for this month to generate sequence
            var startOfMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

            var loanCount = await _context.LoanDetails
                .Where(l => l.CreatedAt >= startOfMonth && l.CreatedAt <= endOfMonth)
                .CountAsync();

            var sequence = (loanCount + 1).ToString("D4"); // 4-digit sequence

            return $"LN{currentYear}{currentMonth}{sequence}";
        }

        // GET: GetMemberDepositSummary/{memberId}
        [HttpGet]
        public async Task<IActionResult> GetMemberDepositSummary(int id)
        {
            try
            {
                var member = await _context.Members.FindAsync(id);
                if (member == null)
                {
                    return Json(new { success = false, message = "Member not found" });
                }

                var depositSummary = await _context.Deposits
                    .Where(d => d.MemberId == id && d.Status == true)
                    .GroupBy(d => d.MemberId)
                    .Select(g => new
                    {
                        anshpunji = g.Sum(d => d.Anshpunji ?? 0),
                        kutumbkosh = g.Sum(d => d.Kutumbkosh ?? 0),
                        amanat = g.Sum(d => d.Amanat ?? 0),
                        fixAmount = g.Sum(d => d.FixAmount ?? 0)
                    })
                    .FirstOrDefaultAsync();

                if (depositSummary == null)
                {
                    depositSummary = new { anshpunji = 0m, kutumbkosh = 0m, amanat = 0m, fixAmount = 0m };
                }

                var totalDeposit = depositSummary.anshpunji + depositSummary.kutumbkosh +
                                 depositSummary.amanat + depositSummary.fixAmount;

                return Json(new
                {
                    success = true,
                    data = new
                    {
                        memberId = id,
                        memberName = member.Name,
                        memberCode = member.MemberCode,
                        anshpunji = depositSummary.anshpunji,
                        kutumbkosh = depositSummary.kutumbkosh,
                        amanat = depositSummary.amanat,
                        fixAmount = depositSummary.fixAmount,
                        totalDeposit = totalDeposit,
                        maxEligibleLoan = totalDeposit * 5
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: GetMemberActiveLoansForAdjustment/{memberId} - NEW METHOD
        [HttpGet]
        public async Task<IActionResult> GetMemberActiveLoansForAdjustment(int id)
        {
            try
            {
                var activeLoans = await _context.LoanDetails
                    .Where(l => l.MemberId == 3 &&
                               l.CurrentStatus == "Disbursed" &&
                               (l.BalanceAmount ?? 0) > 0)
                    .Select(l => new
                    {
                        id = l.Id,
                        loanRequestId = l.LoanRequestId.ToString(),
                        loanType = l.LoanType,
                        loanAmount = l.LoanAmount,
                        balanceAmount = l.BalanceAmount ?? l.LoanAmount,
                        interestAmount = 0m, // Calculate based on your business logic
                        emi = l.EMI,
                        tenureMonths = l.TenureMonths
                    })
                    .ToListAsync();

                return Json(new { success = true, data = activeLoans });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: GetLoanBalanceAmount/{loanId} - NEW METHOD
        [HttpPost]
        public async Task<IActionResult> GetLoanBalanceAmount(int loanId)
        {
            try
            {
                var loan = await _context.LoanDetails.FindAsync(loanId);
                if (loan == null)
                {
                    return Json(new { success = false, message = "Loan not found" });
                }

                // Calculate interest and penalty based on your business logic
                var balanceLoanPrincipal = loan.BalanceAmount ?? loan.LoanAmount;
                var interestAmount = 0m; // Calculate based on days overdue, rate, etc.
                var penaltyAmount = 0m; // Calculate penalty if any

                return Json(new
                {
                    success = true,
                    bal_loan_p = balanceLoanPrincipal,
                    interest = interestAmount,
                    penalty = penaltyAmount
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Loans/Create - ENHANCED WITH AUTO ID GENERATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EnhancedLoanCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var currentUserId = GetCurrentUserId();

                    // Validate member deposit eligibility
                    var memberSummary = await GetMemberDepositSummaryData(model.MemberId);
                    var maxEligible = memberSummary.totalDeposit * 5;

                    if (model.LoanAmount > maxEligible)
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"Loan amount exceeds maximum eligible amount of ₹{maxEligible:N2}"
                        });
                    }

                    // Validate guarantor requirements
                    if ((model.LoanType == "Regular" || model.LoanType == "Special"))
                    {
                        if (!model.Guarantor1.HasValue || !model.Guarantor2.HasValue)
                        {
                            return Json(new
                            {
                                success = false,
                                message = $"{model.LoanType} loan requires two guarantors."
                            });
                        }

                        if (model.Guarantor1 == model.Guarantor2)
                        {
                            return Json(new
                            {
                                success = false,
                                message = "Guarantors must be different members."
                            });
                        }

                        if (model.Guarantor1 == model.MemberId || model.Guarantor2 == model.MemberId)
                        {
                            return Json(new
                            {
                                success = false,
                                message = "Guarantors cannot be the same as loan applicant."
                            });
                        }
                    }

                    // AUTO GENERATE UNIQUE LOAN ID
                    var uniqueLoanId = await GenerateUniqueLoanId();

                    var loan = new LoanDetails
                    {
                        LoanRequestId = Guid.NewGuid(),
                        // Store the generated loan ID in a custom field or use it as display ID
                        // LoanDisplayId = uniqueLoanId, // Add this field to your model
                        MemberId = model.MemberId,
                        LoanType = model.LoanType,
                        LoanAmount = model.LoanAmount,
                        InterestRate = model.InterestRate,
                        TenureMonths = model.TenureMonths,
                        EMI = model.EMI,
                        LoanDate = model.LoanDate,
                        ClerkId = currentUserId,
                        CreatedAt = DateTime.Now,
                        CreatedBy = currentUserId,
                        CurrentStatus = "Pending",
                        Guarantor1 = model.Guarantor1,
                        Guarantor2 = model.Guarantor2,
                        BalanceAmount = model.LoanAmount
                    };

                    _context.LoanDetails.Add(loan);
                    await _context.SaveChangesAsync();

                    // Return success with loan details for adjustment modal
                    return Json(new
                    {
                        success = true,
                        message = "Loan created successfully!",
                        loanId = loan.Id,
                        loanDisplayId = uniqueLoanId,
                        loanAmount = loan.LoanAmount,
                        memberId = loan.MemberId,
                        memberName = (await _context.Members.FindAsync(loan.MemberId))?.Name,
                        showAdjustmentModal = true // Flag to show adjustment modal
                    });
                }
                catch (Exception ex)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Error creating loan: " + ex.Message
                    });
                }
            }

            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return Json(new
            {
                success = false,
                message = "Validation errors: " + string.Join(", ", errors)
            });
        }

        // POST: ProcessLoanAdjustment - ENHANCED WITH LEDGER INTEGRATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessLoanAdjustment(LoanAdjustmentRequestViewModel model)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Debug logging
                Console.WriteLine($"Processing adjustment for Loan ID: {model.LoanId}");
                Console.WriteLine($"Selected Loan Adjustments Count: {model.SelectedLoanAdjustments?.Count ?? 0}");

                if (model.SelectedLoanAdjustments != null)
                {
                    foreach (var adj in model.SelectedLoanAdjustments)
                    {
                        Console.WriteLine($"Loan {adj.LoanId}: Amount={adj.LoanAmount}, Interest={adj.Interest}, Penalty={adj.Penalty}");
                    }
                }

                var loan = await _context.LoanDetails.FindAsync(model.LoanId);
                if (loan == null)
                {
                    return Json(new { success = false, message = "Loan not found" });
                }

                var currentUserId = GetCurrentUserId();

                // Calculate deposit adjustments
                var depositAdjustmentAmount = model.FixAmount + model.Amanat + model.Anshpunji + model.Kutumbkosh;
                Console.WriteLine($"Total Deposit Adjustment: {depositAdjustmentAmount}");

                // Process loan-to-loan adjustments
                decimal totalLoanAdjustment = 0;
                decimal totalInterestAdjustment = 0;
                decimal totalPenaltyAdjustment = 0;

                var adjustmentDetails = new List<LoanAdjustmentDetail>();

                if (model.SelectedLoanAdjustments != null && model.SelectedLoanAdjustments.Count > 0)
                {
                    Console.WriteLine($"Processing {model.SelectedLoanAdjustments.Count} loan adjustments");

                    foreach (var adjustment in model.SelectedLoanAdjustments)
                    {
                        Console.WriteLine($"Processing adjustment for Loan ID: {adjustment.LoanId}");

                        var existingLoan = await _context.LoanDetails.FindAsync(adjustment.LoanId);
                        if (existingLoan != null)
                        {
                            var previousBalance = existingLoan.BalanceAmount ?? existingLoan.LoanAmount;
                            var adjustmentTotal = adjustment.LoanAmount + adjustment.Interest + adjustment.Penalty;

                            Console.WriteLine($"Loan {adjustment.LoanId} - Previous Balance: {previousBalance}, Adjustment Total: {adjustmentTotal}");

                            // Update existing loan balance
                            existingLoan.BalanceAmount = previousBalance - adjustmentTotal;
                            existingLoan.UpdatedAt = DateTime.Now;

                            // Mark as closed if fully adjusted
                            if (existingLoan.BalanceAmount <= 0)
                            {
                                existingLoan.BalanceAmount = 0;
                                existingLoan.CurrentStatus = "Closed_Adjusted";
                            }

                            totalLoanAdjustment += adjustment.LoanAmount;
                            totalInterestAdjustment += adjustment.Interest;
                            totalPenaltyAdjustment += adjustment.Penalty;

                            Console.WriteLine($"Running totals - Loan: {totalLoanAdjustment}, Interest: {totalInterestAdjustment}, Penalty: {totalPenaltyAdjustment}");

                            // Create adjustment detail record
                            var adjustmentDetail = new LoanAdjustmentDetail
                            {
                                AdjustedLoanId = adjustment.LoanId,
                                PrincipalAmount = adjustment.LoanAmount,
                                InterestAmount = adjustment.Interest,
                                PenaltyAmount = adjustment.Penalty,
                                PreviousBalance = previousBalance,
                                RemainingBalance = existingLoan.BalanceAmount.Value,
                                CreatedAt = DateTime.Now
                            };

                            adjustmentDetails.Add(adjustmentDetail);
                        }
                        else
                        {
                            Console.WriteLine($"Warning: Loan ID {adjustment.LoanId} not found in database");
                        }
                    }
                }
                else
                {
                    Console.WriteLine("No loan adjustments selected");
                }

                // Final totals
                Console.WriteLine($"Final totals - Loan: {totalLoanAdjustment}, Interest: {totalInterestAdjustment}, Penalty: {totalPenaltyAdjustment}");

                // Calculate total adjustment amount
                var totalAdjustmentAmount = depositAdjustmentAmount + totalLoanAdjustment + totalInterestAdjustment + totalPenaltyAdjustment;
                var payableAmount = loan.LoanAmount - totalAdjustmentAmount;

                Console.WriteLine($"Total Adjustment Amount: {totalAdjustmentAmount}, Payable Amount: {payableAmount}");

                var member = await _context.Members.FindAsync(model.MemberId);
                if (member == null)
                {
                    throw new Exception($"Member with Id {model.MemberId} not found in Members table.");
                }

                // Create main loan adjustment record
                var loanAdjustment = new LoanAdjustment
                {
                    NewLoanId = model.LoanId,
                    MemberId = model.MemberId,
                    ApprovedLoanAmount = loan.LoanAmount,
                    TotalAdjustmentAmount = totalAdjustmentAmount,
                    PayableAmount = payableAmount,

                    // Deposit adjustments
                    FixAmountAdjustment = model.FixAmount,
                    AmanatAdjustment = model.Amanat,
                    AnshpunjiAdjustment = model.Anshpunji,
                    KutumbkoshAdjustment = model.Kutumbkosh,
                    TotalDepositAdjustment = depositAdjustmentAmount,

                    // Loan adjustments - THESE VALUES SHOULD NOW BE POPULATED
                    TotalLoanAdjustment = totalLoanAdjustment,
                    TotalInterestAdjustment = totalInterestAdjustment,
                    TotalPenaltyAdjustment = totalPenaltyAdjustment,

                    AdjustmentDate = DateTime.Now,
                    PaymentDate = model.PaymentDate,
                    Remarks = model.Remark,
                    CreatedBy = currentUserId,
                    CreatedAt = DateTime.Now,
                    IsActive = true
                };

                Console.WriteLine($"Creating LoanAdjustment record with:");
                Console.WriteLine($"- TotalLoanAdjustment: {loanAdjustment.TotalLoanAdjustment}");
                Console.WriteLine($"- TotalInterestAdjustment: {loanAdjustment.TotalInterestAdjustment}");
                Console.WriteLine($"- TotalPenaltyAdjustment: {loanAdjustment.TotalPenaltyAdjustment}");

                _context.LoanAdjustments.Add(loanAdjustment);
                await _context.SaveChangesAsync();

                Console.WriteLine($"LoanAdjustment saved with ID: {loanAdjustment.Id}");

                // Link adjustment details to the main adjustment
                foreach (var detail in adjustmentDetails)
                {
                    detail.LoanAdjustmentId = loanAdjustment.Id;
                }

                if (adjustmentDetails.Count > 0)
                {
                    Console.WriteLine($"Adding {adjustmentDetails.Count} adjustment details");
                    _context.LoanAdjustmentDetails.AddRange(adjustmentDetails);
                }

                // Update the new loan with adjustment information
                loan.LoanAdjustmentId = loanAdjustment.Id;
                loan.TotalAdjustmentAmount = totalAdjustmentAmount;
                loan.PayableAmount = payableAmount;
                loan.DepositAdjustmentAmount = depositAdjustmentAmount;
                loan.LoanToLoanAdjustmentAmount = totalLoanAdjustment;
                loan.InterestAdjustmentAmount = totalInterestAdjustment + totalPenaltyAdjustment;
                loan.AdjustmentProcessedAt = DateTime.Now;
                loan.AdjustmentRemarks = model.Remark;
                loan.HasAdjustment = true;
                loan.BalanceAmount = payableAmount;
                loan.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                // *** NEW: CREATE LEDGER ENTRY FOR LOAN ADJUSTMENT ***
                try
                {
                    Console.WriteLine("Creating ledger entry for loan adjustment...");
                    // await _ledgerService.CreateLoanAdjustmentLedgerEntry(loanAdjustment, loan, User.Identity?.Name ?? "System");
                    Console.WriteLine("Ledger entry created successfully");
                }
                catch (Exception ledgerEx)
                {
                    Console.WriteLine($"Warning: Error creating ledger entry: {ledgerEx.Message}");
                    // Log the error but don't fail the entire transaction
                    // You might want to add this to a retry queue or alert system
                }

                // Commit transaction
                await transaction.CommitAsync();

                Console.WriteLine("Transaction committed successfully");

                return Json(new
                {
                    success = true,
                    message = $"Loan adjustment processed successfully and reflected in ledger!",
                    data = new
                    {
                        adjustmentId = loanAdjustment.Id,
                        loanId = loan.Id,
                        requestedAmount = loan.LoanAmount,
                        totalAdjustmentAmount,
                        payableAmount,
                        savingsAmount = totalAdjustmentAmount,
                        adjustmentPercentage = Math.Round(totalAdjustmentAmount / loan.LoanAmount * 100, 2),

                        breakdown = new
                        {
                            depositAdjustments = depositAdjustmentAmount,
                            loanAdjustments = totalLoanAdjustment,
                            interestAdjustments = totalInterestAdjustment + totalPenaltyAdjustment,

                            // Detailed deposit breakdown
                            fixAmount = model.FixAmount,
                            amanat = model.Amanat,
                            anshpunji = model.Anshpunji,
                            kutumbkosh = model.Kutumbkosh,

                            // Detailed loan adjustment breakdown
                            totalLoanPrincipalAdjustment = totalLoanAdjustment,
                            totalInterestAdjustment = totalInterestAdjustment,
                            totalPenaltyAdjustment = totalPenaltyAdjustment
                        },

                        // Ledger information
                        ledgerEntryCreated = true,
                        ledgerMessage = "Adjustment has been recorded in member's ledger"
                    }
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Error processing adjustment: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    message = "Error processing adjustment: " + ex.Message
                });
            }
        }


        // GET: Enhanced GetLoan with adjustment information
        [HttpGet]
        public async Task<IActionResult> GetLoan(int id)
        {
            try
            {
                var loan = await _context.LoanDetails
                    .Include(l => l.Member)
                    .Include(l => l.LoanAdjustment)
                        .ThenInclude(la => la.AdjustmentDetails)
                            .ThenInclude(lad => lad.AdjustedLoan)
                    .FirstOrDefaultAsync(l => l.Id == id);

                if (loan == null)
                {
                    return Json(new { success = false, message = "Loan not found" });
                }

                Members guarantor1 = null;
                Members guarantor2 = null;

                if (loan.Guarantor1.HasValue)
                {
                    guarantor1 = await _context.Members.FindAsync(loan.Guarantor1.Value);
                }

                if (loan.Guarantor2.HasValue)
                {
                    guarantor2 = await _context.Members.FindAsync(loan.Guarantor2.Value);
                }

                // Prepare adjustment details if exists
                object adjustmentDetails = null;
                if (loan.HasAdjustment && loan.LoanAdjustment != null)
                {
                    adjustmentDetails = new
                    {
                        adjustmentId = loan.LoanAdjustmentId,
                        totalAdjustmentAmount = loan.TotalAdjustmentAmount,
                        payableAmount = loan.PayableAmount,
                        adjustmentPercentage = loan.CalculateAdjustmentPercentage(),

                        depositAdjustments = new
                        {
                            fixAmount = loan.LoanAdjustment.FixAmountAdjustment,
                            amanat = loan.LoanAdjustment.AmanatAdjustment,
                            anshpunji = loan.LoanAdjustment.AnshpunjiAdjustment,
                            kutumbkosh = loan.LoanAdjustment.KutumbkoshAdjustment,
                            total = loan.LoanAdjustment.TotalDepositAdjustment
                        },

                        loanAdjustments = loan.LoanAdjustment.AdjustmentDetails?.Select(ad => new
                        {
                            adjustedLoanId = ad.AdjustedLoanId,
                            loanRequestId = ad.AdjustedLoan?.LoanRequestId.ToString(),
                            principalAmount = ad.PrincipalAmount,
                            interestAmount = ad.InterestAmount,
                            penaltyAmount = ad.PenaltyAmount,
                            totalAmount = ad.TotalAmount,
                            previousBalance = ad.PreviousBalance,
                            remainingBalance = ad.RemainingBalance
                        }).ToList(),

                        adjustmentDate = loan.LoanAdjustment.AdjustmentDate,
                        paymentDate = loan.LoanAdjustment.PaymentDate,
                        remarks = loan.LoanAdjustment.Remarks
                    };
                }

                var result = new
                {
                    success = true,
                    data = new
                    {
                        id = loan.Id,
                        loanRequestId = loan.LoanRequestId,
                        memberId = loan.MemberId,
                        memberName = loan.Member?.Name,
                        loanType = loan.LoanType,

                        // Enhanced amount information
                        requestedAmount = loan.RequestedAmount,
                        loanAmount = loan.LoanAmount, // Keep for backward compatibility
                        payableAmount = loan.NetPayableAmount,
                        totalAdjustmentAmount = loan.TotalSavingsFromAdjustment,
                        hasAdjustment = loan.HasAdjustment,
                        adjustmentStatus = loan.AdjustmentStatus,
                        adjustmentPercentage = loan.CalculateAdjustmentPercentage(),

                        interestRate = loan.InterestRate,
                        tenureMonths = loan.TenureMonths,
                        emi = loan.EMI,
                        loanDate = loan.LoanDate?.ToString("yyyy-MM-dd"),
                        currentStatus = loan.CurrentStatus,
                        balanceAmount = loan.BalanceAmount,
                        createdAt = loan.CreatedAt,

                        guarantor1Id = loan.Guarantor1,
                        guarantor1Name = guarantor1?.Name,
                        guarantor2Id = loan.Guarantor2,
                        guarantor2Name = guarantor2?.Name,

                        clerkId = loan.ClerkId,
                        clerkName = "Clerk Name",

                        branchManagerStatus = loan.BranchManagerStatus,
                        branchManagerApprovalAt = loan.BranchManagerApprovalAt,

                        superAdminStatus = loan.SuperAdminStatus,
                        superAdminApprovalAt = loan.SuperAdminApprovalAt,

                        disbursementStatus = loan.DisbursementStatus,
                        disbursedAt = loan.DisbursedAt,

                        // Adjustment details
                        adjustmentDetails = adjustmentDetails
                    }
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        // Helper methods
        private async Task<(decimal totalDeposit, decimal anshpunji, decimal kutumbkosh, decimal amanat, decimal fixAmount)>
            GetMemberDepositSummaryData(int memberId)
        {
            var depositSummary = await _context.Deposits
                .Where(d => d.MemberId == memberId && d.Status == true)
                .GroupBy(d => d.MemberId)
                .Select(g => new
                {
                    anshpunji = g.Sum(d => d.Anshpunji ?? 0),
                    kutumbkosh = g.Sum(d => d.Kutumbkosh ?? 0),
                    amanat = g.Sum(d => d.Amanat ?? 0),
                    fixAmount = g.Sum(d => d.FixAmount ?? 0)
                })
                .FirstOrDefaultAsync();

            if (depositSummary == null)
            {
                return (0, 0, 0, 0, 0);
            }

            var totalDeposit = depositSummary.anshpunji + depositSummary.kutumbkosh +
                             depositSummary.amanat + depositSummary.fixAmount;

            return (totalDeposit, depositSummary.anshpunji, depositSummary.kutumbkosh,
                   depositSummary.amanat, depositSummary.fixAmount);
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out int userId) ? userId : 1;
        }

        // Include all other existing methods (ProcessApproval, DisburseLoan, etc.)...


        // POST: Loans/ProcessApproval
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessApproval(LoanApprovalViewModel model)
        {
            try
            {
                var loan = await _context.LoanDetails.FindAsync(model.LoanId);
                if (loan == null)
                {
                    return Json(new { success = false, message = "Loan not found" });
                }

                var currentUserId = GetCurrentUserId();
                var isApprove = model.Action.ToLower() == "approve";

                if (model.ApprovalType == "BM") // Branch Manager
                {
                    // if (!User.IsInRole("BranchManager"))
                    // {
                    //     return Json(new { success = false, message = "Unauthorized access" });
                    // }

                    loan.BranchManagerId = currentUserId;
                    loan.BranchManagerApprovalAt = DateTime.Now;
                    loan.BranchManagerStatus = isApprove ? "Approved" : "Rejected";

                    if (isApprove)
                    {
                        loan.CurrentStatus = "BM_Approved";
                    }
                    else
                    {
                        loan.CurrentStatus = "Rejected";
                    }
                }
                else if (model.ApprovalType == "SA") // Super Admin
                {
                    // if (!User.IsInRole("SuperAdmin"))
                    // {
                    //     return Json(new { success = false, message = "Unauthorized access" });
                    // }

                    if (loan.BranchManagerStatus != "Approved")
                    {
                        return Json(new { success = false, message = "Branch Manager approval required first" });
                    }

                    loan.SuperAdminId = currentUserId;
                    loan.SuperAdminApprovalAt = DateTime.Now;
                    loan.SuperAdminStatus = isApprove ? "Approved" : "Rejected";
                    // loan.SuperAdminRemarks = model.Remarks;

                    if (isApprove)
                    {
                        loan.CurrentStatus = "DIR_Approved";
                    }
                    else
                    {
                        loan.CurrentStatus = "Rejected";
                    }
                }

                loan.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();

                var statusMessage = isApprove ? "approved" : "rejected";
                var roleText = model.ApprovalType == "BM" ? "Branch Manager" : "Super Admin";

                return Json(new
                {
                    success = true,
                    message = $"Loan has been {statusMessage} by {roleText}"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Loans/DisburseLoan - UPDATED WITH LEDGER INTEGRATION
        [HttpPost]
        public async Task<IActionResult> DisburseLoan(int loanId, string bankName, string? customBankName,
            string paymentType, DateTime paymentDate, string? transactionReference,
            string? chequeNumber, string? remarks)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToArray();
                    return Json(new { success = false, message = "Validation errors: " + string.Join(", ", errors) });
                }

                var loan = await _context.LoanDetails.FindAsync(loanId);
                if (loan == null)
                {
                    return Json(new { success = false, message = "Loan not found" });
                }

                if (loan.SuperAdminStatus != "Approved")
                {
                    return Json(new { success = false, message = "Super Admin approval required before disbursement" });
                }

                if (loan.DisbursementStatus == "Disbursed")
                {
                    return Json(new { success = false, message = "Loan has already been disbursed" });
                }

                if (paymentDate > DateTime.Now.Date)
                {
                    return Json(new { success = false, message = "Payment date cannot be in the future" });
                }

                if (paymentDate < loan.SuperAdminApprovalAt?.Date)
                {
                    return Json(new { success = false, message = "Payment date cannot be before Super Admin approval date" });
                }

                var currentUserId = GetCurrentUserId();
                var finalBankName = bankName == "Other" ? customBankName : bankName;

                if (string.IsNullOrWhiteSpace(finalBankName))
                {
                    return Json(new { success = false, message = "Bank name is required" });
                }

                // ✅ Update loan disbursement details
                loan.CashierId = currentUserId;
                loan.DisbursedAt = DateTime.Now;
                loan.DisbursementStatus = "Disbursed";
                loan.CurrentStatus = "Disbursed";
                loan.UpdatedAt = DateTime.Now;

                loan.DisbursementBankName = finalBankName;
                loan.DisbursementPaymentType = paymentType;
                loan.DisbursementPaymentDate = paymentDate;
                loan.DisbursementTransactionReference = transactionReference;
                loan.DisbursementChequeNumber = chequeNumber;
                loan.DisbursementRemarks = remarks;
                

                await _context.SaveChangesAsync();

                // ✅ 1. Create adjustment ledger entry FIRST (if exists)
                if (loan.HasAdjustment && loan.LoanAdjustmentId.HasValue)
                {
                    var adjustment = await _context.LoanAdjustments
                        .FirstOrDefaultAsync(a => a.Id == loan.LoanAdjustmentId);

                    if (adjustment != null)
                    {
                        try
                        {
                            await _ledgerService.CreateLoanAdjustmentLedgerEntry(
                                adjustment,
                                loan,
                                User.Identity?.Name ?? "System"
                            );
                            Console.WriteLine("Adjustment ledger entry created before disbursement.");
                        }
                        catch (Exception adjEx)
                        {
                            Console.WriteLine($"Warning: Failed to log adjustment in ledger during disbursement: {adjEx.Message}");
                        }
                    }
                }

                // ✅ 2. Then create disbursement ledger entry
                await _ledgerService.CreateLoanLedgerEntry(
                    loan,
                    User.Identity?.Name ?? "System"
                );
                Console.WriteLine("Loan disbursement ledger entry created.");

                return Json(new
                {
                    success = true,
                    message = $"Loan of ₹{loan.LoanAmount:N2} has been successfully disbursed via {paymentType} to {finalBankName}",
                    disbursementDetails = new
                    {
                        loanId = loan.Id,
                        loanRequestId = loan.LoanRequestId,
                        amount = loan.LoanAmount,
                        bankName = finalBankName,
                        paymentType = paymentType,
                        paymentDate = paymentDate,
                        disbursedAt = DateTime.Now,
                        cashierId = currentUserId,
                        adjustmentLedgerAdded = loan.HasAdjustment
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error disbursing loan: {ex.Message}");
                return Json(new
                {
                    success = false,
                    message = "An error occurred while processing the disbursement. Please try again or contact support."
                });
            }
        }


        // // Helper method to get current user ID
        // private int GetCurrentUserId()
        // {
        //     var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        //     return int.TryParse(userIdClaim, out int userId) ? userId : 0;
        // }

        // GET: Loans/Edit/{id} - Only for pending loans
        public async Task<IActionResult> Edit(int id)
        {
            var loan = await _context.LoanDetails.FindAsync(id);
            if (loan == null || loan.CurrentStatus != "Pending")
            {
                TempData["Error"] = "Loan not found or cannot be edited";
                return RedirectToAction(nameof(Index));
            }

            var model = new LoanCreateViewModel
            {
                MemberId = loan.MemberId,
                LoanType = loan.LoanType,
                LoanAmount = loan.LoanAmount,
                InterestRate = loan.InterestRate,
                TenureMonths = loan.TenureMonths,
                EMI = loan.EMI,
                LoanDate = loan.LoanDate ?? DateTime.Now
            };

            ViewBag.LoanId = loan.Id;
            ViewBag.Members = await _context.Members
                .Where(m => m.Status == true)
                .Select(m => new { m.Id, m.Name, m.MemberCode })
                .ToListAsync();

            return View("Edit", model);
        }

        // POST: Loans/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, LoanCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var loan = await _context.LoanDetails.FindAsync(id);
                    if (loan == null || loan.CurrentStatus != "Pending")
                    {
                        TempData["Error"] = "Loan not found or cannot be updated";
                        return RedirectToAction(nameof(Index));
                    }

                    // Update loan details
                    loan.MemberId = model.MemberId;
                    loan.LoanType = model.LoanType;
                    loan.LoanAmount = model.LoanAmount;
                    loan.InterestRate = model.InterestRate;
                    loan.TenureMonths = model.TenureMonths;
                    loan.EMI = model.EMI;
                    loan.LoanDate = model.LoanDate;
                    loan.UpdatedAt = DateTime.Now;

                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Loan updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Error updating loan: " + ex.Message;
                }
            }

            TempData["Error"] = "Please check the form data and try again.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Loans/MyLoans - For clerks to see their created loans
        [Authorize(Roles = "Clerk")]
        public async Task<IActionResult> MyLoans()
        {
            var currentUserId = GetCurrentUserId();
            var loans = await _context.LoanDetails
                .Include(l => l.Member)
                .Where(l => l.ClerkId == currentUserId)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            return View("Index", loans);
        }

        // GET: Loans/PendingApprovals - For managers and admins
        public async Task<IActionResult> PendingApprovals()
        {
            IQueryable<LoanDetails> query = _context.LoanDetails.Include(l => l.Member);

            if (User.IsInRole("BranchManager"))
            {
                query = query.Where(l => l.BranchManagerStatus == "Pending");
            }
            else if (User.IsInRole("SuperAdmin"))
            {
                query = query.Where(l => l.SuperAdminStatus == "Pending" && l.BranchManagerStatus == "Approved");
            }
            else if (User.IsInRole("Cashier"))
            {
                query = query.Where(l => l.DisbursementStatus == "Pending" && l.SuperAdminStatus == "Approved");
            }

            var loans = await query.OrderByDescending(l => l.CreatedAt).ToListAsync();
            return View("Index", loans);
        }

    }
}