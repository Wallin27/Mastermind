namespace Mastermind.Models;

public enum MatchStatus { Waiting, Active, Finished }

public class MatchModel
{
	// Limit for game length
	public const int MaxGuesses = 12;

	// PK
	public int Id { get; set; }

	public MatchStatus Status { get; set; }

	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	public DateTime? JoinedAt { get; set; }

	// FK -> player (Skapar): Nullable since we use SetNULL for user deletion
	public string? CreatorId { get; set; }
	// FK -> player (Ansluter): Nullable since we use SetNULL for user deletion
	public string? OpponentId { get; set; }

	// Navigation properties
	public Player? Creator { get; set; }
	public Player? Opponent { get; set; }
	public List<RoundModel> Rounds { get; set; } = new();

}
