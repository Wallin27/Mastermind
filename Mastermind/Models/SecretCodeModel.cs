namespace Mastermind.Models;

public class SecretCodeModel
{
	// FK
	public int RoundId {get;set;}

	public int Position {get;set;}

	// FK
	public int ColorId {get;set;}

	// Navigation prop - one row is one position with one color
	public ColorModel Color {get; set;} = null!;
	public RoundModel Round {get; set;} = null!;
}