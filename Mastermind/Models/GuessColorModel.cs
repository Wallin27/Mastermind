namespace Mastermind.Models;

public class GuessColorModel
{
	public int GuessID { get; set; }

	public int Position { get; set; }

	// FK
	public int ColorID { get; set; }
}