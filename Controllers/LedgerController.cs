using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using System.Security.Claims;
using System.Text;

namespace LMS_WEB_APP.Controllers
{
    public class LedgerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LedgerController> _logger;

        public LedgerController(ApplicationDbContext context, ILogger<LedgerController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Ledger
        public async Task<IActionResult> Index()
        {
            // Load members for dropdown
            ViewBag.Members = await _context.Members
                .Where(m => m.Status)
                .OrderBy(m => m.Name)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = $"{m.Name} ({m.MemberCode})"
                }).ToListAsync();

            return View(new List<Ledger>());
        }

        // AJAX: Get Ledger Data
        [HttpGet]
        public async Task<IActionResult> GetLedgerData(string searchString, int? memberId,
            DateTime? fromDate, DateTime? toDate, int page = 1, int pageSize = 20)
        {
            try
            {
                var query = _context.Ledgers
                    .Include(l => l.Member)
                    .Include(l => l.LoanDetails)
                    .Where(l => l.Status)
                    .AsQueryable();

                // Apply filters
                if (!string.IsNullOrEmpty(searchString))
                {
                    query = query.Where(l =>
                        l.TransactionId.Contains(searchString) ||
                        l.MemberName.Contains(searchString) ||
                        l.Particulars.Contains(searchString));
                }

                if (memberId.HasValue)
                {
                    query = query.Where(l => l.MemberId == memberId.Value);
                }

                if (fromDate.HasValue)
                {
                    query = query.Where(l => l.TransactionDate >= fromDate.Value);
                }

                if (toDate.HasValue)
                {
                    query = query.Where(l => l.TransactionDate <= toDate.Value.AddDays(1).AddSeconds(-1));
                }

                // Calculate summary
                var summary = await CalculateLedgerSummary(query);

                // Get total count for pagination
                var totalRecords = await query.CountAsync();
                var totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

                // Get paginated data
                var ledgers = await query
                    .OrderByDescending(l => l.TransactionDate)
                    .ThenByDescending(l => l.CreatedDate)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                // Generate table HTML
                var tableHtml = GenerateLedgerTableHtml(ledgers, page, totalPages);

                return Json(new
                {
                    success = true,
                    tableHtml = tableHtml,
                    summary = summary,
                    totalRecords = totalRecords,
                    totalPages = totalPages,
                    currentPage = page
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading ledger data");
                return Json(new { success = false, message = "Error loading data" });
            }
        }

        // GET: Ledger/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return Json(new { success = false, message = "Invalid ID" });
            }

            var ledger = await _context.Ledgers
                .Include(l => l.Member)
                .Include(l => l.LoanDetails)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (ledger == null)
            {
                return Json(new { success = false, message = "Entry not found" });
            }

            return PartialView("_Details", ledger);
        }

        // GET: Ledger/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Members = new SelectList(await _context.Members
                .Where(m => m.Status)
                .OrderBy(m => m.Name)
                .ToListAsync(), "Id", "Name");

            ViewBag.Loans = new SelectList(await _context.LoanDetails
                .Where(l => l.CurrentStatus == "Approved")
                .ToListAsync(), "Id", "LoanNumber");

            var model = new Ledger
            {
                TransactionDate = DateTime.Now,
                TransactionId = GenerateTransactionId()
            };

            return PartialView("_Create", model);
        }

        // POST: Ledger/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Ledger ledger)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Get member details
                    var member = await _context.Members.FindAsync(ledger.MemberId);
                    if (member != null)
                    {
                        // ledger.MemberCode = member.MemberCode;
                        ledger.MemberName = member.Name;
                    }

                    // Calculate balance
                    var previousBalance = await GetPreviousBalance(ledger.MemberId);
                    ledger.Balance = previousBalance + ledger.CreditAmount - ledger.DebitAmount;

                    // Set audit fields
                    ledger.CreatedDate = DateTime.Now;
                    ledger.CreatedBy = User.Identity?.Name ?? "System";
                    ledger.TransactionId = GenerateTransactionId();

                    _context.Add(ledger);
                    await _context.SaveChangesAsync();

                    return Json(new { success = true, message = "Ledger entry created successfully!" });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating ledger entry");
                    return Json(new { success = false, message = "An error occurred while saving the entry." });
                }
            }

            // Return validation errors
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            return Json(new { success = false, message = "Validation failed", errors = errors });
        }

        // GET: Ledger/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return Json(new { success = false, message = "Invalid ID" });
            }

            var ledger = await _context.Ledgers.FindAsync(id);
            if (ledger == null)
            {
                return Json(new { success = false, message = "Entry not found" });
            }

            ViewBag.Members = new SelectList(await _context.Members
                .Where(m => m.Status)
                .ToListAsync(), "Id", "Name", ledger.MemberId);

            ViewBag.Loans = new SelectList(await _context.LoanDetails
                .Where(l => l.CurrentStatus == "Approved")
                .ToListAsync(), "Id", "LoanNumber", ledger.LoanId);

            return PartialView("_Edit", ledger);
        }

        // POST: Ledger/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Ledger ledger)
        {
            if (id != ledger.Id)
            {
                return Json(new { success = false, message = "Invalid ID" });
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Get member details
                    var member = await _context.Members.FindAsync(ledger.MemberId);
                    if (member != null)
                    {
                        // ledger.MemberCode = member.MemberCode;
                        ledger.MemberName = member.Name;
                    }

                    // Recalculate balance
                    var previousBalance = await GetPreviousBalance(ledger.MemberId, ledger.Id);
                    ledger.Balance = previousBalance + ledger.CreditAmount - ledger.DebitAmount;

                    // Set audit fields
                    ledger.UpdatedDate = DateTime.Now;
                    ledger.UpdatedBy = User.Identity?.Name ?? "System";

                    _context.Update(ledger);
                    await _context.SaveChangesAsync();

                    return Json(new { success = true, message = "Ledger entry updated successfully!" });
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LedgerExists(ledger.Id))
                    {
                        return Json(new { success = false, message = "Entry not found" });
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating ledger entry");
                    return Json(new { success = false, message = "An error occurred while updating the entry." });
                }
            }

            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            return Json(new { success = false, message = "Validation failed", errors = errors });
        }

        // POST: Ledger/Delete/5
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var ledger = await _context.Ledgers.FindAsync(id);
                if (ledger == null)
                {
                    return Json(new { success = false, message = "Entry not found" });
                }

                // Soft delete
                ledger.Status = false;
                ledger.UpdatedDate = DateTime.Now;
                ledger.UpdatedBy = User.Identity?.Name ?? "System";

                _context.Update(ledger);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Ledger entry deleted successfully!" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting ledger entry");
                return Json(new { success = false, message = "Error deleting entry" });
            }
        }

        // Helper Methods
        private async Task<decimal> GetPreviousBalance(int memberId, int? excludeId = null)
        {
            var query = _context.Ledgers
                .Where(l => l.MemberId == memberId && l.Status);

            if (excludeId.HasValue)
            {
                query = query.Where(l => l.Id != excludeId.Value);
            }

            var lastEntry = await query
                .OrderByDescending(l => l.TransactionDate)
                .ThenByDescending(l => l.CreatedDate)
                .FirstOrDefaultAsync();

            return lastEntry?.Balance ?? 0;
        }

        private string GenerateTransactionId()
        {
            return $"TXN{DateTime.Now:yyyyMMddHHmmss}{new Random().Next(1000, 9999)}";
        }

        private bool LedgerExists(int id)
        {
            return _context.Ledgers.Any(e => e.Id == id);
        }

        private async Task<dynamic> CalculateLedgerSummary(IQueryable<Ledger> query)
        {
            var summary = await query
                .GroupBy(l => 1)
                .Select(g => new
                {
                    TotalDebit = g.Sum(l => l.DebitAmount),
                    TotalCredit = g.Sum(l => l.CreditAmount),
                    TransactionCount = g.Count()
                })
                .FirstOrDefaultAsync();

            return new
            {
                totalDebit = summary?.TotalDebit ?? 0,
                totalCredit = summary?.TotalCredit ?? 0,
                netBalance = (summary?.TotalCredit ?? 0) - (summary?.TotalDebit ?? 0),
                transactionCount = summary?.TransactionCount ?? 0
            };
        }


        // Add this method to your LedgerController

        // GET: Ledger/ViewLoanDetails/5
        [HttpGet]
        public async Task<IActionResult> ViewLoanDetails(int loanId)
        {
            try
            {
                var loan = await _context.LoanDetails
                    .Include(l => l.Member)
                    .Include(l => l.LoanAdjustment)
                        .ThenInclude(la => la.AdjustmentDetails)
                            .ThenInclude(lad => lad.AdjustedLoan)
                    .FirstOrDefaultAsync(l => l.Id == loanId);

                if (loan == null)
                {
                    return Json(new { success = false, message = "Loan not found" });
                }

                // Get related ledger entries
                var ledgerEntries = await _context.Ledgers
                    .Where(l => l.LoanId == loanId && l.Status)
                    .OrderByDescending(l => l.TransactionDate)
                    .ThenByDescending(l => l.CreatedDate)
                    .Select(l => new
                    {
                        id = l.Id,
                        transactionId = l.TransactionId,
                        transactionDate = l.TransactionDate,
                        particulars = l.Particulars,
                        debitAmount = l.DebitAmount,
                        creditAmount = l.CreditAmount,
                        balance = l.Balance,
                        paymentMethod = l.PaymentMethod,
                        createdBy = l.CreatedBy,
                        createdDate = l.CreatedDate
                    })
                    .ToListAsync();

                var result = new
                {
                    success = true,
                    loan = new
                    {
                        id = loan.Id,
                        loanRequestId = loan.LoanRequestId,
                        memberName = loan.Member?.Name,
                        loanType = loan.LoanType,
                        loanAmount = loan.LoanAmount,
                        payableAmount = loan.NetPayableAmount,
                        balanceAmount = loan.BalanceAmount,
                        currentStatus = loan.CurrentStatus,
                        hasAdjustment = loan.HasAdjustment,
                        totalAdjustmentAmount = loan.TotalAdjustmentAmount,
                        adjustmentPercentage = loan.CalculateAdjustmentPercentage(),
                        createdAt = loan.CreatedAt,
                        disbursedAt = loan.DisbursedAt
                    },
                    ledgerEntries = ledgerEntries,
                    adjustmentDetails = loan.HasAdjustment && loan.LoanAdjustment != null ? new
                    {
                        adjustmentId = loan.LoanAdjustmentId,
                        totalAdjustmentAmount = loan.LoanAdjustment.TotalAdjustmentAmount,
                        depositAdjustments = new
                        {
                            fixAmount = loan.LoanAdjustment.FixAmountAdjustment,
                            amanat = loan.LoanAdjustment.AmanatAdjustment,
                            anshpunji = loan.LoanAdjustment.AnshpunjiAdjustment,
                            kutumbkosh = loan.LoanAdjustment.KutumbkoshAdjustment,
                            total = loan.LoanAdjustment.TotalDepositAdjustment
                        },
                        loanAdjustments = new
                        {
                            totalLoanAdjustment = loan.LoanAdjustment.TotalLoanAdjustment,
                            totalInterestAdjustment = loan.LoanAdjustment.TotalInterestAdjustment,
                            totalPenaltyAdjustment = loan.LoanAdjustment.TotalPenaltyAdjustment
                        },
                        adjustmentDate = loan.LoanAdjustment.AdjustmentDate,
                        paymentDate = loan.LoanAdjustment.PaymentDate,
                        remarks = loan.LoanAdjustment.Remarks
                    } : null
                };

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading loan details from ledger");
                return Json(new { success = false, message = "Error loading loan details" });
            }
        }

        // Also add this method to get adjustment summary for the ledger interface
        [HttpGet]
        public async Task<IActionResult> GetAdjustmentSummary(int memberId, DateTime? fromDate = null, DateTime? toDate = null)
        {
            try
            {
                var query = _context.Ledgers
                    .Where(l => l.MemberId == memberId &&
                               l.Status &&
                               l.TransactionId.StartsWith("LADJ-"));

                if (fromDate.HasValue)
                    query = query.Where(l => l.TransactionDate >= fromDate.Value);

                if (toDate.HasValue)
                    query = query.Where(l => l.TransactionDate <= toDate.Value);

                var adjustments = await query
                    .OrderByDescending(l => l.TransactionDate)
                    .Select(l => new
                    {
                        transactionId = l.TransactionId,
                        transactionDate = l.TransactionDate,
                        totalAdjustment = l.CreditAmount,
                        loanId = l.LoanId,
                        fixAmountAdjustment = l.FixAmountReceipt,
                        amanatAdjustment = l.AmanatReceipt,
                        kutumbkoshAdjustment = l.KutumbkoshReceipt,
                        anshpunjiAdjustment = l.AnshpunjiReceipt,
                        loanToLoanAdjustment = l.LoanAmountReceipt,
                        interestAdjustment = l.InterestAmountReceipt,
                        particulars = l.Particulars,
                        createdBy = l.CreatedBy,
                        createdDate = l.CreatedDate
                    })
                    .ToListAsync();

                var summary = new
                {
                    totalAdjustments = adjustments.Count,
                    totalAdjustmentAmount = adjustments.Sum(a => a.totalAdjustment),
                    totalDepositAdjustments = adjustments.Sum(a =>
                        (a.fixAmountAdjustment ?? 0) +
                        (a.amanatAdjustment ?? 0) +
                        (a.kutumbkoshAdjustment ?? 0) +
                        (a.anshpunjiAdjustment ?? 0)),
                    totalLoanAdjustments = adjustments.Sum(a =>
                        (a.loanToLoanAdjustment ?? 0) +
                        (a.interestAdjustment ?? 0))
                };

                return Json(new
                {
                    success = true,
                    adjustments = adjustments,
                    summary = summary
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading adjustment summary");
                return Json(new { success = false, message = "Error loading adjustment summary" });
            }
        }

        private string GenerateLedgerTableHtml(List<Ledger> ledgers, int currentPage, int totalPages)
        {
            var sb = new StringBuilder();

            if (ledgers.Any())
            {
                sb.Append(@"<div class='table-responsive'>
            <table id='ledgerTable' class='display table table-bordered nowrap' style='min-width: 845px'>
                <thead class='thead-dark'>
                    <tr>
                        <th>Transaction ID</th>
                        <th>Date</th>
                        <th>Member</th>
                        <th>Particulars</th>
                        <th>Debit</th>
                        <th>Credit</th>
                        <th>Balance</th>
                        <th>Payment Method</th>
                        <th>Loan Receipt</th>
                        <th>Interest Receipt</th>
                        <th>Fix Amount Receipt</th>
                        <th>Amanat Receipt</th>
                        <th>Kutumbkosh Receipt</th>
                        <th>Anshpunji Receipt</th>
                        <th>Loan Payment</th>
                        <th>Interest Payment</th>
                        <th>Fix Amount Payment</th>
                        <th>Amanat Payment</th>
                        <th>Kutumbkosh Payment</th>
                        <th>Anshpunji Payment</th>
                        <th>Created By</th>
                        <th>Created Date</th>
                        <th>Actions</th>
                    </tr>
                </thead>
                <tbody>");

                foreach (var item in ledgers)
                {
                    // Determine transaction type based on TransactionId or Particulars
                    var transactionType = GetTransactionTypeDisplay(item);
                    var badgeClass = GetTransactionBadgeClass(item);

                    sb.AppendFormat(@"
                <tr class='{0}'>
                    <td>
                        <span class='badge {1}'>{2}</span>
                        {3}
                    </td>
                    <td>{4:dd/MM/yyyy}</td>
                    <td>
                        <strong>{5}</strong>
                        <br><small class='text-muted'>Code: {6}</small>
                    </td>
                    <td>
                        <div>
                            <strong>{7}</strong>
                            {8}
                        </div>
                    </td>
                    <td class='text-right'>",
                        GetRowClass(item),
                        badgeClass,
                        item.TransactionId,
                        transactionType.Item2, // Additional info like adjustment icon
                        item.TransactionDate,
                        item.MemberName,
                        item.MemberCode,
                        item.Particulars ?? "-",
                        GetParticularsDetails(item));

                    if (item.DebitAmount > 0)
                    {
                        sb.AppendFormat("<span class='text-danger fw-bold'>₹{0:N2}</span>", item.DebitAmount);
                    }
                    else
                    {
                        sb.Append("<span class='text-muted'>-</span>");
                    }

                    sb.Append("</td><td class='text-right'>");

                    if (item.CreditAmount > 0)
                    {
                        sb.AppendFormat("<span class='text-success fw-bold'>₹{0:N2}</span>", item.CreditAmount);
                    }
                    else
                    {
                        sb.Append("<span class='text-muted'>-</span>");
                    }

                    sb.AppendFormat(@"
                    </td>
                    <td class='text-right'>
                        <span class='{0} fw-bold'>₹{1:N2}</span>
                    </td>
                    <td>
                        <span class='badge badge-outline-secondary'>{2}</span>
                    </td>",
                        item.Balance >= 0 ? "text-success" : "text-danger",
                        item.Balance,
                        item.PaymentMethod ?? "-");

                    // Financial category columns with enhanced formatting
                    sb.AppendFormat(@"
                    <td class='text-right'>{0}</td>
                    <td class='text-right'>{1}</td>
                    <td class='text-right'>{2}</td>
                    <td class='text-right'>{3}</td>
                    <td class='text-right'>{4}</td>
                    <td class='text-right'>{5}</td>
                    <td class='text-right'>{6}</td>
                    <td class='text-right'>{7}</td>
                    <td class='text-right'>{8}</td>
                    <td class='text-right'>{9}</td>
                    <td class='text-right'>{10}</td>
                    <td class='text-right'>{11}</td>",
                        FormatAmount(item.LoanAmountReceipt, "success"),
                        FormatAmount(item.InterestAmountReceipt, "info"),
                        FormatAmount(item.FixAmountReceipt, "primary"),
                        FormatAmount(item.AmanatReceipt, "warning"),
                        FormatAmount(item.KutumbkoshReceipt, "secondary"),
                        FormatAmount(item.AnshpunjiReceipt, "dark"),
                        FormatAmount(item.LoanAmountPayment, "danger"),
                        FormatAmount(item.InterestAmountPayment, "danger"),
                        FormatAmount(item.FixAmountPayment, "danger"),
                        FormatAmount(item.AmanatPayment, "danger"),
                        FormatAmount(item.KutumbkoshPayment, "danger"),
                        FormatAmount(item.AnshpunjiPayment, "danger"));

                    sb.AppendFormat(@"
                    <td>
                        <span class='badge badge-light'>{0}</span>
                    </td>
                    <td>
                        <small>{1:dd/MM/yyyy HH:mm}</small>
                    </td>
                    <td>
                        <div class='btn-group' role='group'>
                            <button onclick='viewDetails({2})' class='btn btn-sm btn-outline-info' title='View Details'>
                                <i class='fas fa-eye'></i>
                            </button>",
                        item.CreatedBy ?? "-",
                        item.CreatedDate,
                        item.Id);

                    // Only show edit/delete for non-adjustment entries or based on user permissions
                    if (!IsLoanAdjustmentEntry(item))
                    {
                        sb.AppendFormat(@"
                            <button onclick='editEntry({0})' class='btn btn-sm btn-outline-warning' title='Edit'>
                                <i class='fas fa-edit'></i>
                            </button>
                            <button onclick='confirmDelete({0})' class='btn btn-sm btn-outline-danger' title='Delete'>
                                <i class='fas fa-trash'></i>
                            </button>", item.Id);
                    }
                    else
                    {
                        sb.Append(@"
                            <button class='btn btn-sm btn-outline-secondary' title='System Generated' disabled>
                                <i class='fas fa-lock'></i>
                            </button>");
                    }

                    // Add loan details button for loan-related entries
                    if (item.LoanId.HasValue)
                    {
                        sb.AppendFormat(@"
                            <button onclick='viewLoanDetails({0})' class='btn btn-sm btn-outline-primary' title='View Loan'>
                                <i class='fas fa-file-invoice-dollar'></i>
                            </button>", item.LoanId.Value);
                    }

                    sb.Append(@"
                        </div>
                    </td>
                </tr>");
                }

                sb.Append(@"
                </tbody>
            </table>
        </div>");

                // Add pagination (same as before)
                if (totalPages > 1)
                {
                    sb.Append(@"
            <nav aria-label='Page navigation'>
                <ul class='pagination justify-content-center'>");

                    // Previous button
                    if (currentPage > 1)
                    {
                        sb.AppendFormat(@"
                    <li class='page-item'>
                        <a class='page-link' href='javascript:void(0)' onclick='changePage({0})'>Previous</a>
                    </li>", currentPage - 1);
                    }

                    // Page numbers
                    int startPage = Math.Max(1, currentPage - 2);
                    int endPage = Math.Min(totalPages, currentPage + 2);

                    for (int i = startPage; i <= endPage; i++)
                    {
                        sb.AppendFormat(@"
                    <li class='page-item {0}'>
                        <a class='page-link' href='javascript:void(0)' onclick='changePage({1})'>{1}</a>
                    </li>",
                            i == currentPage ? "active" : "",
                            i);
                    }

                    // Next button
                    if (currentPage < totalPages)
                    {
                        sb.AppendFormat(@"
                    <li class='page-item'>
                        <a class='page-link' href='javascript:void(0)' onclick='changePage({0})'>Next</a>
                    </li>", currentPage + 1);
                    }

                    sb.Append(@"
                </ul>
            </nav>");
                }
            }
            else
            {
                sb.Append(@"
            <div class='text-center py-5'>
                <i class='fas fa-inbox fa-3x text-muted mb-3'></i>
                <h5 class='text-muted'>No ledger entries found</h5>
                <p class='text-muted'>Try adjusting your filters or create a new entry.</p>
                <button onclick='createEntry()' class='btn btn-primary'>
                    <i class='fas fa-plus'></i> Create New Entry
                </button>
            </div>");
            }

            return sb.ToString();
        }

        

        // Helper methods for enhanced ledger display
        private (string display, string additionalInfo) GetTransactionTypeDisplay(Ledger ledger)
        {
            if (ledger.TransactionId.StartsWith("LADJ-"))
            {
                return ("ADJUSTMENT", "<br><i class='fas fa-balance-scale text-warning' title='Loan Adjustment'></i>");
            }
            else if (ledger.TransactionId.StartsWith("LOAN-"))
            {
                return ("LOAN", "<br><i class='fas fa-money-bill text-info' title='Loan Disbursement'></i>");
            }
            else if (ledger.TransactionId.StartsWith("DEP-"))
            {
                return ("DEPOSIT", "<br><i class='fas fa-piggy-bank text-success' title='Deposit'></i>");
            }
            else if (ledger.TransactionId.StartsWith("ADJ-"))
            {
                return ("MANUAL ADJ", "<br><i class='fas fa-edit text-secondary' title='Manual Adjustment'></i>");
            }
            else if (ledger.TransactionId.StartsWith("REV-"))
            {
                return ("REVERSAL", "<br><i class='fas fa-undo text-danger' title='Reversal Entry'></i>");
            }
            
            return ("TRANSACTION", "");
        }

        private string GetTransactionBadgeClass(Ledger ledger)
        {
            if (ledger.TransactionId.StartsWith("LADJ-"))
                return "badge-warning";
            else if (ledger.TransactionId.StartsWith("LOAN-"))
                return "badge-info";
            else if (ledger.TransactionId.StartsWith("DEP-"))
                return "badge-success";
            else if (ledger.TransactionId.StartsWith("ADJ-"))
                return "badge-secondary";
            else if (ledger.TransactionId.StartsWith("REV-"))
                return "badge-danger";
            
            return "badge-primary";
        }


        private string GetRowClass(Ledger ledger)
        {
            if (ledger.TransactionId.StartsWith("LADJ-"))
                return "table-warning-subtle"; // Highlight loan adjustments
            else if (ledger.TransactionId.StartsWith("LOAN-"))
                return "table-info-subtle";
            
            return "";
        }

        private string GetParticularsDetails(Ledger ledger)
        {
            var details = new List<string>();
            
            if (ledger.LoanId.HasValue)
            {
                details.Add($"<small class='text-muted'>Loan ID: {ledger.LoanId}</small>");
            }
            
            // Add summary of adjustment amounts for loan adjustments
            if (ledger.TransactionId.StartsWith("LADJ-"))
            {
                var adjustmentTypes = new List<string>();
                
                if (ledger.FixAmountReceipt > 0) adjustmentTypes.Add("Fix Amount");
                if (ledger.AmanatReceipt > 0) adjustmentTypes.Add("Amanat");
                if (ledger.KutumbkoshReceipt > 0) adjustmentTypes.Add("Kutumbkosh");
                if (ledger.AnshpunjiReceipt > 0) adjustmentTypes.Add("Anshpunji");
                if (ledger.LoanAmountReceipt > 0) adjustmentTypes.Add("Loan-to-Loan");
                
                if (adjustmentTypes.Any())
                {
                    details.Add($"<small class='text-info'>Adjusted: {string.Join(", ", adjustmentTypes)}</small>");
                }
            }
            
            return details.Any() ? "<br>" + string.Join("<br>", details) : "";
        }

        private bool IsLoanAdjustmentEntry(Ledger ledger)
        {
            return ledger.TransactionId.StartsWith("LADJ-") || 
                ledger.Particulars?.Contains("Loan Adjustment") == true;
        }

        private string FormatAmount(decimal? amount, string colorClass)
        {
            if (amount.HasValue && amount.Value > 0)
            {
                return $"<span class='text-{colorClass} fw-bold'>₹{amount.Value:N2}</span>";
            }
            return "<span class='text-muted'>-</span>";
        }
    }
}