using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using LMS_WEB_APP.Data;
using LMS_WEB_APP.Models;
using System;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;
using OfficeOpenXml;
using LMS_WEB_APP.Attributes;
using LMS_WEB_APP.Services;

namespace LoanManagement.Controllers
{
    public class DepositController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILedgerService _ledgerService;

        public DepositController(ApplicationDbContext context, ILedgerService ledgerService)
        {
            _context = context;
            _ledgerService = ledgerService;
        }

        // GET: Deposit
        public async Task<IActionResult> Index() 
        { 
            var deposits = await _context.Deposits
                .Include(d => d.Member)
                .Include(d => d.LoanDetails)
                .OrderByDescending(d => d.CreatedDate)
                .ToListAsync(); 
            
            await LoadViewBagData(); 
            return View(deposits); 
        }

        [HttpGet]
        public async Task<IActionResult> GetAllDeposits()
        {
            var deposits = await _context.Deposits
                .OrderByDescending(d => d.CreatedDate)
                .Select(d => new
                {
                    d.Id,
                    MemberCode = d.Member != null ? d.Member.MemberCode : d.MemberUserCode,
                    MemberName = d.Member != null ? d.Member.Name : d.MemberName,
                    MobileNumber = d.Member != null ? d.Member.MobileNumber : d.MemberMobileNumber,
                    d.ReceiptType,
                    d.Particulars,
                    d.Amount,
                    DepositDate = d.DepositDate.ToString("dd/MM/yyyy"),
                    Status = d.Status
                })
                .ToListAsync();

            return Json(new { data = deposits });
        }

        // GET: Deposit/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var deposit = await _context.Deposits
                .Include(d => d.Member)
                .Include(d => d.LoanDetails)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (deposit == null)
            {
                return NotFound();
            }

            return View(deposit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromForm] DepositCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors)
                                            .Select(e => e.ErrorMessage)
                                            .ToList();
                return Json(new { success = false, message = "Validation failed.", errors });
            }

            var member = await _context.Members.FindAsync(dto.MemberId);
            if (member == null)
            {
                return Json(new { success = false, message = $"No member found with Id = {dto.MemberId}" });
            }

            var deposit = new Deposit
            {
                MemberId = dto.MemberId,
                MemberUserCode = member.MemberCode,
                MemberName = member.Name,
                MemberMobileNumber = member.MobileNumber,
                Particulars = dto.Particulars,
                ReceiptType = dto.ReceiptType,
                CheckTransactionNo = dto.CheckTransactionNo,
                LoanId = dto.LoanId,
                LoanAmount = dto.LoanAmount,
                Interest = dto.Interest,
                FixAmount = dto.FixAmount,
                Amanat = dto.Amanat,
                Kutumbkosh = dto.Kutumbkosh,
                Anshpunji = dto.Anshpunji,
                Amount = dto.Amount,
                DepositDate = dto.DepositDate,
                Description = dto.Description,
                CreatedDate = DateTime.Now,
                CreatedBy = User.Identity?.Name ?? "System",
                Status = true
            };

            try
            {
                _context.Deposits.Add(deposit);
                await _context.SaveChangesAsync();

                // Create ledger entry for the deposit
                await _ledgerService.CreateDepositLedgerEntry(deposit, User.Identity?.Name ?? "System");

                return Json(new { success = true, message = "Deposit created successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error creating deposit: " + ex.Message });
            }
        }

        // POST: Deposit/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(DepositUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return Json(new
                {
                    success = false,
                    message = "Validation failed.",
                    errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()
                });
            }

            var existing = await _context.Deposits.FindAsync(dto.Id);
            if (existing == null)
            {
                return Json(new { success = false, message = "Deposit not found." });
            }

            // Store original values for ledger adjustment if needed
            var originalAmount = existing.Amount;
            var originalParticulars = existing.Particulars;

            // Update fields
            existing.MemberUserCode = dto.MemberUserCode;
            existing.MemberName = dto.MemberName;
            existing.MemberMobileNumber = dto.MemberMobileNumber;
            existing.Particulars = dto.Particulars;
            existing.ReceiptType = dto.ReceiptType;
            existing.CheckTransactionNo = dto.CheckTransactionNo;
            existing.LoanId = dto.LoanId;
            existing.LoanAmount = dto.LoanAmount;
            existing.Interest = dto.Interest;
            existing.FixAmount = dto.FixAmount;
            existing.Amanat = dto.Amanat;
            existing.Kutumbkosh = dto.Kutumbkosh;
            existing.Anshpunji = dto.Anshpunji;
            existing.Amount = dto.Amount;
            existing.DepositDate = dto.DepositDate;
            existing.Description = dto.Description;
            existing.Status = dto.Status;
            existing.UpdatedDate = DateTime.Now;
            existing.UpdatedBy = User.Identity?.Name ?? "System";

            try
            {
                _context.Deposits.Update(existing);
                await _context.SaveChangesAsync();

                // If amount changed significantly, create adjustment ledger entry
                if (Math.Abs(originalAmount - dto.Amount) > 0.01m)
                {
                    var adjustmentAmount = dto.Amount - originalAmount;
                    await _ledgerService.CreateAdjustmentLedgerEntry(
                        existing.MemberId, 
                        adjustmentAmount, 
                        $"Deposit update - ID: {existing.Id}",
                        User.Identity?.Name ?? "System"
                    );
                }

                return Json(new { success = true, message = "Deposit updated successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error updating deposit: " + ex.Message });
            }
        }

        // POST: Deposit/Delete/5
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var deposit = await _context.Deposits.FindAsync(id);
                if (deposit != null)
                {
                    // Create reversal ledger entry before deleting
                    var relatedLedger = await _context.Ledgers
                        .Where(l => l.MemberId == deposit.MemberId && l.TransactionId.Contains($"DEP-{deposit.Id}-"))
                        .FirstOrDefaultAsync();

                    if (relatedLedger != null)
                    {
                        await _ledgerService.CreateReversalLedgerEntry(
                            relatedLedger.Id, 
                            "Deposit deletion", 
                            User.Identity?.Name ?? "System"
                        );
                    }

                    _context.Deposits.Remove(deposit);
                    await _context.SaveChangesAsync();

                    return Json(new { success = true, message = "Deposit deleted successfully!" });
                }
                return Json(new { success = false, message = "Deposit not found!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting deposit: {ex.Message}");
                return Json(new { success = false, message = "Error deleting deposit. Please try again." });
            }
        }

        // GET: Deposit/GetDepositDetails/5
        [HttpGet]
        public async Task<IActionResult> GetDepositDetails(int id)
        {
            var deposit = await _context.Deposits
                .Include(d => d.Member)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (deposit == null)
            {
                return Json(new { success = false, message = "Deposit not found." });
            }

            return Json(new
            {
                id = deposit.Id,
                memberUserCode = deposit.Member?.MemberCode ?? deposit.MemberUserCode,
                memberName = deposit.Member?.Name ?? deposit.MemberName,
                memberMobileNumber = deposit.Member?.MobileNumber ?? deposit.MemberMobileNumber,
                particulars = deposit.Particulars,
                receiptType = deposit.ReceiptType,
                checkTransactionNo = deposit.CheckTransactionNo,
                loanId = deposit.LoanId,
                loanAmount = deposit.LoanAmount,
                interest = deposit.Interest,
                fixAmount = deposit.FixAmount,
                amanat = deposit.Amanat,
                kutumbkosh = deposit.Kutumbkosh,
                anshpunji = deposit.Anshpunji,
                amount = deposit.Amount,
                depositDate = deposit.DepositDate.ToString("yyyy-MM-dd"),
                description = deposit.Description,
                status = deposit.Status
            });
        }

        // GET: Get Member Details by Code/Name
        [HttpGet]
        public async Task<IActionResult> GetMemberDetails(string memberCode)
        {
            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.MemberCode == memberCode || m.Name.Contains(memberCode));

            if (member == null)
            {
                return Json(new { success = false, message = "Member not found!" });
            }

            // Get member balance from ledger service
            var balance = await _ledgerService.GetMemberBalance(member.Id);

            return Json(new
            {
                success = true,
                memberCode = member.MemberCode,
                memberName = member.Name,
                mobileNumber = member.MobileNumber,
                currentBalance = balance
            });
        }

        // GET: Get Member Loans
        [HttpGet]
        public async Task<IActionResult> GetMemberLoans(int id)
        {
            var loans = await _context.LoanDetails
                .Where(l => l.MemberId == id && l.CurrentStatus == "Disbursed")
                .Select(l => new
                {
                    id = l.Id,
                    loanAmount = l.LoanAmount,
                    loanType = l.LoanType
                })
                .ToListAsync();

            return Json(loans);
        }

        private bool DepositExists(int id)
        {
            return _context.Deposits.Any(e => e.Id == id);
        }

        private async Task LoadViewBagData()
        {
            ViewBag.Members = await _context.Members
                .Where(m => m.Status)
                .Select(m => new { Id = m.Id, Name = m.Name, MemberCode = m.MemberCode, MobileNumber = m.MobileNumber })
                .ToListAsync();

            ViewBag.ReceiptTypes = new List<SelectListItem>
            {
                new SelectListItem { Value = "Cash", Text = "Cash" },
                new SelectListItem { Value = "Cheque", Text = "Cheque" },
                new SelectListItem { Value = "BankTransfer", Text = "Bank Transfer" },
                new SelectListItem { Value = "UPI", Text = "UPI" },
                new SelectListItem { Value = "Other", Text = "Other" }
            };

            ViewBag.Particulars = new List<SelectListItem>
            {
                new SelectListItem { Value = "LoanRepayment", Text = "Loan Repayment" },
                new SelectListItem { Value = "FixDeposit", Text = "Fix Deposit" },
                new SelectListItem { Value = "Amanat", Text = "Amanat/अमानत" },
                new SelectListItem { Value = "Kutumbkosh", Text = "Kutumbkosh/कुटुंबकोश" },
                new SelectListItem { Value = "Anshpunji", Text = "Anshpunji/अंशपूंजी" },
                new SelectListItem { Value = "Interest", Text = "Interest" },
                new SelectListItem { Value = "Other", Text = "Other" }
            };
        }

        // BULK DEPOSIT METHODS WITH LEDGER INTEGRATION

        // GET: Deposit/BulkDeposits
        [RequireModuleAndSubPermission("BulkDeposit", "UploadDeposit", requireWrite: true)]
        public async Task<IActionResult> BulkDeposit()
        {
            var bulkDeposits = await _context.Deposits
                .Include(d => d.Member)
                .Include(d => d.LoanDetails)
                .Where(d => d.Particulars == "BulkUpload")
                .OrderByDescending(d => d.CreatedDate)
                .ToListAsync();

            await LoadViewBagData();
            return View(bulkDeposits);
        }

        // GET: Get all bulk deposits for DataTable
        [HttpGet]
        public async Task<IActionResult> GetAllBulkDeposits()
        {
            var deposits = await _context.Deposits
                .Include(d => d.Member)
                .Where(d => d.Particulars == "BulkUpload")
                .OrderByDescending(d => d.CreatedDate)
                .Select(d => new
                {
                    d.Id,
                    MemberCode = d.Member != null ? d.Member.MemberCode : d.MemberUserCode,
                    MemberName = d.Member != null ? d.Member.Name : d.MemberName,
                    MobileNumber = d.Member != null ? d.Member.MobileNumber : d.MemberMobileNumber,
                    d.ReceiptType,
                    d.Amount,
                    d.LoanAmount,
                    d.Interest,
                    d.FixAmount,
                    d.Amanat,
                    d.Kutumbkosh,
                    d.Anshpunji,
                    DepositDate = d.DepositDate.ToString("dd/MM/yyyy"),
                    CreatedDate = d.CreatedDate.ToString("dd/MM/yyyy HH:mm"),
                    d.CreatedBy,
                    Status = d.Status
                })
                .ToListAsync();

            return Json(new { data = deposits });
        }

        // GET: Get bulk deposit details for view/edit modal
        [HttpGet]
        public async Task<IActionResult> GetBulkDepositDetails(int id)
        {
            var deposit = await _context.Deposits
                .Include(d => d.Member)
                .Include(d => d.LoanDetails)
                .FirstOrDefaultAsync(d => d.Id == id && d.Particulars == "BulkUpload");

            if (deposit == null)
            {
                return Json(new { success = false, message = "Bulk deposit not found." });
            }

            return Json(new
            {
                success = true,
                data = new
                {
                    id = deposit.Id,
                    memberId = deposit.MemberId,
                    memberUserCode = deposit.Member?.MemberCode ?? deposit.MemberUserCode,
                    memberName = deposit.Member?.Name ?? deposit.MemberName,
                    memberMobileNumber = deposit.Member?.MobileNumber ?? deposit.MemberMobileNumber,
                    particulars = deposit.Particulars,
                    receiptType = deposit.ReceiptType,
                    checkTransactionNo = deposit.CheckTransactionNo,
                    loanId = deposit.LoanId,
                    loanAmount = deposit.LoanAmount,
                    interest = deposit.Interest,
                    fixAmount = deposit.FixAmount,
                    amanat = deposit.Amanat,
                    kutumbkosh = deposit.Kutumbkosh,
                    anshpunji = deposit.Anshpunji,
                    amount = deposit.Amount,
                    depositDate = deposit.DepositDate.ToString("yyyy-MM-dd"),
                    description = deposit.Description,
                    status = deposit.Status,
                    createdDate = deposit.CreatedDate.ToString("dd/MM/yyyy HH:mm"),
                    createdBy = deposit.CreatedBy,
                    updatedDate = deposit.UpdatedDate?.ToString("dd/MM/yyyy HH:mm"),
                    updatedBy = deposit.UpdatedBy
                }
            });
        }

        // POST: Update bulk deposit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBulkDeposit(BulkDepositUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return Json(new {
                    success = false,
                    message = "Validation failed.",
                    errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()
                });
            }

            var existing = await _context.Deposits
                .FirstOrDefaultAsync(d => d.Id == dto.Id && d.Particulars == "BulkUpload");
            
            if (existing == null)
            {
                return Json(new { success = false, message = "Bulk deposit not found." });
            }

            // Validate loan if provided
            if (dto.LoanId.HasValue && dto.LoanId.Value > 0)
            {
                var loanExists = await _context.LoanDetails.AnyAsync(l => l.Id == dto.LoanId);
                if (!loanExists)
                {
                    return Json(new { success = false, message = "Invalid Loan ID." });
                }
            }

            // Store original amount for ledger adjustment
            var originalAmount = existing.Amount;

            // Update fields
            existing.ReceiptType = dto.ReceiptType;
            existing.CheckTransactionNo = dto.CheckTransactionNo;
            existing.LoanId = dto.LoanId > 0 ? dto.LoanId : null;
            existing.LoanAmount = dto.LoanAmount;
            existing.Interest = dto.Interest;
            existing.FixAmount = dto.FixAmount;
            existing.Amanat = dto.Amanat;
            existing.Kutumbkosh = dto.Kutumbkosh;
            existing.Anshpunji = dto.Anshpunji;
            existing.Amount = dto.Amount;
            existing.DepositDate = dto.DepositDate;
            existing.Description = dto.Description;
            existing.Status = dto.Status;
            existing.UpdatedDate = DateTime.Now;
            existing.UpdatedBy = User.Identity?.Name ?? "System";

            try
            {
                _context.Deposits.Update(existing);
                await _context.SaveChangesAsync();

                // If amount changed significantly, create adjustment ledger entry
                if (Math.Abs(originalAmount - dto.Amount) > 0.01m)
                {
                    var adjustmentAmount = dto.Amount - originalAmount;
                    await _ledgerService.CreateAdjustmentLedgerEntry(
                        existing.MemberId, 
                        adjustmentAmount, 
                        $"Bulk deposit update - ID: {existing.Id}",
                        User.Identity?.Name ?? "System"
                    );
                }

                return Json(new { success = true, message = "Bulk deposit updated successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error updating deposit: " + ex.Message });
            }
        }

        // POST: Delete bulk deposit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBulkDeposit(int id)
        {
            try
            {
                var deposit = await _context.Deposits
                    .FirstOrDefaultAsync(d => d.Id == id && d.Particulars == "BulkUpload");
                
                if (deposit != null)
                {
                    // Create reversal ledger entry before deleting
                    var relatedLedger = await _context.Ledgers
                        .Where(l => l.MemberId == deposit.MemberId && l.TransactionId.Contains($"DEP-{deposit.Id}-"))
                        .FirstOrDefaultAsync();

                    if (relatedLedger != null)
                    {
                        await _ledgerService.CreateReversalLedgerEntry(
                            relatedLedger.Id, 
                            "Bulk deposit deletion", 
                            User.Identity?.Name ?? "System"
                        );
                    }

                    _context.Deposits.Remove(deposit);
                    await _context.SaveChangesAsync();
                    return Json(new { success = true, message = "Bulk deposit deleted successfully!" });
                }
                return Json(new { success = false, message = "Bulk deposit not found!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting bulk deposit: {ex.Message}");
                return Json(new { success = false, message = "Error deleting deposit. Please try again." });
            }
        }

        // POST: Deposit/ProcessBulkUpload
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessBulkUpload(IFormFile uploadFile)
        {
            if (uploadFile == null || uploadFile.Length == 0)
            {
                return Json(new { success = false, message = "Please select a file to upload." });
            }

            var allowedExtensions = new[] { ".xlsx", ".xls", ".csv" };
            var fileExtension = Path.GetExtension(uploadFile.FileName).ToLower();

            if (!allowedExtensions.Contains(fileExtension))
            {
                return Json(new { success = false, message = "Only Excel (.xlsx, .xls) and CSV files are allowed." });
            }

            try
            {
                var result = new BulkUploadResult();

                if (fileExtension == ".csv")
                {
                    result = await ProcessCsvFile(uploadFile);
                }
                else
                {
                    result = await ProcessExcelFile(uploadFile);
                }

                // Store the processed data in TempData for the next request
                TempData["BulkUploadResult"] = Newtonsoft.Json.JsonConvert.SerializeObject(result);

                return Json(new
                {
                    success = true,
                    message = $"File processed successfully. {result.SuccessfulRecords} records ready for upload.",
                    data = result
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error processing file: {ex.Message}" });
            }
        }

        // POST: Deposit/ConfirmBulkUpload - WITH LEDGER INTEGRATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBulkUpload()
        {
            try
            {
                var resultJson = TempData["BulkUploadResult"] as string;
                if (string.IsNullOrEmpty(resultJson))
                {
                    return Json(new { success = false, message = "No upload data found. Please upload the file again." });
                }

                var result = Newtonsoft.Json.JsonConvert.DeserializeObject<BulkUploadResult>(resultJson);
                var successCount = 0;
                var errorCount = 0;
                var createdBy = User.Identity?.Name ?? "System";

                foreach (var item in result.ProcessedData.Where(x => x.Status == "Valid"))
                {
                    try
                    {
                        // Find member by code
                        var member = await _context.Members
                            .FirstOrDefaultAsync(m => m.MemberCode == item.MemberCode);

                        if (member == null)
                        {
                            errorCount++;
                            continue;
                        }

                        var deposit = new Deposit
                        {
                            MemberId = member.Id,
                            MemberUserCode = member.MemberCode,
                            MemberName = member.Name,
                            MemberMobileNumber = member.MobileNumber,
                            Particulars = "BulkUpload",
                            ReceiptType = "Cash", // Default
                            LoanId = item.LoanId,
                            LoanAmount = item.LoanAmount,
                            Interest = item.Interest,
                            FixAmount = item.FixAmount,
                            Amanat = item.Amanat,
                            Kutumbkosh = item.Kutumbkosh,
                            Anshpunji = item.Anshpunji,
                            Amount = item.Amount,
                            DepositDate = item.PaymentDate,
                            Description = item.NoteRemark,
                            CreatedDate = DateTime.Now,
                            CreatedBy = createdBy,
                            Status = true
                        };

                        _context.Deposits.Add(deposit);
                        await _context.SaveChangesAsync(); // Save to get the ID

                        // Create ledger entry for each bulk deposit
                        await _ledgerService.CreateDepositLedgerEntry(deposit, createdBy);

                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing bulk deposit: {ex.Message}");
                        errorCount++;
                    }
                }

                return Json(new
                {
                    success = true,
                    message = $"Bulk upload completed. {successCount} deposits created successfully. {errorCount} failed."
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error during bulk upload: {ex.Message}" });
            }
        }

        // CSV and Excel processing methods
        private async Task<BulkUploadResult> ProcessCsvFile(IFormFile file)
        {
            var result = new BulkUploadResult();

            using (var reader = new StreamReader(file.OpenReadStream()))
            {
                var firstLine = true;
                var lineNumber = 0;

                while (!reader.EndOfStream)
                {
                    lineNumber++;
                    var line = await reader.ReadLineAsync();

                    if (firstLine)
                    {
                        firstLine = false;
                        continue; // Skip header
                    }

                    result.TotalRecords++;

                    try
                    {
                        var values = line.Split(',');

                        if (values.Length < 12)
                        {
                            result.FailedRecords++;
                            result.Errors.Add($"Line {lineNumber}: Insufficient columns");
                            continue;
                        }

                        var depositDto = new BulkDepositDto
                        {
                            MemberName = values[0].Trim(),
                            MemberCode = values[1].Trim(),
                            LoanId = string.IsNullOrEmpty(values[2]) ? null : int.Parse(values[2]),
                            Amount = decimal.Parse(values[3]),
                            FixAmount = string.IsNullOrEmpty(values[4]) ? null : decimal.Parse(values[4]),
                            Amanat = string.IsNullOrEmpty(values[5]) ? null : decimal.Parse(values[5]),
                            Anshpunji = string.IsNullOrEmpty(values[6]) ? null : decimal.Parse(values[6]),
                            Kutumbkosh = string.IsNullOrEmpty(values[7]) ? null : decimal.Parse(values[7]),
                            LoanAmount = string.IsNullOrEmpty(values[8]) ? null : decimal.Parse(values[8]),
                            Interest = string.IsNullOrEmpty(values[9]) ? null : decimal.Parse(values[9]),
                            NoteRemark = values[10].Trim(),
                            PaymentDate = DateTime.ParseExact(values[11].Trim(), "M/d/yyyy", CultureInfo.InvariantCulture)
                        };

                        // Validate member exists
                        var memberExists = await _context.Members.AnyAsync(m => m.MemberCode == depositDto.MemberCode);
                        if (!memberExists)
                        {
                            depositDto.Status = "Invalid";
                            depositDto.ErrorMessage = "Member not found";
                            result.FailedRecords++;
                        }
                        else
                        {
                            depositDto.Status = "Valid";
                            result.SuccessfulRecords++;
                        }

                        result.ProcessedData.Add(depositDto);
                    }
                    catch (Exception ex)
                    {
                        result.FailedRecords++;
                        result.Errors.Add($"Line {lineNumber}: {ex.Message}");
                    }
                }
            }

            return result;
        }

        private async Task<BulkUploadResult> ProcessExcelFile(IFormFile file)
        {
            var result = new BulkUploadResult();

            // Set EPPlus license context
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using (var stream = new MemoryStream())
            {
                await file.CopyToAsync(stream);
                using (var package = new ExcelPackage(stream))
                {
                    var worksheet = package.Workbook.Worksheets[0];
                    var rowCount = worksheet.Dimension.Rows;

                    for (int row = 2; row <= rowCount; row++) // Start from row 2 to skip header
                    {
                        result.TotalRecords++;

                        try
                        {
                            var depositDto = new BulkDepositDto
                            {
                                MemberName = worksheet.Cells[row, 1].Value?.ToString()?.Trim(),
                                MemberCode = worksheet.Cells[row, 2].Value?.ToString()?.Trim(),
                                LoanId = worksheet.Cells[row, 3].Value == null || worksheet.Cells[row, 3].Value.ToString() == "0" ? null : Convert.ToInt32(worksheet.Cells[row, 3].Value),
                                Amount = Convert.ToDecimal(worksheet.Cells[row, 4].Value ?? 0),
                                FixAmount = worksheet.Cells[row, 5].Value == null || worksheet.Cells[row, 5].Value.ToString() == "0" ? null : Convert.ToDecimal(worksheet.Cells[row, 5].Value),
                                Amanat = worksheet.Cells[row, 6].Value == null || worksheet.Cells[row, 6].Value.ToString() == "0" ? null : Convert.ToDecimal(worksheet.Cells[row, 6].Value),
                                Anshpunji = worksheet.Cells[row, 7].Value == null || worksheet.Cells[row, 7].Value.ToString() == "0" ? null : Convert.ToDecimal(worksheet.Cells[row, 7].Value),
                                Kutumbkosh = worksheet.Cells[row, 8].Value == null || worksheet.Cells[row, 8].Value.ToString() == "0" ? null : Convert.ToDecimal(worksheet.Cells[row, 8].Value),
                                LoanAmount = worksheet.Cells[row, 9].Value == null || worksheet.Cells[row, 9].Value.ToString() == "0" ? null : Convert.ToDecimal(worksheet.Cells[row, 9].Value),
                                Interest = worksheet.Cells[row, 10].Value == null || worksheet.Cells[row, 10].Value.ToString() == "0" ? null : Convert.ToDecimal(worksheet.Cells[row, 10].Value),
                                NoteRemark = worksheet.Cells[row, 11].Value?.ToString()?.Trim(),
                                PaymentDate = worksheet.Cells[row, 12].Value != null ?
                                    DateTime.ParseExact(worksheet.Cells[row, 12].Value.ToString(), "M/d/yyyy", CultureInfo.InvariantCulture) :
                                    DateTime.Now
                            };

                            // Validate required fields
                            if (string.IsNullOrEmpty(depositDto.MemberCode) || depositDto.Amount <= 0)
                            {
                                depositDto.Status = "Invalid";
                                depositDto.ErrorMessage = "Missing required fields";
                                result.FailedRecords++;
                            }
                            else
                            {
                                // Validate member exists
                                var memberExists = await _context.Members.AnyAsync(m => m.MemberCode == depositDto.MemberCode);
                                if (!memberExists)
                                {
                                    depositDto.Status = "Invalid";
                                    depositDto.ErrorMessage = "Member not found";
                                    result.FailedRecords++;
                                }
                                else
                                {
                                    depositDto.Status = "Valid";
                                    result.SuccessfulRecords++;
                                }
                            }

                            result.ProcessedData.Add(depositDto);
                        }
                        catch (Exception ex)
                        {
                            result.FailedRecords++;
                            result.Errors.Add($"Row {row}: {ex.Message}");
                        }
                    }
                }
            }

            return result;
        }

        // GET: Get processed bulk upload data for preview
        [HttpGet]
        public IActionResult GetBulkUploadPreview()
        {
            var resultJson = TempData.Peek("BulkUploadResult") as string;
            if (string.IsNullOrEmpty(resultJson))
            {
                return Json(new { success = false, message = "No upload data found." });
            }

            var result = Newtonsoft.Json.JsonConvert.DeserializeObject<BulkUploadResult>(resultJson);
            return Json(new { success = true, data = result.ProcessedData });
        }
    }

    // DTOs for Deposit operations
    public class DepositCreateDto
    {
        public int MemberId { get; set; }
        public string Particulars { get; set; }
        public string ReceiptType { get; set; }
        public string CheckTransactionNo { get; set; }
        public int? LoanId { get; set; }
        public decimal? LoanAmount { get; set; }
        public decimal? Interest { get; set; }
        public decimal? FixAmount { get; set; }
        public decimal? Amanat { get; set; }
        public decimal? Kutumbkosh { get; set; }
        public decimal? Anshpunji { get; set; }
        public decimal Amount { get; set; }
        public DateTime DepositDate { get; set; }
        public string Description { get; set; }
    }

    public class DepositUpdateDto
    {
        public int Id { get; set; }
        public string MemberUserCode { get; set; }
        public string MemberName { get; set; }
        public string MemberMobileNumber { get; set; }
        public string Particulars { get; set; }
        public string ReceiptType { get; set; }
        public string CheckTransactionNo { get; set; }
        public int? LoanId { get; set; }
        public decimal? LoanAmount { get; set; }
        public decimal? Interest { get; set; }
        public decimal? FixAmount { get; set; }
        public decimal? Amanat { get; set; }
        public decimal? Kutumbkosh { get; set; }
        public decimal? Anshpunji { get; set; }
        public decimal Amount { get; set; }
        public DateTime DepositDate { get; set; }
        public string Description { get; set; }
        public bool Status { get; set; }
    }

    // Bulk upload DTOs
    public class BulkUploadResult
    {
        public int TotalRecords { get; set; }
        public int SuccessfulRecords { get; set; }
        public int FailedRecords { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
        public List<BulkDepositDto> ProcessedData { get; set; } = new List<BulkDepositDto>();
    }

    public class BulkDepositDto
    {
        public string MemberName { get; set; }
        public string MemberCode { get; set; }
        public int? LoanId { get; set; }
        public decimal Amount { get; set; }
        public decimal? FixAmount { get; set; }
        public decimal? Amanat { get; set; }
        public decimal? Anshpunji { get; set; }
        public decimal? Kutumbkosh { get; set; }
        public decimal? LoanAmount { get; set; }
        public decimal? Interest { get; set; }
        public string NoteRemark { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = "Pending";
        public string ErrorMessage { get; set; }
    }

    public class BulkDepositUpdateDto
    {
        public int Id { get; set; }
        public string ReceiptType { get; set; }
        public string CheckTransactionNo { get; set; }
        public int? LoanId { get; set; }
        public decimal? LoanAmount { get; set; }
        public decimal? Interest { get; set; }
        public decimal? FixAmount { get; set; }
        public decimal? Amanat { get; set; }
        public decimal? Kutumbkosh { get; set; }
        public decimal? Anshpunji { get; set; }
        public decimal Amount { get; set; }
        public DateTime DepositDate { get; set; }
        public string Description { get; set; }
        public bool Status { get; set; }
    }
}