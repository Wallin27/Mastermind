namespace Mastermind.Models;

public enum MatchStatus { Waiting, Active, Finished }

public class MatchModel
{
	// PK
	public int Id { get; set; }

	public MatchStatus Status { get; set; }

	public int MaxGuessLimit { get; set; }

	public DateTime CreatedAt { get; set; }

	// FK
	public int CreaterId { get; set; }
	// FK
	public int? OpponentId { get; set; }

	public DateTime? JoinedAt { get; set; }
}
