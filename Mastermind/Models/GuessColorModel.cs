namespace Mastermind.Models;

public class GuessColorModel
{
	// Fk -> Guess
	public int GuessId { get; set; }
	// FK -> Color
	public int ColorId { get; set; }
	public int Position { get; set; }

	// Navigation prop
	public GuessModel Guess {get; set;} = null!;
	public ColorModel Color {get; set;} = null!;
}