namespace Mastermind.Models;

public enum RoundStatus { WaitingForCode, WaitingForGuess, WaitingForCorrection, Finished }
public class RoundModel
{
	// PK
	public int Id { get; set; }

	//FK
	public int MatchId { get; set; }

	public int RoundNumber { get; set; }

	public RoundStatus Status { get; set; }

	// Naviagation prop
	public MatchModel Match {get; set;} = null!;
	public List <GuessModel> Guesses {get; set;} = [];
	public List<SecretCodeModel> SecretCode {get; set; } = [];

}