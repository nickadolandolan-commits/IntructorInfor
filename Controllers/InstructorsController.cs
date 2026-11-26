
using InstructorInfoSystem.Data;
using InstructorInfoSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstructorInfoSystem.Controllers
{
    [Authorize]
    public class InstructorsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InstructorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // READ: Display all instructors.
        public async Task<IActionResult> Index(
            string? department,
            string? searchString,
            int page = 1,
            string? sortOrder = null)
        {
            const int pageSize = 10;

            var instructors = _context.Instructors
                .AsNoTracking()
                .AsQueryable();

            // Separate ICS and IED
            if (!string.IsNullOrWhiteSpace(department))
            {
                instructors = instructors.Where(i =>
                    i.Department == department);
            }

            // Search instructor names
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                var search = searchString.Trim().ToLower();

                instructors = instructors.Where(i =>
                    i.FullName.ToLower().Contains(search) ||
                    i.Email.ToLower().Contains(search));
            }

            var totalCount = await instructors.CountAsync();

            var totalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize);

            page = totalPages > 0
                ? Math.Clamp(page, 1, totalPages)
                : 1;

            instructors = sortOrder switch
            {
                "fullName_desc" =>
                    instructors.OrderByDescending(i => i.FullName),

                _ => instructors.OrderBy(i => i.FullName)
            };

            var results = await instructors
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewData["Department"] = department;
            ViewData["CurrentFilter"] = searchString;
            ViewData["CurrentSort"] = sortOrder;
            ViewData["CurrentPage"] = page;
            ViewData["TotalPages"] = totalPages;
            ViewData["TotalCount"] = totalCount;

            return View(results);
        }

        // CREATE: Display the Add Instructor form.
        [HttpGet]
        public IActionResult Create(string? department)
        {
            var instructor = new Instructor();

            if (department == "ICS" || department == "IED")
            {
                instructor.Department = department;
            }

            return View(instructor);
        }

        // CREATE: Save a new instructor.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Instructor instructor)
        {
            if (ModelState.IsValid)
            {
                _context.Instructors.Add(instructor);

                await _context.SaveChangesAsync();

                TempData["Message"] =
                    "Instructor added successfully!";

                return RedirectToAction(
                    nameof(Index),
                    new { department = instructor.Department }
                );
            }

            return View(instructor);
        }

        // READ: Show one instructor.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var instructor = await _context.Instructors.AsNoTracking()
                .FirstOrDefaultAsync(i => i.InstructorId == id);
            return instructor == null ? NotFound() : View(instructor);
        }

        // UPDATE: Display edit form.
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var instructor = await _context.Instructors.FindAsync(id);
            return instructor == null ? NotFound() : View(instructor);
        }

        // UPDATE: Save changes.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Instructor instructor)
        {
            if (id != instructor.InstructorId) return NotFound();
            if (!ModelState.IsValid) return View(instructor);
            try
            {
                _context.Update(instructor);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Instructor updated successfully!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Instructors.AnyAsync(i => i.InstructorId == id)) return NotFound();
                throw;
            }
            return RedirectToAction(nameof(Index), new { department = instructor.Department });
        }

        // DELETE: Confirmation page.
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var instructor = await _context.Instructors.AsNoTracking()
                .FirstOrDefaultAsync(i => i.InstructorId == id);
            return instructor == null ? NotFound() : View(instructor);
        }

        // DELETE: Remove record.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var instructor = await _context.Instructors.FindAsync(id);
            if (instructor == null) return NotFound();
            var department = instructor.Department;
            _context.Instructors.Remove(instructor);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Instructor deleted successfully.";
            return RedirectToAction(nameof(Index), new { department });
        }
    }
}
