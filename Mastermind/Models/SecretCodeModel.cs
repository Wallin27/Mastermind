namespace Mastermind.Models;

public class SecretCodeModel
{
	// FK
	public int RoundId {get;set;}

	public int Position {get;set;}

	// FK
	public int ColorID {get;set;}
}