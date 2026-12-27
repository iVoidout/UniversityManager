
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class StaffController : Controller
{
    [HttpGet]
    public async Task<IActionResult> Directory(string? search, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 100) return BadRequest();
        return View(await _repository.GetStaffRecordsAsync(search, page, academicRolesOnly: true));
    }

    [HttpGet]
    [HttpGet]
    public async Task<IActionResult> Accounts(string? search)
    {
        search = string.IsNullOrWhiteSpace(search)
            ? null
            : search.Trim();

        if (search?.Length > 100)
            return BadRequest("Enter at most 100 characters.");

        var staffRecords = await _repository.GetStaffAccountsAsync(search);

        foreach (var staff in staffRecords)
        {
            var user = await _userManager.FindByNameAsync(
                staff.StaffId.ToString());

            if (user == null || user.StaffId != staff.StaffId)
            {
                continue;
            }

            staff.HasAccount = true;

            var roles = await _userManager.GetRolesAsync(user);

            staff.HasAdminRole = roles.Contains("Admin");
            staff.HasInstructorRole = roles.Contains("Instructor");

            staff.IsLockedOut = await _userManager.IsLockedOutAsync(user);
        }

        return View(staffRecords);
    }

    [HttpGet]
    public async Task<IActionResult> Records(string? search, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 10) return BadRequest("Enter at most 10 characters.");
        var model = await _repository.GetStaffRecordsAsync(search, page);
        return View("~/Views/Staff/Records.cshtml", model);
    }

    [HttpGet]
    public async Task<IActionResult> EditRecord(int id)
    {
        var form = await _repository.GetStaffRecordAsync(id);
        if (form is null) return NotFound();
        await LoadRecordOptionsAsync(form);
        return View("~/Views/Staff/EditRecord.cshtml", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRecord(StaffEditForm form)
    {
        var existing = await _repository.GetStaffRecordAsync(form.StaffId);
        if (existing is null) return NotFound();
        form.NationalId = existing.NationalId;
        form.Department = existing.Department;
        form.Role = existing.Role;
        if (form.BirthDate?.Date > DateTime.Today ||
            (form.BirthDate.HasValue && form.HiringDate.HasValue && form.BirthDate > form.HiringDate))
            ModelState.AddModelError(nameof(form.BirthDate), "Birth date cannot be after today or hiring.");
        if (ModelState.IsValid)
        {
            try
            {
                await _repository.UpdateStaffRecordAsync(form);

                var identityError = await SyncStaffIdentityRolesAsync(form);

                if (identityError is null)
                {
                    TempData["StaffRecordSuccess"] =
                        "Staff record and account permissions updated successfully.";
                }
                else
                {
                    TempData["StaffRecordWarning"] =
                        $"Staff record was updated, but account permissions could not be synchronized: {identityError}";
                }

                return RedirectToAction(nameof(Records));
            }
            catch (SqlException ex)
            {
                form.ErrorMessage = ex.Number switch
                {
                    50068 => "Staff member does not exist.",
                    50060 => "First and last names are required.",
                    50062 => "Select a valid gender.",
                    50063 => "Hiring date is required.",
                    50064 => "Birth date cannot be after today or hiring.",
                    50004 => "Department does not exist.",
                    50066 => "Select an existing staff role.",
                    50067 => "The selected department already has a head.",
                    50069 => "This instructor has course offerings and cannot be removed from instructors.",
                    50070 => "The Instructor academic role requires instructor status.",
                    _ => "The staff record could not be saved."
                };
            }
        }
        await LoadRecordOptionsAsync(form);
        return View("~/Views/Staff/EditRecord.cshtml", form);
    }

    private async Task LoadRecordOptionsAsync(StaffEditForm form)
    {
        form.Departments = await _repository.GetDepartmentsAsync();
        form.Roles = await _repository.GetStaffRolesAsync();
    }

    private readonly UniversityRepository _repository;
    private readonly UserManager<ApplicationUser> _userManager;

    public StaffController(
        UniversityRepository repository,
        UserManager<ApplicationUser> userManager)
    {
        _repository = repository;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var form = new StaffRegistrationViewModel();
        await LoadOptionsAsync(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(StaffRegistrationViewModel form)
    {
        if (form.RoleId is not (1 or 2 or 3))
            ModelState.AddModelError(nameof(form.RoleId), "Select a valid staff role.");

        if (form.BirthDate?.Date > DateTime.Today ||
            (form.BirthDate.HasValue &&
             form.HiringDate.HasValue &&
             form.BirthDate > form.HiringDate))
        {
            ModelState.AddModelError(
                nameof(form.BirthDate),
                "Birth date cannot be after today or the hiring date.");
        }

        if (ModelState.IsValid)
        {
            try
            {

                int staffId = await _repository.RegisterStaffAsync(form);

                // Ordinary Staff do not receive Identity accounts.
                if (form.RoleId == 3)
                {
                    TempData["StaffRegistrationSuccess"] =
                        $"Staff registered successfully. Staff ID: {staffId}. No login account was created.";

                    return RedirectToAction(nameof(Register));
                }

                string identityRole = form.RoleId switch
                {
                    1 => "Instructor",
                    2 => "Admin",
                    _ => throw new InvalidOperationException("Invalid staff role.")
                };

                var user = new ApplicationUser
                {
                    UserName = staffId.ToString(),
                    StaffId = staffId
                };

                var createResult = await _userManager.CreateAsync(
                    user,
                    form.NationalId.Trim());

                if (!createResult.Succeeded)
                {
                    form.ErrorMessage =
                        $"Staff record #{staffId} was created, but the login account failed: " +
                        string.Join("; ", createResult.Errors.Select(e => e.Description));

                    await LoadOptionsAsync(form);
                    return View(form);
                }

                var roleResult = await _userManager.AddToRoleAsync(user, identityRole);

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    form.ErrorMessage =
                        $"Staff record #{staffId} was created, but role assignment failed: " +
                        string.Join("; ", roleResult.Errors.Select(e => e.Description));

                    await LoadOptionsAsync(form);
                    return View(form);
                }

                TempData["StaffRegistrationSuccess"] =
                    $"Staff registered successfully. Staff ID: {staffId}. " +
                    $"Username: {staffId}. Identity role: {identityRole}.";

                return RedirectToAction(nameof(Register));

                var user = new ApplicationUser
                {
                    UserName = staffId.ToString(),
                    StaffId = staffId
                };


                var createResult = await _userManager.CreateAsync(
                    user,
                    form.NationalId.Trim());

                if (!createResult.Succeeded)
                {
                    form.ErrorMessage =
                        $"Staff record #{staffId} was created, but the login account failed: " +
                        string.Join("; ", createResult.Errors.Select(e => e.Description));

                    await LoadOptionsAsync(form);
                    return View(form);
                }
                var roleResult = await _userManager.AddToRoleAsync(
                    user,
                    identityRole);

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    form.ErrorMessage =
                        $"Staff record #{staffId} was created, but role assignment failed: " +
                        string.Join("; ", roleResult.Errors.Select(e => e.Description));

                    await LoadOptionsAsync(form);
                    return View(form);
                }

                TempData["StaffRegistrationSuccess"] =
                    $"Staff registered successfully. " +
                    $"Staff ID: {staffId}. " +
                    $"Username: {staffId}. " +
                    $"Identity role: {identityRole}.";

                return RedirectToAction(nameof(Register));
            }
            catch (SqlException ex)
            {
                form.ErrorMessage = ex.Number switch
                {
                    50060 => "First and last names are required.",
                    50061 => "National ID must contain 10 characters.",
                    50062 => "Select a valid gender.",
                    50063 => "Hiring date is required.",
                    50064 => "Birth date cannot be after today or the hiring date.",
                    50065 or 2627 or 2601 => "This national ID is already registered.",
                    50004 => "The department does not exist.",
                    50066 => "Select an existing staff role.",
                    50067 => "This department already has a head. Select another department.",
                    _ => "Staff registration could not be completed."
                };
            }
        }

        await LoadOptionsAsync(form);
        return View(form);
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAccount(int staffId)
    {
        var staff = await _repository.GetStaffRecordAsync(staffId);

        if (staff == null)
        {
            TempData["Error"] = "Staff member not found.";
            return RedirectToAction(nameof(Accounts));
        }

        if (staff.RoleId == 3)
        {
            TempData["Error"] =
                "Ordinary staff members are not eligible for login accounts.";

            return RedirectToAction(nameof(Accounts));
        }

        if (string.IsNullOrWhiteSpace(staff.NationalId))
        {
            TempData["Error"] = "Staff member has no National ID.";
            return RedirectToAction(nameof(Accounts));
        }

        var existingUser = await _userManager.FindByNameAsync(
            staffId.ToString());

        if (existingUser != null)
        {
            TempData["Error"] = existingUser.StaffId == staffId
                ? "An account already exists for this staff member."
                : "An account with this username already exists.";

            return RedirectToAction(nameof(Accounts));
        }

        var user = new ApplicationUser
        {
            UserName = staffId.ToString(),
            StaffId = staffId
        };

        var createResult = await _userManager.CreateAsync(
            user,
            staff.NationalId.Trim());

        if (!createResult.Succeeded)
        {
            TempData["Error"] = string.Join(
                "; ",
                createResult.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Accounts));
        }

        var desiredRoles = new List<string>();

        if (staff.RoleId == 2)
            desiredRoles.Add("Admin");

        if (staff.RoleId == 1 || staff.IsInstructor)
            desiredRoles.Add("Instructor");

        foreach (var role in desiredRoles)
        {
            var roleResult = await _userManager.AddToRoleAsync(user, role);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                TempData["Error"] =
                    "Account creation failed during role assignment: " +
                    string.Join(
                        "; ",
                        roleResult.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Accounts));
            }
        }

        TempData["Success"] =
            $"Account created successfully for staff member {staffId}.";

        return RedirectToAction(nameof(Accounts));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int staffId)
    {
        var staff = await _repository.GetStaffRecordAsync(staffId);

        if (staff == null || string.IsNullOrWhiteSpace(staff.NationalId))
        {
            TempData["Error"] =
                "Staff member not found or has no National ID.";

            return RedirectToAction(nameof(Accounts));
        }

        var user = await _userManager.FindByNameAsync(
            staffId.ToString());

        if (user == null || user.StaffId != staffId)
        {
            TempData["Error"] =
                "Staff account not found or incorrectly linked.";

            return RedirectToAction(nameof(Accounts));
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);

        var result = await _userManager.ResetPasswordAsync(
            user,
            token,
            staff.NationalId.Trim());

        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Accounts));
        }

        TempData["Success"] =
            $"Password reset for staff member {staffId}.";

        return RedirectToAction(nameof(Accounts));
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAccountStatus(
        int staffId,
        bool disable)
    {
        var user = await _userManager.FindByNameAsync(
            staffId.ToString());

        if (user == null || user.StaffId != staffId)
        {
            TempData["Error"] =
                "Staff account not found or incorrectly linked.";

            return RedirectToAction(nameof(Accounts));
        }

        user.LockoutEnabled = true;

        var result = await _userManager.SetLockoutEndDateAsync(
            user,
            disable ? DateTimeOffset.MaxValue : null);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? (disable ? "Account disabled." : "Account enabled.")
                : "Could not update account status.";

        return RedirectToAction(nameof(Accounts));
    }
    private async Task<string?> SyncStaffIdentityRolesAsync(StaffEditForm form)
    {
        var user = await _userManager.FindByNameAsync(form.StaffId.ToString());

        if (user != null && user.StaffId != form.StaffId)
            return "The account username belongs to a different staff member.";

        // Ordinary Staff must not have an Identity account.
        if (form.RoleId == 3)
        {
            if (user == null)
                return null;

            var deleteResult = await _userManager.DeleteAsync(user);

            return deleteResult.Succeeded
                ? null
                : string.Join("; ", deleteResult.Errors.Select(e => e.Description));
        }

        if (form.RoleId is not (1 or 2))
            return "Invalid academic staff role.";

        bool createdAccount = false;

        // Eligible staff members should have accounts.
        if (user == null)
        {
            if (string.IsNullOrWhiteSpace(form.NationalId))
                return "The staff member has no National ID.";

            user = new ApplicationUser
            {
                UserName = form.StaffId.ToString(),
                StaffId = form.StaffId
            };

            var createResult = await _userManager.CreateAsync(
                user,
                form.NationalId.Trim());

            if (!createResult.Succeeded)
                return string.Join("; ", createResult.Errors.Select(e => e.Description));

            createdAccount = true;
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        var desiredRoles = new HashSet<string>();

        if (form.RoleId == 2)
            desiredRoles.Add("Admin");

        if (form.RoleId == 1 || form.IsInstructor)
            desiredRoles.Add("Instructor");

        foreach (var role in new[] { "Admin", "Instructor" })
        {
            bool currentlyHasRole = currentRoles.Contains(role);
            bool shouldHaveRole = desiredRoles.Contains(role);

            if (currentlyHasRole && !shouldHaveRole)
            {
                var result = await _userManager.RemoveFromRoleAsync(user, role);

                if (!result.Succeeded)
                {
                    if (createdAccount)
                        await _userManager.DeleteAsync(user);

                    return string.Join("; ", result.Errors.Select(e => e.Description));
                }
            }
            else if (!currentlyHasRole && shouldHaveRole)
            {
                var result = await _userManager.AddToRoleAsync(user, role);

                if (!result.Succeeded)
                {
                    if (createdAccount)
                        await _userManager.DeleteAsync(user);

                    return string.Join("; ", result.Errors.Select(e => e.Description));
                }
            }
        }

        return null;
    }
    private async Task LoadOptionsAsync(StaffRegistrationViewModel form)
    {
        try
        {
            form.Departments = await _repository.GetDepartmentsAsync();
            form.Roles = await _repository.GetStaffRolesAsync();
        }
        catch (SqlException)
        {
            form.ErrorMessage ??= "Departments and staff roles could not be loaded.";
        }
    }
}
