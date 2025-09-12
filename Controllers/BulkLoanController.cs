// Controllers/BulkLoanController.cs - ENHANCED VERSION
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LMS_WEB_APP.Models;
using LMS_WEB_APP.ViewModels;
using LMS_WEB_APP.Data;
using System.Security.Claims;
using OfficeOpenXml;
using System.Globalization;
using System.Text;

namespace LMS_WEB_APP.Controllers
{
    public class BulkLoanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BulkLoanController> _logger;

        public BulkLoanController(ApplicationDbContext context, ILogger<BulkLoanController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: BulkLoan/Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: BulkLoan/DownloadTemplate
        public IActionResult DownloadTemplate()
        {
            try
            {
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Bulk Loan Template");

                // Define headers
                var headers = new[]
                {
                    "member_name", "member_code", "guaranter_1", "guaranter_2", 
                    "loan_amount", "bal_loan_amnt", "loan_duration", "loan_type", 
                    "loan_approval_date", "loan_emi_no", "remark"
                };

                // Add headers with formatting
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cells[1, i + 1];
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                    cell.Style.Border.BorderAround(OfficeOpenXml.Style.ExcelBorderStyle.Thin);
                }

                // Add sample data
                var sampleData = new object[][]
                {
                    new object[] { "Hulesh", "2315", "5", "2317", 80000, 40000, 10, "Regular", "2/13/2024", 8000, "demo" },
                    new object[] { "John Doe", "1234", "5678", "9012", 50000, 25000, 12, "Personal", "3/15/2024", 4500, "urgent" }
                };

                for (int row = 0; row < sampleData.Length; row++)
                {
                    for (int col = 0; col < sampleData[row].Length; col++)
                    {
                        worksheet.Cells[row + 2, col + 1].Value = sampleData[row][col];
                    }
                }

                // Format amount columns
                worksheet.Cells["E:F"].Style.Numberformat.Format = "#,##0";
                worksheet.Cells["J:J"].Style.Numberformat.Format = "#,##0";

                // Auto-fit columns
                worksheet.Cells.AutoFitColumns();

                // Create instructions sheet
                var instructionsSheet = package.Workbook.Worksheets.Add("Instructions");
                var instructions = new[]
                {
                    "BULK LOAN UPLOAD INSTRUCTIONS",
                    "",
                    "Column Descriptions:",
                    "member_name: Full name of the member (Required)",
                    "member_code: Unique member code - must exist in system (Required)",
                    "guaranter_1: First guarantor member code (Optional)",
                    "guaranter_2: Second guarantor member code (Optional)",
                    "loan_amount: Total loan amount in numbers only (Required)",
                    "bal_loan_amnt: Current balance amount (Optional)",
                    "loan_duration: Duration in months (Required)",
                    "loan_type: Type of loan - Personal/Regular/Business/etc. (Required)",
                    "loan_approval_date: Date in MM/DD/YYYY format (Required)",
                    "loan_emi_no: EMI amount (Optional - will be calculated if not provided)",
                    "remark: Additional remarks (Optional)",
                    "",
                    "Important Notes:",
                    "- Member codes must exist in the system",
                    "- All amount fields should be numeric (no commas or currency symbols)",
                    "- Date format should be MM/DD/YYYY consistently",
                    "- Remove the instruction sheet before uploading",
                    "- Maximum 1000 records per upload",
                    "- File size limit: 10MB"
                };

                for (int i = 0; i < instructions.Length; i++)
                {
                    var cell = instructionsSheet.Cells[i + 1, 1];
                    cell.Value = instructions[i];
                    
                    if (i == 0)
                    {
                        cell.Style.Font.Bold = true;
                        cell.Style.Font.Size = 14;
                    }
                    else if (instructions[i].Contains(":"))
                    {
                        cell.Style.Font.Bold = true;
                    }
                }
                instructionsSheet.Cells.AutoFitColumns();

                var stream = new MemoryStream(package.GetAsByteArray());
                var fileName = $"BulkLoanTemplate_{DateTime.Now:yyyyMMdd}.xlsx";
                
                return File(stream.ToArray(), 
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
                    fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating template");
                return Json(new { success = false, message = "Error generating template: " + ex.Message });
            }
        }

        // POST: BulkLoan/Upload
        [HttpPost]
        [RequestSizeLimit(10 * 1024 * 1024)] // 10MB limit
        public async Task<IActionResult> Upload(IFormFile file)
        {
            try
            {
                // Validate file
                var validationResult = ValidateFile(file);
                if (!validationResult.IsValid)
                {
                    return Json(new { success = false, message = validationResult.ErrorMessage });
                }

                var results = new BulkLoanUploadResult();
                
                // Process file based on extension
                var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (fileExtension == ".csv")
                {
                    await ProcessCsvFile(file, results);
                }
                else
                {
                    await ProcessExcelFile(file, results);
                }

                // Log the results
                _logger.LogInformation($"Bulk upload completed: {results.SuccessCount} successful, {results.FailedCount} failed");

                return Json(new
                {
                    success = true,
                    message = $"Upload completed. Processed: {results.TotalProcessed}, Success: {results.SuccessCount}, Failed: {results.FailedCount}",
                    details = new
                    {
                        totalProcessed = results.TotalProcessed,
                        successCount = results.SuccessCount,
                        failedCount = results.FailedCount,
                        errors = results.Errors.Take(10).ToList(),
                        hasMoreErrors = results.Errors.Count > 10,
                        successfulLoans = results.SuccessfulLoanIds,
                        fileName = file.FileName,
                        uploadDateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing bulk upload");
                return Json(new { success = false, message = "Error processing file: " + ex.Message });
            }
        }

        private FileValidationResult ValidateFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return new FileValidationResult { IsValid = false, ErrorMessage = "Please select a file to upload" };
            }

            var allowedExtensions = new[] { ".xlsx", ".xls", ".csv" };
            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(fileExtension))
            {
                return new FileValidationResult { IsValid = false, ErrorMessage = "Only Excel (.xlsx, .xls) and CSV files are allowed" };
            }

            if (file.Length > 10 * 1024 * 1024) // 10MB
            {
                return new FileValidationResult { IsValid = false, ErrorMessage = "File size must be less than 10MB" };
            }

            return new FileValidationResult { IsValid = true };
        }

        private async Task ProcessExcelFile(IFormFile file, BulkLoanUploadResult results)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);

            using var package = new ExcelPackage(stream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();

            if (worksheet == null)
            {
                throw new Exception("No worksheet found in the Excel file");
            }

            if (worksheet.Dimension == null)
            {
                throw new Exception("The worksheet is empty");
            }

            var rowCount = worksheet.Dimension.Rows;
            if (rowCount <= 1)
            {
                throw new Exception("No data rows found. Please ensure the file has data below the header row");
            }

            // Validate headers
            var expectedHeaders = new[] { "member_name", "member_code", "guaranter_1", "guaranter_2", 
                "loan_amount", "bal_loan_amnt", "loan_duration", "loan_type", 
                "loan_approval_date", "loan_emi_no", "remark" };

            for (int i = 0; i < expectedHeaders.Length; i++)
            {
                var headerCell = worksheet.Cells[1, i + 1].Text?.Trim().ToLower();
                if (headerCell != expectedHeaders[i])
                {
                    results.Errors.Add($"Invalid header in column {i + 1}. Expected '{expectedHeaders[i]}', found '{headerCell}'");
                }
            }

            if (results.Errors.Any())
            {
                return;
            }

            // Get member codes for validation
            var memberCodes = await _context.Members
                .Where(m => m.Status == true)
                .ToDictionaryAsync(m => m.MemberCode, m => m.Id);

            // Process rows
            for (int row = 2; row <= rowCount; row++)
            {
                try
                {
                    var loanData = new BulkLoanData
                    {
                        MemberName = worksheet.Cells[row, 1].Text?.Trim(),
                        MemberCode = worksheet.Cells[row, 2].Text?.Trim(),
                        Guaranter1 = worksheet.Cells[row, 3].Text?.Trim(),
                        Guaranter2 = worksheet.Cells[row, 4].Text?.Trim(),
                        LoanAmount = ParseDecimal(worksheet.Cells[row, 5].Text),
                        BalanceLoanAmount = ParseDecimal(worksheet.Cells[row, 6].Text),
                        LoanDuration = ParseInt(worksheet.Cells[row, 7].Text),
                        LoanType = worksheet.Cells[row, 8].Text?.Trim(),
                        LoanApprovalDate = ParseDate(worksheet.Cells[row, 9].Text),
                        LoanEmiNo = ParseDecimal(worksheet.Cells[row, 10].Text),
                        Remark = worksheet.Cells[row, 11].Text?.Trim()
                    };

                    // Skip empty rows
                    if (IsEmptyRow(loanData))
                    {
                        continue;
                    }

                    await ProcessLoanRecord(loanData, memberCodes, results, row);
                }
                catch (Exception ex)
                {
                    results.Errors.Add($"Row {row}: Error processing row - {ex.Message}");
                    results.FailedCount++;
                }
                results.TotalProcessed++;
            }
        }

        private async Task ProcessCsvFile(IFormFile file, BulkLoanUploadResult results)
        {
            using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
            var lines = new List<string>();
            
            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                if (!string.IsNullOrWhiteSpace(line))
                {
                    lines.Add(line);
                }
            }

            if (lines.Count <= 1)
            {
                throw new Exception("No data rows found in the CSV file");
            }

            // Validate headers
            var headerLine = lines[0];
            var headers = ParseCsvLine(headerLine).Select(h => h?.Trim().ToLower()).ToArray();
            var expectedHeaders = new[] { "member_name", "member_code", "guaranter_1", "guaranter_2", 
                "loan_amount", "bal_loan_amnt", "loan_duration", "loan_type", 
                "loan_approval_date", "loan_emi_no", "remark" };

            for (int i = 0; i < expectedHeaders.Length && i < headers.Length; i++)
            {
                if (headers[i] != expectedHeaders[i])
                {
                    results.Errors.Add($"Invalid header in column {i + 1}. Expected '{expectedHeaders[i]}', found '{headers[i]}'");
                }
            }

            if (results.Errors.Any())
            {
                return;
            }

            // Get member codes for validation
            var memberCodes = await _context.Members
                .Where(m => m.Status == true)
                .ToDictionaryAsync(m => m.MemberCode, m => m.Id);

            // Process data rows
            for (int i = 1; i < lines.Count; i++)
            {
                try
                {
                    var columns = ParseCsvLine(lines[i]);
                    if (columns.Length < 11)
                    {
                        results.Errors.Add($"Row {i + 1}: Insufficient columns. Expected 11, found {columns.Length}");
                        results.FailedCount++;
                        results.TotalProcessed++;
                        continue;
                    }

                    var loanData = new BulkLoanData
                    {
                        MemberName = columns[0]?.Trim(),
                        MemberCode = columns[1]?.Trim(),
                        Guaranter1 = columns[2]?.Trim(),
                        Guaranter2 = columns[3]?.Trim(),
                        LoanAmount = ParseDecimal(columns[4]),
                        BalanceLoanAmount = ParseDecimal(columns[5]),
                        LoanDuration = ParseInt(columns[6]),
                        LoanType = columns[7]?.Trim(),
                        LoanApprovalDate = ParseDate(columns[8]),
                        LoanEmiNo = ParseDecimal(columns[9]),
                        Remark = columns[10]?.Trim()
                    };

                    // Skip empty rows
                    if (IsEmptyRow(loanData))
                    {
                        continue;
                    }

                    await ProcessLoanRecord(loanData, memberCodes, results, i + 1);
                }
                catch (Exception ex)
                {
                    results.Errors.Add($"Row {i + 1}: Error processing row - {ex.Message}");
                    results.FailedCount++;
                }
                results.TotalProcessed++;
            }
        }

        private bool IsEmptyRow(BulkLoanData data)
        {
            return string.IsNullOrWhiteSpace(data.MemberName) && 
                   string.IsNullOrWhiteSpace(data.MemberCode) && 
                   data.LoanAmount <= 0;
        }

        private async Task ProcessLoanRecord(BulkLoanData data, Dictionary<string, int> memberCodes, 
            BulkLoanUploadResult results, int rowNumber)
        {
            var validationErrors = ValidateLoanData(data, memberCodes);
            if (validationErrors.Any())
            {
                results.Errors.Add($"Row {rowNumber}: {string.Join(", ", validationErrors)}");
                results.FailedCount++;
                return;
            }

            try
            {
                var currentUserId = GetCurrentUserId();
                var memberId = memberCodes[data.MemberCode];

                // Check if member already has an active loan
                var existingLoan = await _context.LoanDetails
                    .Where(l => l.MemberId == memberId && 
                               (l.CurrentStatus == "Approved" || l.CurrentStatus == "Active"))
                    .FirstOrDefaultAsync();

                if (existingLoan != null)
                {
                    results.Errors.Add($"Row {rowNumber}: Member {data.MemberCode} already has an active loan (ID: {existingLoan.LoanRequestId})");
                    results.FailedCount++;
                    return;
                }

                // Calculate EMI if not provided
                var monthlyEmi = data.LoanEmiNo > 0 ? data.LoanEmiNo : 
                    CalculateEMI(data.LoanAmount, 12.0m, data.LoanDuration);

                // Set balance amount if not provided
                var balanceAmount = data.BalanceLoanAmount > 0 ? data.BalanceLoanAmount : data.LoanAmount;

                var loan = new LoanDetails
                {
                    LoanRequestId = Guid.NewGuid(),
                    MemberId = memberId,
                    LoanType = data.LoanType,
                    LoanAmount = data.LoanAmount,
                    BalanceAmount = balanceAmount, // Add this field if it exists in your model
                    InterestRate = 12.0m, // Default interest rate - you might want to make this configurable
                    TenureMonths = data.LoanDuration,
                    EMI = monthlyEmi,
                    LoanDate = data.LoanApprovalDate,
                    // ApprovalDate = data.LoanApprovalDate, // Add this if separate from LoanDate
                    ClerkId = currentUserId,
                    CreatedAt = DateTime.Now,
                    CreatedBy = currentUserId,
                    UpdatedAt = DateTime.Now,
                    // UpdatedBy = currentUserId,
                    CurrentStatus = "Approved", // Set as approved for bulk uploads
                    // Remarks = data.Remark,
                    
                    // // Additional fields for guarantors if your model supports them
                    // Guarantor1Id = await GetGuarantorId(data.Guaranter1),
                    // Guarantor2Id = await GetGuarantorId(data.Guaranter2),
                    
                    // // Bulk upload specific fields
                    // IsBulkUploaded = true,
                    // BulkUploadDate = DateTime.Now
                };

                _context.LoanDetails.Add(loan);
                await _context.SaveChangesAsync();
                
                // Track successful loan ID for reporting
                results.SuccessfulLoanIds.Add(loan.LoanRequestId.ToString());
                results.SuccessCount++;
                
                _logger.LogInformation($"Successfully created loan {loan.LoanRequestId} for member {data.MemberCode}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Database error processing row {rowNumber} for member {data.MemberCode}");
                results.Errors.Add($"Row {rowNumber}: Database error - {ex.Message}");
                results.FailedCount++;
            }
        }

        private async Task<int?> GetGuarantorId(string guarantorCode)
        {
            if (string.IsNullOrWhiteSpace(guarantorCode))
                return null;

            var member = await _context.Members
                .Where(m => m.MemberCode == guarantorCode && m.Status == true)
                .FirstOrDefaultAsync();

            return member?.Id;
        }

        private List<string> ValidateLoanData(BulkLoanData data, Dictionary<string, int> memberCodes)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(data.MemberName))
                errors.Add("Member name is required");

            if (string.IsNullOrWhiteSpace(data.MemberCode))
                errors.Add("Member code is required");
            else if (!memberCodes.ContainsKey(data.MemberCode))
                errors.Add($"Member code '{data.MemberCode}' not found in system");

            if (data.LoanAmount <= 0)
                errors.Add("Loan amount must be greater than 0");

            if (data.LoanAmount > 10000000) // 1 crore limit
                errors.Add("Loan amount cannot exceed 1,00,00,000");

            if (data.LoanDuration <= 0)
                errors.Add("Loan duration must be greater than 0");

            if (data.LoanDuration > 360) // 30 years max
                errors.Add("Loan duration cannot exceed 360 months");

            if (string.IsNullOrWhiteSpace(data.LoanType))
                errors.Add("Loan type is required");

            if (data.LoanApprovalDate == DateTime.MinValue)
                errors.Add("Valid loan approval date is required");

            if (data.LoanApprovalDate > DateTime.Now)
                errors.Add("Loan approval date cannot be in the future");

            if (data.LoanApprovalDate < DateTime.Now.AddYears(-10))
                errors.Add("Loan approval date cannot be more than 10 years old");

            // Validate balance amount if provided
            if (data.BalanceLoanAmount > 0 && data.BalanceLoanAmount > data.LoanAmount)
                errors.Add("Balance amount cannot be greater than loan amount");

            return errors;
        }

        private decimal CalculateEMI(decimal principal, decimal annualRate, int tenureMonths)
        {
            if (annualRate == 0) return principal / tenureMonths;
            
            var monthlyRate = annualRate / (12 * 100);
            var emi = (principal * monthlyRate * (decimal)Math.Pow((double)(1 + monthlyRate), tenureMonths)) /
                      ((decimal)Math.Pow((double)(1 + monthlyRate), tenureMonths) - 1);
            
            return Math.Round(emi, 2);
        }

        // Helper methods for parsing
        private decimal ParseDecimal(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return 0;
            
            // Remove common formatting characters
            value = value.Replace(",", "").Replace("$", "").Replace("₹", "").Replace(" ", "").Trim();
            
            return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : 0;
        }

        private int ParseInt(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return 0;
            return int.TryParse(value.Replace(",", "").Replace(" ", ""), out var result) ? result : 0;
        }

        private DateTime ParseDate(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return DateTime.MinValue;

            var formats = new[]
            {
                "M/d/yyyy", "MM/dd/yyyy", "d/M/yyyy", "dd/MM/yyyy",
                "yyyy-MM-dd", "dd-MM-yyyy", "MM-dd-yyyy",
                "M/d/yy", "MM/dd/yy", "d/M/yy", "dd/MM/yy",
                "yyyy/MM/dd", "dd/MM/yyyy HH:mm:ss", "MM/dd/yyyy HH:mm:ss"
            };

            foreach (var format in formats)
            {
                if (DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, 
                    DateTimeStyles.None, out var result))
                {
                    return result;
                }
            }

            return DateTime.TryParse(value, out var fallbackResult) ? fallbackResult : DateTime.MinValue;
        }

        private string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            var inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(current.ToString().Trim());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
            
            result.Add(current.ToString().Trim());
            return result.ToArray();
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdClaim, out int userId) ? userId : 1; // Default to 1 if not found
        }

        // // GET: BulkLoan/GetUploadHistory - Optional endpoint to show upload history
        // [HttpGet]
        // public async Task<IActionResult> GetUploadHistory()
        // {
        //     try
        //     {
        //         var recentUploads = await _context.LoanDetails
        //             .Where(l => l.IsBulkUploaded == true)
        //             .OrderByDescending(l => l.BulkUploadDate)
        //             .Take(10)
        //             .Select(l => new {
        //                 l.LoanRequestId,
        //                 l.LoanAmount,
        //                 l.LoanType,
        //                 MemberName = l.Member.Name, // Assuming navigation property exists
        //                 l.BulkUploadDate,
        //                 l.CurrentStatus
        //             })
        //             .ToListAsync();

        //         return Json(new { success = true, data = recentUploads });
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Error fetching upload history");
        //         return Json(new { success = false, message = "Error fetching upload history" });
        //     }
        // }
    }

    // Supporting classes
    public class BulkLoanData
    {
        public string MemberName { get; set; } = string.Empty;
        public string MemberCode { get; set; } = string.Empty;
        public string Guaranter1 { get; set; } = string.Empty;
        public string Guaranter2 { get; set; } = string.Empty;
        public decimal LoanAmount { get; set; }
        public decimal BalanceLoanAmount { get; set; }
        public int LoanDuration { get; set; }
        public string LoanType { get; set; } = string.Empty;
        public DateTime LoanApprovalDate { get; set; }
        public decimal LoanEmiNo { get; set; }
        public string Remark { get; set; } = string.Empty;
    }

    public class BulkLoanUploadResult
    {
        public int TotalProcessed { get; set; }
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
        public List<string> SuccessfulLoanIds { get; set; } = new List<string>();
    }

    public class FileValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }
}