using System.Globalization;
using ISKOTrack.Data;
using ISKOTrack.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Controllers;

[Authorize]
public class EligibilityCriteriaController : Controller
{
    private static readonly string[] AllowedFields =
    {
        "Gwa",
        "College",
        "YearLevel",
        "IncomeBracket"
    };

    private static readonly string[] AllowedOperators =
    {
        "<=",
        ">=",
        "="
    };

    private readonly ApplicationDbContext _context;

    public EligibilityCriteriaController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int scholarshipId)
    {
        if (scholarshipId <= 0)
        {
            return BadRequest();
        }

        var scholarship = await _context.Scholarships
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == scholarshipId);

        if (scholarship == null)
        {
            return NotFound();
        }

        SetScholarshipViewData(scholarship);

        var criteria = await _context.EligibilityCriteria
            .AsNoTracking()
            .Where(item =>
                item.ScholarshipId == scholarshipId)
            .OrderBy(item => item.Field)
            .ToListAsync();

        return View(criteria);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var criterion = await _context.EligibilityCriteria
            .AsNoTracking()
            .Include(item => item.Scholarship)
            .FirstOrDefaultAsync(item =>
                item.EligibilityCriteriaId == id);

        if (criterion == null)
        {
            return NotFound();
        }

        return View(criterion);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(int scholarshipId)
    {
        var scholarship = await _context.Scholarships
            .AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == scholarshipId);

        if (scholarship == null)
        {
            return NotFound();
        }

        SetScholarshipViewData(scholarship);

        return View(new EligibilityCriterion
        {
            ScholarshipId = scholarshipId,
            IsStrict = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        int scholarshipId,
        [Bind("Field,Operator,RequiredValue,IsStrict")]
        EligibilityCriterion criterion)
    {
        var scholarship = await _context.Scholarships
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == scholarshipId);

        if (scholarship == null)
        {
            return NotFound();
        }

        criterion.ScholarshipId = scholarshipId;

        NormalizeAndValidateCriterion(
            criterion,
            ModelState);

        if (!ModelState.IsValid)
        {
            SetScholarshipViewData(scholarship);
            return View(criterion);
        }

        _context.EligibilityCriteria.Add(criterion);
        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new
            {
                scholarshipId
            });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(
        int? id,
        int scholarshipId)
    {
        if (id == null)
        {
            return NotFound();
        }

        var criterion = await _context.EligibilityCriteria
            .Include(item => item.Scholarship)
            .FirstOrDefaultAsync(item =>
                item.EligibilityCriteriaId == id &&
                item.ScholarshipId == scholarshipId);

        if (criterion == null)
        {
            return NotFound();
        }

        if (criterion.Scholarship != null)
        {
            SetScholarshipViewData(
                criterion.Scholarship);
        }

        return View(criterion);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(
        int id,
        int scholarshipId,
        [Bind("Field,Operator,RequiredValue,IsStrict")]
        EligibilityCriterion criterion)
    {
        var existingCriterion =
            await _context.EligibilityCriteria
                .FirstOrDefaultAsync(item =>
                    item.EligibilityCriteriaId == id &&
                    item.ScholarshipId == scholarshipId);

        if (existingCriterion == null)
        {
            return NotFound();
        }

        var scholarship = await _context.Scholarships
            .FirstOrDefaultAsync(item =>
                item.ScholarshipId == scholarshipId);

        if (scholarship == null)
        {
            return NotFound();
        }

        NormalizeAndValidateCriterion(
            criterion,
            ModelState);

        if (!ModelState.IsValid)
        {
            criterion.EligibilityCriteriaId = id;
            criterion.ScholarshipId = scholarshipId;

            SetScholarshipViewData(scholarship);

            return View(criterion);
        }

        existingCriterion.Field = criterion.Field;
        existingCriterion.Operator = criterion.Operator;
        existingCriterion.RequiredValue =
            criterion.RequiredValue;
        existingCriterion.IsStrict = criterion.IsStrict;

        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new
            {
                scholarshipId
            });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(
        int? id,
        int scholarshipId)
    {
        if (id == null)
        {
            return NotFound();
        }

        var criterion = await _context.EligibilityCriteria
            .Include(item => item.Scholarship)
            .FirstOrDefaultAsync(item =>
                item.EligibilityCriteriaId == id &&
                item.ScholarshipId == scholarshipId);

        if (criterion == null)
        {
            return NotFound();
        }

        return View(criterion);
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(
        int id,
        int scholarshipId)
    {
        var criterion =
            await _context.EligibilityCriteria
                .FirstOrDefaultAsync(item =>
                    item.EligibilityCriteriaId == id &&
                    item.ScholarshipId == scholarshipId);

        if (criterion == null)
        {
            return NotFound();
        }

        _context.EligibilityCriteria.Remove(criterion);

        await _context.SaveChangesAsync();

        return RedirectToAction(
            nameof(Index),
            new
            {
                scholarshipId
            });
    }

    private void SetScholarshipViewData(
        Scholarship scholarship)
    {
        ViewData["ScholarshipId"] =
            scholarship.ScholarshipId;

        ViewData["ScholarshipTitle"] =
            scholarship.Title;
    }

    private static void NormalizeAndValidateCriterion(
        EligibilityCriterion criterion,
        ModelStateDictionary modelState)
    {
        criterion.Field =
            criterion.Field?.Trim() ?? string.Empty;

        criterion.Operator =
            criterion.Operator?.Trim() ?? string.Empty;

        criterion.RequiredValue =
            criterion.RequiredValue?.Trim()
            ?? string.Empty;

        criterion.Field =
            criterion.Field.ToLowerInvariant() switch
            {
                "gwa" => "Gwa",
                "college" => "College",
                "yearlevel" => "YearLevel",
                "incomebracket" => "IncomeBracket",
                _ => criterion.Field
            };

        if (!AllowedFields.Contains(
                criterion.Field,
                StringComparer.Ordinal))
        {
            modelState.AddModelError(
                nameof(criterion.Field),
                "Choose a valid eligibility field.");
        }

        if (!AllowedOperators.Contains(
                criterion.Operator,
                StringComparer.Ordinal))
        {
            modelState.AddModelError(
                nameof(criterion.Operator),
                "Choose <=, >=, or =.");
        }

        if (string.IsNullOrWhiteSpace(
                criterion.RequiredValue))
        {
            modelState.AddModelError(
                nameof(criterion.RequiredValue),
                "Required value is required.");
        }

        if (criterion.Field == "College" ||
            criterion.Field == "IncomeBracket")
        {
            if (criterion.Operator != "=")
            {
                modelState.AddModelError(
                    nameof(criterion.Operator),
                    "College and Income Bracket must use =.");
            }
        }

        if (criterion.Field == "Gwa")
        {
            var validGwa = decimal.TryParse(
                criterion.RequiredValue,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var gwa);

            if (!validGwa || gwa < 1m || gwa > 5m)
            {
                modelState.AddModelError(
                    nameof(criterion.RequiredValue),
                    "GWA must be between 1.00 and 5.00.");
            }
            else
            {
                criterion.RequiredValue =
                    gwa.ToString(
                        "0.##",
                        CultureInfo.InvariantCulture);
            }
        }

        if (criterion.Field == "YearLevel")
        {
            var validYearLevel = int.TryParse(
                criterion.RequiredValue,
                out var yearLevel);

            if (!validYearLevel ||
                yearLevel < 1 ||
                yearLevel > 5)
            {
                modelState.AddModelError(
                    nameof(criterion.RequiredValue),
                    "Year Level must be between 1 and 5.");
            }
            else
            {
                criterion.RequiredValue =
                    yearLevel.ToString(
                        CultureInfo.InvariantCulture);
            }
        }
    }
}