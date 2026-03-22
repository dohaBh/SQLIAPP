using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using TaskManager.data;
using TaskManager.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace TaskManager.Areas.Admin.Controllers
{
	[Area("Admin")]
	public class TasksController : Controller
	{
		private readonly ApplicationDbContext _context;
		private readonly UserManager<User> _userManager;
		private readonly ILogger<TasksController> _logger;

		public TasksController(
			ApplicationDbContext context,
			UserManager<User> userManager,
			ILogger<TasksController> logger)
		{
			_context = context;
			_userManager = userManager;
			_logger = logger;
		}

		// GET: Admin/Tasks
		public async Task<IActionResult> Index(
			string sortBy = "duedate",
			string sortOrder = "asc",
			string filterStatus = "",
			string filterPriority = "",
			string filterUser = "",
			string search = "")
		{
			var currentUser = await _userManager.GetUserAsync(User);
			if (currentUser == null)
			{
				_logger.LogWarning("Utilisateur non authentifié");
				return RedirectToAction("Login", "Account", new { area = "" });
			}

			var query = _context.Tasks
				.Include(t => t.AssignedToUser)
				.Include(t => t.CreatedByUser)
				.Where(t => t.AssignedToUser.ManagerId == currentUser.Id ||
							t.CreatedByUserId == currentUser.Id);

			if (!string.IsNullOrEmpty(filterStatus))
				query = query.Where(t => t.Status == filterStatus);

			if (!string.IsNullOrEmpty(filterPriority))
				query = query.Where(t => t.Priority == filterPriority);

			if (!string.IsNullOrEmpty(filterUser))
				query = query.Where(t => t.AssignedToUserId == filterUser);

			if (!string.IsNullOrEmpty(search))
				query = query.Where(t => t.Title.Contains(search) || t.Description.Contains(search));

			query = sortBy.ToLower() switch
			{
				"title" => sortOrder == "asc" ? query.OrderBy(t => t.Title) : query.OrderByDescending(t => t.Title),
				"priority" => sortOrder == "asc"
					? query.OrderBy(t => t.Priority == "High" ? 1 : t.Priority == "Medium" ? 2 : 3)
					: query.OrderByDescending(t => t.Priority == "High" ? 1 : t.Priority == "Medium" ? 2 : 3),
				_ => sortOrder == "asc" ? query.OrderBy(t => t.DueDate) : query.OrderByDescending(t => t.DueDate)
			};

			var managedUsers = await _userManager.Users
				.Where(u => u.ManagerId == currentUser.Id)
				.ToListAsync();

			ViewBag.Users = new SelectList(managedUsers, "Id", "UserName");
			ViewBag.Stats = new
			{
				Total = await query.CountAsync(),
				Todo = await query.CountAsync(t => t.Status == "To Do"),
				InProgress = await query.CountAsync(t => t.Status == "In Progress"),
				Completed = await query.CountAsync(t => t.Status == "Completed")
			};

			ViewBag.FilterStatus = filterStatus;
			ViewBag.FilterPriority = filterPriority;
			ViewBag.FilterUser = filterUser;
			ViewBag.Search = search;
			ViewBag.SortBy = sortBy;
			ViewBag.SortOrder = sortOrder;

			return View("~/Areas/Admin/Views/Tasks/Index.cshtml", await query.ToListAsync());
		}

		// GET: Admin/Tasks/Create
		[HttpGet]
		public async Task<IActionResult> Create()
		{
			Console.WriteLine("=== GET ===");
			var currentUser = await _userManager.GetUserAsync(User);
			if (currentUser == null)
			{
				_logger.LogWarning("Utilisateur non authentifié");
				return RedirectToAction("Login", "Account", new { area = "" });
			}

			await LoadAssignees(currentUser.Id);

			var model = new TaskModel
			{
				DueDate = DateTime.Now.AddDays(7),
				Priority = "Medium",
				Status = "To Do"
			};

			return View("~/Areas/Admin/Views/Tasks/Create.cshtml", model);
		}

		// POST: Admin/Tasks/Create
		[HttpPost]
		public async Task<IActionResult> Create(TaskModel taskModel)
		{
			// Afficher dans la console terminal (sortie standard)
			Console.WriteLine("=== Données reçues dans le formulaire ===");
			Console.WriteLine($"Title: {taskModel.Title}");
			Console.WriteLine($"Description: {taskModel.Description}");
			Console.WriteLine($"DueDate: {taskModel.DueDate}");
			Console.WriteLine($"Priority: {taskModel.Priority}");
			Console.WriteLine($"Status: {taskModel.Status}");
			Console.WriteLine($"AssignedToUserId: {taskModel.AssignedToUserId}");
			var currentUser = await _userManager.GetUserAsync(User);
			if (currentUser == null)
			{
				_logger.LogWarning("Utilisateur non authentifié");
				return RedirectToAction("Login", "Account", new { area = "" });
			}

			taskModel.CreatedByUserId = currentUser.Id;
			taskModel.CreatedDate = DateTime.Now;

			if (string.IsNullOrWhiteSpace(taskModel.Title))
			{
				ModelState.AddModelError("Title", "Le titre est obligatoire.");
			}

			if (!ModelState.IsValid)
			{
				await LoadAssignees(currentUser.Id);
				return View("~/Areas/Admin/Views/Tasks/Create.cshtml", taskModel);
			}

			_context.Add(taskModel);
			await _context.SaveChangesAsync();

			TempData["Success"] = "Tâche créée avec succès !";
			return RedirectToAction(nameof(Index));

		}

		private async Task LoadAssignees(string managerId)
		{
			var managedUsers = await _userManager.Users
				.Where(u => u.ManagerId == managerId)
				.ToListAsync();

			ViewBag.AssignedToUsers = new SelectList(managedUsers, "Id", "UserName");
		}

		// GET: Admin/Tasks/Edit/5
		public async Task<IActionResult> Edit(int? id)
		{
			if (id == null) return NotFound();

			var taskModel = await _context.Tasks.FindAsync(id);
			if (taskModel == null) return NotFound();

			var currentUser = await _userManager.GetUserAsync(User);
			if (currentUser == null) return RedirectToAction("Login", "Account", new { area = "" });

			var isAuthorized = taskModel.CreatedByUserId == currentUser.Id ||
							   (taskModel.AssignedToUser != null && taskModel.AssignedToUser.ManagerId == currentUser.Id);

			if (!isAuthorized) return Forbid();

			await LoadAssignees(currentUser.Id);

			return View("~/Areas/Admin/Views/Tasks/Edit.cshtml", taskModel);
		}


[HttpPost]
public async Task<IActionResult> Edit(int id, TaskModel taskModel)
{
    Console.WriteLine($"Début de la méthode Edit - ID reçu: {id}, TaskModel ID: {taskModel?.Id}");
    
    if (id != taskModel.Id)
    {
        Console.WriteLine($"ID mismatch - Paramètre ID: {id}, TaskModel ID: {taskModel.Id}");
        return NotFound();
    }

    Console.WriteLine("Récupération de l'utilisateur courant...");
    var currentUser = await _userManager.GetUserAsync(User);
    if (currentUser == null)
    {
        Console.WriteLine("Utilisateur non connecté - Redirection vers Login");
        return RedirectToAction("Login", "Account", new { area = "" });
    }
    Console.WriteLine($"Utilisateur courant: {currentUser.Id} - {currentUser.UserName}");

    Console.WriteLine($"Recherche de la tâche originale avec ID: {id}");
    var originalTask = await _context.Tasks
        .Include(t => t.AssignedToUser)
        .FirstOrDefaultAsync(t => t.Id == id);

    if (originalTask == null)
    {
        Console.WriteLine($"Tâche non trouvée avec ID: {id}");
        return NotFound();
    }
    Console.WriteLine($"Tâche trouvée - Créateur: {originalTask.CreatedByUserId}, Assigné à: {originalTask.AssignedToUserId}");

    var isAuthorized = originalTask.CreatedByUserId == currentUser.Id ||
                      (originalTask.AssignedToUser != null && originalTask.AssignedToUser.ManagerId == currentUser.Id);
    
    Console.WriteLine($"Vérification autorisation - Résultat: {isAuthorized}");
    if (!isAuthorized)
    {
        Console.WriteLine("Accès non autorisé - Forbid()");
        return Forbid();
    }

    Console.WriteLine("Validation du ModelState...");
    if (ModelState.IsValid)
    {
        Console.WriteLine("ModelState valide - Début de la mise à jour");
        try
        {
            Console.WriteLine("Mise à jour des propriétés de la tâche...");
            originalTask.Title = taskModel.Title;
            originalTask.Description = taskModel.Description;
            originalTask.DueDate = taskModel.DueDate;
            originalTask.Priority = taskModel.Priority;
            originalTask.Status = taskModel.Status;
            originalTask.AssignedToUserId = taskModel.AssignedToUserId;
            originalTask.LastUpdated = DateTime.Now;

            Console.WriteLine($"Nouveau statut: {taskModel.Status}");
            if (taskModel.Status == "Completed" && originalTask.CompletedDate == null)
            {
                originalTask.CompletedDate = DateTime.Now;
                Console.WriteLine("Tâche marquée comme complétée - Date de complétion définie");
            }
            else if (taskModel.Status != "Completed")
            {
                originalTask.CompletedDate = null;
                Console.WriteLine("Tâche non complétée - Date de complétion réinitialisée");
            }

            Console.WriteLine("Sauvegarde des modifications...");
            _context.Update(originalTask);
            await _context.SaveChangesAsync();

            Console.WriteLine("Sauvegarde réussie");
            TempData["Success"] = "Tâche mise à jour avec succès!";
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Console.WriteLine($"Exception de concurrence: {ex.Message}");
            if (!_context.Tasks.Any(e => e.Id == taskModel.Id))
            {
                Console.WriteLine("Tâche introuvable dans la base de données après exception");
                return NotFound();
            }
            else
            {
                Console.WriteLine("Erreur inattendue de concurrence");
                throw;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception générale: {ex.Message}");
            throw;
        }
        
        Console.WriteLine("Redirection vers Index");
        return RedirectToAction(nameof(Index));
    }

    Console.WriteLine("ModelState invalide - Rechargement des assignés");
    await LoadAssignees(currentUser.Id);
    
    var errors = ModelState.Values.SelectMany(v => v.Errors);
    foreach (var error in errors)
    {
        Console.WriteLine($"Erreur de validation: {error.ErrorMessage}");
    }
    
    return View("~/Areas/Admin/Views/Tasks/Edit.cshtml", taskModel);
}
		// GET: Admin/Tasks/Delete/5
		public async Task<IActionResult> Delete(int? id)
		{
			if (id == null) return NotFound();

			var taskModel = await _context.Tasks
				.Include(t => t.AssignedToUser)
				.Include(t => t.CreatedByUser)
				.FirstOrDefaultAsync(m => m.Id == id);

			if (taskModel == null) return NotFound();

			var currentUser = await _userManager.GetUserAsync(User);
			if (currentUser == null) return RedirectToAction("Login", "Account", new { area = "" });

			var isAuthorized = taskModel.CreatedByUserId == currentUser.Id ||
							   (taskModel.AssignedToUser != null && taskModel.AssignedToUser.ManagerId == currentUser.Id);

			if (!isAuthorized) return Forbid();

			return View("~/Areas/Admin/Views/Tasks/Delete.cshtml", taskModel);
		}

		// POST: Admin/Tasks/Delete/5
		[HttpPost, ActionName("Delete")]
		public async Task<IActionResult> DeleteConfirmed(int id)
		{
			var taskModel = await _context.Tasks.FindAsync(id);
			if (taskModel == null) return NotFound();

			var currentUser = await _userManager.GetUserAsync(User);
			if (currentUser == null) return RedirectToAction("Login", "Account", new { area = "" });

			var isAuthorized = taskModel.CreatedByUserId == currentUser.Id ||
							   (taskModel.AssignedToUser != null && taskModel.AssignedToUser.ManagerId == currentUser.Id);

			if (!isAuthorized) return Forbid();

			_context.Tasks.Remove(taskModel);
			await _context.SaveChangesAsync();

			TempData["Success"] = "Tâche supprimée avec succès!";
			return RedirectToAction(nameof(Index));

		}

		private bool TaskModelExists(int id)
		{
			return _context.Tasks.Any(e => e.Id == id);
		}
		[HttpPost]
[HttpPost]
public async Task<IActionResult> UpdateStatus([FromBody] UpdateStatusDto model)
{
    try
    {
        var task = await _context.Tasks
            .Include(t => t.AssignedToUser)
            .FirstOrDefaultAsync(t => t.Id == model.Id);

        if (task == null)
            return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        var isAuthorized = task.CreatedByUserId == currentUser.Id ||
                          (task.AssignedToUser != null && task.AssignedToUser.ManagerId == currentUser.Id);

        if (!isAuthorized)
            return Forbid();

        task.Status = model.Status;
        task.LastUpdated = DateTime.Now;

        await _context.SaveChangesAsync();

        return Ok(new { success = true });
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Erreur lors de la mise à jour du statut de la tâche.");
        return StatusCode(500, "Erreur interne");
    }
}
public class UpdateStatusDto
{
    public int Id { get; set; }
    public string Status { get; set; }
}


    }
}
