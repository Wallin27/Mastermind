namespace Mastermind.Models;

public class GuessModel
{
	// PK	
	public int Id { get; set; }
	// Fk
	public int RoundId { get; set; }
	public int GuessNumber { get; set; }

	public int CorrectColor { get; set; }

	public int CorrectPositionColor { get; set; }
}