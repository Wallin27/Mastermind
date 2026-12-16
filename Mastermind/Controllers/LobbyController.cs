using Mastermind.Data;
using Mastermind.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mastermind.Controllers;

[Authorize]
public class LobbyController(ApplicationDbContext db, UserManager<Player> userManager) : Controller
{
	private readonly ApplicationDbContext _db = db;
	private readonly UserManager<Player> _userManager = userManager;

	// GET / Lobby - list all open lobbies
	public async Task<IActionResult> Index()
	{
		var openMatches = await _db.Matches
		.Include(m => m.Creator)
		.Where(m => m.Status == MatchStatus.Waiting)
		.OrderBy(m => m.CreatedAt)
		.ToListAsync();

		ViewBag.MyId = _userManager.GetUserId(User);
		return View(openMatches);
	}

	[HttpPost]
	public async Task<IActionResult> Create()
	{
		var match = new MatchModel
		{
			CreatorId = _userManager.GetUserId(User)
		};

		_db.Matches.Add(match);
		await _db.SaveChangesAsync();

		return RedirectToAction("Index");
	}

	// kika på transaction och validitet
	[HttpPost]
	public async Task<IActionResult> Join(int id)
	{
		var myId = _userManager.GetUserId(User);

		var joined = await _db.Matches
		.Where(m => m.Id == id
				 && m.Status == MatchStatus.Waiting
				 && m.CreatorId != myId)
		.ExecuteUpdateAsync(s => s
		.SetProperty(m => m.OpponentId, myId)
		.SetProperty(m => m.JoinedAt, DateTime.UtcNow)
		.SetProperty(m => m.Status, MatchStatus.Active));

		if (joined == 0)
		{
			TempData["Error"] = "Lobbyn är inte längre öppen.";
			return RedirectToAction("Index");
		}

		_db.Rounds.AddRange(
			new RoundModel { MatchId = id, RoundNumber = 1 },
			new RoundModel { MatchId = id, RoundNumber = 2 });

		await _db.SaveChangesAsync();

		return RedirectToAction("Index");
	}

	[HttpPost]
	public async Task<IActionResult> Cancel(int id)
	{
		var myId = _userManager.GetUserId(User);

		await _db.Matches
			.Where(m => m.Id == id
					 && m.CreatorId == myId
					 && m.Status == MatchStatus.Waiting)
			.ExecuteDeleteAsync();

		return RedirectToAction("Index");
	}
}
