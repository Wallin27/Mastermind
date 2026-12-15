namespace Mastermind.Models;

public class GuessModel
{
	// PK	
	public int Id { get; set; }
	// Fk
	public int RoundId { get; set; }
	public int GuessNumber { get; set; }

	public int? CorrectColor { get; set; }

	public int? CorrectPosition { get; set; }

	// Navigation Prop
	public RoundModel Round {get; set;} = null!;

	public List<GuessColorModel> Colors {get; set; } = [];
}