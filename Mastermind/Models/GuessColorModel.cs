namespace Mastermind.Models;

public class GuessColorModel
{
	public int GuessId { get; set; }

	public int Position { get; set; }

	// FK
	public int ColorId { get; set; }
}