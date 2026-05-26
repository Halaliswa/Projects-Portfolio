// Controllers/SupportController.cs
using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ScalaPharmacy.Models;
using ScalaPharmacy.ViewModels;

namespace ScalaPharmacy.Controllers
{
    public class SupportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SupportController()
        {
            _context = new ApplicationDbContext();
        }

        // GET: /Support/MyTickets
        [Authorize]
        public async Task<ActionResult> MyTickets()
        {
            var userId = User.Identity.GetUserId();
            var tickets = await _context.SupportTickets
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new TicketViewModel
                {
                    Id = t.Id,
                    TicketNumber = t.TicketNumber,
                    Subject = t.Subject,
                    Message = t.Message.Length > 100 ? t.Message.Substring(0, 100) + "..." : t.Message,
                    Type = t.Type.ToString(),
                    Status = t.Status.ToString(),
                    CreatedAt = t.CreatedAt,
                    ResponseCount = t.Responses.Count
                })
                .ToListAsync();

            var viewModel = new TicketListViewModel
            {
                Tickets = tickets
            };

            return View(viewModel);
        }

        // GET: /Support/Create
        [Authorize]
        public ActionResult Create()
        {
            return View();
        }

        // POST: /Support/Create
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(CreateTicketViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = User.Identity.GetUserId();
                var ticketNumber = GenerateTicketNumber();

                var ticket = new SupportTicket
                {
                    UserId = userId,
                    TicketNumber = ticketNumber,
                    Subject = model.Subject,
                    Message = model.Message,
                    Type = model.Type,
                    Status = TicketStatus.Open,
                    CreatedAt = DateTime.Now
                };

                _context.SupportTickets.Add(ticket);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Ticket #{ticketNumber} created successfully. We will respond shortly.";

                return RedirectToAction("Details", new { id = ticket.Id });
            }

            return View(model);
        }

        // GET: /Support/Details/5
        [Authorize]
        public async Task<ActionResult> Details(int id)
        {
            var userId = User.Identity.GetUserId();
            var isStaff = User.IsInRole("Admin") || User.IsInRole("Manager") || User.IsInRole("Pharmacist");

            var ticket = await _context.SupportTickets
                .Include(t => t.User)
                .Include(t => t.Responses)
                .Include(t => t.Responses.Select(r => r.ResponderUser))
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null)
            {
                return HttpNotFound();
            }

            // Check if user owns this ticket or is staff
            if (ticket.UserId != userId && !isStaff)
            {
                return new HttpUnauthorizedResult();
            }

            var viewModel = new TicketDetailViewModel
            {
                Ticket = ticket,
                Responses = ticket.Responses.OrderBy(r => r.RespondedAt).ToList(),
                CanRespond = isStaff || (ticket.Status != TicketStatus.Closed),
                CanClose = isStaff && ticket.Status != TicketStatus.Closed
            };

            return View(viewModel);
        }

        // POST: /Support/Respond/5
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Respond(int id, string response)
        {
            if (string.IsNullOrWhiteSpace(response))
            {
                TempData["Error"] = "Response cannot be empty.";
                return RedirectToAction("Details", new { id = id });
            }

            var ticket = await _context.SupportTickets.FindAsync(id);
            if (ticket == null)
            {
                return HttpNotFound();
            }

            var userId = User.Identity.GetUserId();
            var isStaff = User.IsInRole("Admin") || User.IsInRole("Manager") || User.IsInRole("Pharmacist");
            var isOwner = ticket.UserId == userId;

            if (!isStaff && !isOwner)
            {
                return new HttpUnauthorizedResult();
            }

            var ticketResponse = new TicketResponse
            {
                TicketId = ticket.Id,
                ResponderUserId = userId,
                Message = response,
                RespondedAt = DateTime.Now
            };

            _context.TicketResponses.Add(ticketResponse);

            // Update ticket status if staff is responding to open ticket
            if (isStaff && ticket.Status == TicketStatus.Open)
            {
                ticket.Status = TicketStatus.InProgress;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Response added successfully.";

            return RedirectToAction("Details", new { id = id });
        }

        // POST: /Support/Close/5
        [HttpPost]
        [Authorize(Roles = "Admin,Manager,Pharmacist")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Close(int id)
        {
            var ticket = await _context.SupportTickets.FindAsync(id);

            if (ticket == null)
            {
                return HttpNotFound();
            }

            ticket.Status = TicketStatus.Closed;
            ticket.ResolvedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket #{ticket.TicketNumber} closed successfully.";

            return RedirectToAction("Details", new { id = id });
        }

        // GET: /Support/AllTickets (Admin only)
        [Authorize(Roles = "Admin,Manager,Pharmacist")]
        public async Task<ActionResult> AllTickets(TicketStatus? status, string searchTerm)
        {
            var query = _context.SupportTickets
                .Include(t => t.User)
                .AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(t => t.Status == status.Value);
            }

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(t => t.TicketNumber.Contains(searchTerm) ||
                                        t.Subject.Contains(searchTerm) ||
                                        t.User.Email.Contains(searchTerm));
            }

            var tickets = await query
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => new TicketViewModel
                {
                    Id = t.Id,
                    TicketNumber = t.TicketNumber,
                    Subject = t.Subject,
                    Message = t.Message.Length > 100 ? t.Message.Substring(0, 100) + "..." : t.Message,
                    Type = t.Type.ToString(),
                    Status = t.Status.ToString(),
                    CreatedAt = t.CreatedAt,
                    CustomerName = t.User.FirstName + " " + t.User.LastName,
                    ResponseCount = t.Responses.Count
                })
                .ToListAsync();

            ViewBag.StatusFilter = status;
            ViewBag.SearchTerm = searchTerm;

            return View(tickets);
        }

        // GET: /Support/PendingTickets (Admin only)
        [Authorize(Roles = "Admin,Manager,Pharmacist")]
        public async Task<ActionResult> PendingTickets()
        {
            var tickets = await _context.SupportTickets
                .Include(t => t.User)
                .Where(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress)
                .OrderBy(t => t.CreatedAt)
                .Select(t => new TicketViewModel
                {
                    Id = t.Id,
                    TicketNumber = t.TicketNumber,
                    Subject = t.Subject,
                    Message = t.Message.Length > 100 ? t.Message.Substring(0, 100) + "..." : t.Message,
                    Type = t.Type.ToString(),
                    Status = t.Status.ToString(),
                    CreatedAt = t.CreatedAt,
                    CustomerName = t.User.FirstName + " " + t.User.LastName,
                    ResponseCount = t.Responses.Count
                })
                .ToListAsync();

            return View(tickets);
        }

        private string GenerateTicketNumber()
        {
            return $"TKT-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 6).ToUpper()}";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}