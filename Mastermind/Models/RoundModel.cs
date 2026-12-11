namespace Mastermind.Models;

public enum RoundStatus { Codemaker, CodeBreaker }
public class RoundModel
{
	// PK
	public int Id { get; set; }

	//FK n:m
	public int MatchId { get; set; }

	public int RoundNumber { get; set; }

	public RoundStatus Status { get; set; }
}