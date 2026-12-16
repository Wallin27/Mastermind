using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Mastermind.Models;

namespace Mastermind.Data
{
    public class ApplicationDbContext : IdentityDbContext<Player>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
            
        }

        public DbSet<ColorModel> Colors { get; set; }
        public DbSet<MatchModel> Matches { get; set; }
        public DbSet<RoundModel> Rounds { get; set; }
        public DbSet<GuessModel> Guesses { get; set; }
        public DbSet<SecretCodeModel> SecretCodes { get; set; }
        public DbSet<GuessColorModel> GuessColors { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Setups Identity's tables
            base.OnModelCreating(modelBuilder);

            // Make sure Status is shown as text and not numbers
            modelBuilder.Entity<MatchModel>()
                .Property(m => m.Status)
                .HasConversion<string>();

            modelBuilder.Entity<RoundModel>()
                .Property(r => r.Status)
                .HasConversion<string>();


            // Color
            modelBuilder.Entity<ColorModel>(entity =>
            {
                entity.HasIndex(c => c.Name).IsUnique();
                entity.HasIndex(c => c.Hex).IsUnique();

                entity.ToTable(t => t.HasCheckConstraint("ck_colors_hex_format", "hex ~ '^#[0-9A-Fa-f]{6}$'"));

                entity.HasData(
                    new ColorModel { Id = 1, Name = "Röd",    Hex = "#E53935" },
                    new ColorModel { Id = 2, Name = "Grön",   Hex = "#43A047" },
                    new ColorModel { Id = 3, Name = "Blå",    Hex = "#1E88E5" },
                    new ColorModel { Id = 4, Name = "Gul",    Hex = "#FDD835" },
                    new ColorModel { Id = 5, Name = "Orange", Hex = "#FB8C00" },
                    new ColorModel { Id = 6, Name = "Lila",   Hex = "#8E24AA" },
                    new ColorModel { Id = 7, Name = "Svart",  Hex = "#000000" },
                    new ColorModel { Id = 8, Name = "Vit",    Hex = "#FFFFFF" });
            });



            // Match
            modelBuilder.Entity<MatchModel>(entity =>
            {
                // Skapare: deleting the creator keeps the match, OpponentId becomes NULL
                entity.HasOne(m => m.Creator)
                .WithMany()
                .HasForeignKey(m => m.CreatorId)
                .OnDelete(DeleteBehavior.SetNull);

                // Ansluter: deleting the opponent keeps the match, OpponentId becomes NULL
                entity.HasOne(m => m.Opponent)
                    .WithMany()
                    .HasForeignKey(m => m.OpponentId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("ck_matches_status",
                        "status IN ('Waiting', 'Active', 'Finished')");
                         // A player can't join their own match
                    t.HasCheckConstraint("ck_matches_not_own_match",
                        "creator_id <> opponent_id");

                    // An open lobby has no opponent and no join time
                    t.HasCheckConstraint("ck_matches_waiting_is_empty",
                        "status <> 'Waiting' OR (opponent_id IS NULL AND joined_at IS NULL)");

                    // Whoever joined has a join time
                    t.HasCheckConstraint("ck_matches_opponent_has_join_time",
                        "opponent_id IS NULL OR joined_at IS NOT NULL");
                });
            });




            // Omgång
            modelBuilder.Entity<RoundModel>(entity =>
            {
                // Har: deleting a match deletes its rounds
                entity.HasOne(r => r.Match)
                    .WithMany(m => m.Rounds)
                    .HasForeignKey(r => r.MatchId)
                    .OnDelete(DeleteBehavior.Cascade);

                // A match can't have two "round 1"
                entity.HasIndex(r => new { r.MatchId, r.RoundNumber }).IsUnique();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("ck_rounds_round_number", "round_number IN (1, 2)");
                    t.HasCheckConstraint("ck_rounds_status",
                        "status IN ('WaitingForCode', 'WaitingForGuess', 'WaitingForCorrection', 'Finished')");
                });
            });
            modelBuilder.Entity<GuessModel>(entity =>
            {
                // Består av: deleting a round deletes its guesses
                entity.HasOne(g => g.Round)
                    .WithMany(r => r.Guesses)
                    .HasForeignKey(g => g.RoundId)
                    .OnDelete(DeleteBehavior.Cascade);

                // A round can't have two "guess 3"
                entity.HasIndex(g => new { g.RoundId, g.GuessNumber }).IsUnique();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("ck_guesses_guess_number",
                        $"guess_number BETWEEN 1 AND {MatchModel.MaxGuesses}");

                    // Both correction values are set together, or not at all
                    t.HasCheckConstraint("ck_guesses_correction_complete",
                        "(correct_position IS NULL) = (correct_color IS NULL)");

                    t.HasCheckConstraint("ck_guesses_correction_range",
                        "correct_position BETWEEN 0 AND 4 AND correct_color BETWEEN 0 AND 4 " +
                        "AND correct_position + correct_color <= 4");
                });
            });
            



            // Secret code
            modelBuilder.Entity<SecretCodeModel>(entity =>
            {
                // One color per position; the same color may appear in several positions
                entity.HasKey(s => new { s.RoundId, s.Position });

                entity.HasOne(s => s.Round)
                    .WithMany(r => r.SecretCode)
                    .HasForeignKey(s => s.RoundId)
                    .OnDelete(DeleteBehavior.Cascade);

                // A color that is used in a code can't be deleted
                entity.HasOne(s => s.Color)
                    .WithMany()
                    .HasForeignKey(s => s.ColorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t => t.HasCheckConstraint(
                    "ck_secret_codes_position", "position BETWEEN 1 AND 4"));
            });



            // GuessColor
            modelBuilder.Entity<GuessColorModel>(entity =>
            {
                entity.HasKey(gc => new { gc.GuessId, gc.Position });

                entity.HasOne(gc => gc.Guess)
                    .WithMany(g => g.Colors)
                    .HasForeignKey(gc => gc.GuessId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(gc => gc.Color)
                    .WithMany()
                    .HasForeignKey(gc => gc.ColorId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t => t.HasCheckConstraint(
                    "ck_guess_colors_position", "position BETWEEN 1 AND 4"));
            });
        }
    }
}