using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LMS_WEB_APP.Services
{
    public interface ILedgerService
    {
        Task CreateDepositLedgerEntry(Deposit deposit, string createdBy);
        Task CreateLoanLedgerEntry(LoanDetails loan, string createdBy);
        Task CreateAdjustmentLedgerEntry(int memberId, decimal amount, string reason, string createdBy);
        Task CreateReversalLedgerEntry(int originalLedgerId, string reason, string createdBy);

        Task CreateLoanAdjustmentLedgerEntry(LoanAdjustment adjustment, LoanDetails loan, string createdBy);

        Task<decimal> GetMemberBalance(int memberId);
        Task<List<Ledger>> GetMemberLedgerHistory(int memberId, DateTime? fromDate = null, DateTime? toDate = null);
        Task<bool> ValidateLedgerBalance(int memberId);
    }

    public class LedgerService : ILedgerService
    {
        private readonly ApplicationDbContext _context;

        public LedgerService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task CreateDepositLedgerEntry(Deposit deposit, string createdBy)
        {
            try
            {
                // Get member details
                var member = await _context.Members.FindAsync(deposit.MemberId);
                if (member == null) return;

                // Get current member balance
                var currentBalance = await GetMemberBalance(deposit.MemberId);

                // Create ledger entry for deposit (Credit)
                var ledgerEntry = new Ledger
                {
                    TransactionId = $"DEP-{deposit.Id}-{DateTime.Now:yyyyMMddHHmmss}",
                    MemberId = deposit.MemberId,
                    MemberCode = int.TryParse(member.MemberCode, out int code) ? code : 0,
                    MemberName = member.Name,
                    Particulars = GetDepositParticulars(deposit.Particulars),
                    DebitAmount = 0,
                    CreditAmount = deposit.Amount,
                    Balance = currentBalance + deposit.Amount,
                    LoanId = deposit.LoanId,
                    PaymentMethod = deposit.ReceiptType,
                    
                    // Financial Categories based on deposit type
                    LoanAmountReceipt = deposit.LoanAmount,
                    InterestAmountReceipt = deposit.Interest,
                    FixAmountReceipt = deposit.FixAmount,
                    AmanatReceipt = deposit.Amanat,
                    KutumbkoshReceipt = deposit.Kutumbkosh,
                    AnshpunjiReceipt = deposit.Anshpunji,
                    
                    Status = true,
                    TransactionDate = deposit.DepositDate,
                    CreatedDate = DateTime.Now,
                    CreatedBy = createdBy
                };

                _context.Ledgers.Add(ledgerEntry);
                await _context.SaveChangesAsync();

                // Update balances in related tables if needed
                await UpdateMemberBalances(deposit.MemberId, deposit);
            }
            catch (Exception ex)
            {
                // Log the error - you might want to use ILogger here
                Console.WriteLine($"Error creating deposit ledger entry: {ex.Message}");
                throw;
            }
        }

        public async Task CreateLoanLedgerEntry(LoanDetails loan, string createdBy)
        {
            try
            {
                // Get member details
                var member = await _context.Members.FindAsync(loan.MemberId);
                if (member == null) return;

                // Only create ledger entry when loan is disbursed
                if (loan.DisbursementStatus != "Disbursed") return;

                // Get current member balance
                var currentBalance = await GetMemberBalance(loan.MemberId);

                // Create ledger entry for loan disbursement (Debit)
                var ledgerEntry = new Ledger
                {
                    TransactionId = $"LOAN-{loan.Id}-{DateTime.Now:yyyyMMddHHmmss}",
                    MemberId = loan.MemberId,
                    MemberCode = int.TryParse(member.MemberCode, out int code) ? code : 0,
                    MemberName = member.Name,
                    Particulars = $"Loan Disbursement - {loan.LoanType}",
                    DebitAmount = loan.LoanAmount,
                    CreditAmount = 0,
                    Balance = currentBalance - loan.LoanAmount,
                    LoanId = loan.Id,
                    PaymentMethod = loan.DisbursementPaymentType ?? "Bank Transfer",
                    
                    // Financial Categories for loan disbursement
                    LoanAmountPayment = loan.LoanAmount,
                    
                    Status = true,
                    TransactionDate = loan.DisbursedAt?.Date ?? DateTime.Now.Date,
                    CreatedDate = DateTime.Now,
                    CreatedBy = createdBy
                };

                _context.Ledgers.Add(ledgerEntry);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Log the error
                Console.WriteLine($"Error creating loan ledger entry: {ex.Message}");
                throw;
            }
        }

        // NEW: Create loan adjustment ledger entries
        public async Task CreateLoanAdjustmentLedgerEntry(LoanAdjustment adjustment, LoanDetails loan, string createdBy)
        {
            try
            {
                // Get member details
                var member = await _context.Members.FindAsync(adjustment.MemberId);
                if (member == null) 
                {
                    Console.WriteLine($"Member with ID {adjustment.MemberId} not found");
                    return;
                }

                // Get current member balance
                var currentBalance = await GetMemberBalance(adjustment.MemberId);

                // Create comprehensive adjustment ledger entry
                var ledgerEntry = new Ledger
                {
                    TransactionId = $"LADJ-{adjustment.Id}-{DateTime.Now:yyyyMMddHHmmss}",
                    MemberId = adjustment.MemberId,
                    MemberCode = int.TryParse(member.MemberCode, out int code) ? code : 0,
                    MemberName = member.Name,
                    Particulars = $"Loan Adjustment - ID: {adjustment.NewLoanId}",
                    DebitAmount = 0, // Adjustment reduces the payable amount, so it's a credit to member
                    CreditAmount = adjustment.TotalAdjustmentAmount,
                    Balance = currentBalance + adjustment.TotalAdjustmentAmount,
                    LoanId = adjustment.NewLoanId,
                    PaymentMethod = "Loan Adjustment",
                    
                    // Financial Categories - Deposit Adjustments (Credits/Receipts)
                    FixAmountReceipt = adjustment.FixAmountAdjustment > 0 ? adjustment.FixAmountAdjustment : null,
                    AmanatReceipt = adjustment.AmanatAdjustment > 0 ? adjustment.AmanatAdjustment : null,
                    KutumbkoshReceipt = adjustment.KutumbkoshAdjustment > 0 ? adjustment.KutumbkoshAdjustment : null,
                    AnshpunjiReceipt = adjustment.AnshpunjiAdjustment > 0 ? adjustment.AnshpunjiAdjustment : null,
                    
                    // Loan-to-Loan Adjustments (if any)
                    LoanAmountReceipt = adjustment.TotalLoanAdjustment > 0 ? adjustment.TotalLoanAdjustment : null,
                    InterestAmountReceipt = (adjustment.TotalInterestAdjustment + adjustment.TotalPenaltyAdjustment) > 0 ? 
                                           (adjustment.TotalInterestAdjustment + adjustment.TotalPenaltyAdjustment) : null,
                    
                    Status = true,
                    TransactionDate = adjustment.PaymentDate ?? adjustment.AdjustmentDate,
                    CreatedDate = DateTime.Now,
                    CreatedBy = createdBy
                };

                _context.Ledgers.Add(ledgerEntry);
                await _context.SaveChangesAsync();

                Console.WriteLine($"Loan adjustment ledger entry created: ID={ledgerEntry.Id}, TransactionId={ledgerEntry.TransactionId}");

                // Optional: Create individual ledger entries for each adjusted loan (if you want detailed tracking)
                if (adjustment.AdjustmentDetails != null && adjustment.AdjustmentDetails.Count > 0)
                {
                    await CreateIndividualLoanAdjustmentEntries(adjustment, member, createdBy);
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating loan adjustment ledger entry: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                throw;
            }
        }

        // Helper method to create individual entries for each adjusted loan
        private async Task CreateIndividualLoanAdjustmentEntries(LoanAdjustment adjustment, Members member, string createdBy)
        {
            try
            {
                foreach (var detail in adjustment.AdjustmentDetails)
                {
                    var adjustedLoan = await _context.LoanDetails.FindAsync(detail.AdjustedLoanId);
                    if (adjustedLoan == null) continue;

                    var currentBalance = await GetMemberBalance(adjustment.MemberId);
                    var totalAdjustmentForThisLoan = detail.PrincipalAmount + detail.InterestAmount + detail.PenaltyAmount;

                    var individualEntry = new Ledger
                    {
                        TransactionId = $"LADJ-DTL-{adjustment.Id}-{detail.AdjustedLoanId}-{DateTime.Now:yyyyMMddHHmmss}",
                        MemberId = adjustment.MemberId,
                        MemberCode = int.TryParse(member.MemberCode, out int code) ? code : 0,
                        MemberName = member.Name,
                        Particulars = $"Loan Adjustment Detail - Adjusted Loan: {adjustedLoan.LoanRequestId}",
                        DebitAmount = 0,
                        CreditAmount = totalAdjustmentForThisLoan,
                        Balance = currentBalance + totalAdjustmentForThisLoan,
                        LoanId = detail.AdjustedLoanId,
                        PaymentMethod = "Loan-to-Loan Adjustment",
                        
                        // Financial Categories for this specific adjustment
                        LoanAmountReceipt = detail.PrincipalAmount > 0 ? detail.PrincipalAmount : null,
                        InterestAmountReceipt = (detail.InterestAmount + detail.PenaltyAmount) > 0 ? 
                                               (detail.InterestAmount + detail.PenaltyAmount) : null,
                        
                        Status = true,
                        TransactionDate = adjustment.PaymentDate ?? adjustment.AdjustmentDate,
                        CreatedDate = DateTime.Now,
                        CreatedBy = createdBy
                    };

                    _context.Ledgers.Add(individualEntry);
                }

                await _context.SaveChangesAsync();
                Console.WriteLine($"Created {adjustment.AdjustmentDetails.Count} individual adjustment detail entries");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating individual loan adjustment entries: {ex.Message}");
                // Don't throw here as main adjustment entry was successful
            }
        }

        public async Task CreateAdjustmentLedgerEntry(int memberId, decimal amount, string reason, string createdBy)
        {
            try
            {
                var member = await _context.Members.FindAsync(memberId);
                if (member == null) return;

                var currentBalance = await GetMemberBalance(memberId);
                var isDebit = amount < 0;
                var absoluteAmount = Math.Abs(amount);

                var ledgerEntry = new Ledger
                {
                    TransactionId = $"ADJ-{memberId}-{DateTime.Now:yyyyMMddHHmmss}",
                    MemberId = memberId,
                    MemberCode = int.TryParse(member.MemberCode, out int code) ? code : 0,
                    MemberName = member.Name,
                    Particulars = $"Adjustment - {reason}",
                    DebitAmount = isDebit ? absoluteAmount : 0,
                    CreditAmount = isDebit ? 0 : absoluteAmount,
                    Balance = currentBalance + amount,
                    PaymentMethod = "Adjustment",
                    Status = true,
                    TransactionDate = DateTime.Now.Date,
                    CreatedDate = DateTime.Now,
                    CreatedBy = createdBy
                };

                _context.Ledgers.Add(ledgerEntry);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating adjustment ledger entry: {ex.Message}");
                throw;
            }
        }

        public async Task CreateReversalLedgerEntry(int originalLedgerId, string reason, string createdBy)
        {
            try
            {
                var originalEntry = await _context.Ledgers.FindAsync(originalLedgerId);
                if (originalEntry == null) return;

                var currentBalance = await GetMemberBalance(originalEntry.MemberId);

                var reversalEntry = new Ledger
                {
                    TransactionId = $"REV-{originalLedgerId}-{DateTime.Now:yyyyMMddHHmmss}",
                    MemberId = originalEntry.MemberId,
                    MemberCode = originalEntry.MemberCode,
                    MemberName = originalEntry.MemberName,
                    Particulars = $"Reversal - {reason}",
                    DebitAmount = originalEntry.CreditAmount, // Reverse the amounts
                    CreditAmount = originalEntry.DebitAmount,
                    Balance = currentBalance - originalEntry.CreditAmount + originalEntry.DebitAmount,
                    LoanId = originalEntry.LoanId,
                    PaymentMethod = "Reversal",
                    Status = true,
                    TransactionDate = DateTime.Now.Date,
                    CreatedDate = DateTime.Now,
                    CreatedBy = createdBy
                };

                _context.Ledgers.Add(reversalEntry);

                // Mark original entry as reversed (you might want to add a IsReversed field to Ledger model)
                originalEntry.UpdatedDate = DateTime.Now;
                originalEntry.UpdatedBy = createdBy;

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating reversal ledger entry: {ex.Message}");
                throw;
            }
        }

        public async Task<decimal> GetMemberBalance(int memberId)
        {
            try
            {
                var balance = await _context.Ledgers
                    .Where(l => l.MemberId == memberId && l.Status == true)
                    .OrderByDescending(l => l.CreatedDate)
                    .Select(l => l.Balance)
                    .FirstOrDefaultAsync();

                return balance;
            }
            catch
            {
                return 0;
            }
        }

        public async Task<List<Ledger>> GetMemberLedgerHistory(int memberId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.Ledgers
                .Where(l => l.MemberId == memberId && l.Status == true);

            if (fromDate.HasValue)
                query = query.Where(l => l.TransactionDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(l => l.TransactionDate <= toDate.Value);

            return await query
                .OrderByDescending(l => l.TransactionDate)
                .ThenByDescending(l => l.CreatedDate)
                .ToListAsync();
        }

        public async Task<bool> ValidateLedgerBalance(int memberId)
        {
            try
            {
                var ledgerEntries = await _context.Ledgers
                    .Where(l => l.MemberId == memberId && l.Status == true)
                    .OrderBy(l => l.CreatedDate)
                    .ToListAsync();

                decimal runningBalance = 0;
                foreach (var entry in ledgerEntries)
                {
                    runningBalance += entry.CreditAmount - entry.DebitAmount;
                    
                    if (Math.Abs(entry.Balance - runningBalance) > 0.01m) // Allow for minor rounding differences
                    {
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private string GetDepositParticulars(string originalParticulars)
        {
            return originalParticulars switch
            {
                "LoanRepayment" => "Loan Repayment",
                "FixDeposit" => "Fixed Deposit",
                "Amanat" => "Amanat Deposit",
                "Kutumbkosh" => "Kutumbkosh Deposit",
                "Anshpunji" => "Anshpunji Deposit",
                "Interest" => "Interest Payment",
                "BulkUpload" => "Bulk Deposit Upload",
                _ => originalParticulars
            };
        }

        private async Task UpdateMemberBalances(int memberId, Deposit deposit)
        {
            // This method can be used to update summary balances in member table
            // if you have such fields in your Members model
            try
            {
                // Example: Update member's total deposits, loan balance, etc.
                // You can implement this based on your business requirements
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating member balances: {ex.Message}");
                // Don't throw here as it's supplementary functionality
            }
        }
    }
}