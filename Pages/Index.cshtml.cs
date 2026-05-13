using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace NumberGuessingGame.Pages
{
    public class LeaderboardRecord
    {
        public int Rank { get; set; }
        public string? PlayerName { get; set; }
        public double Score { get; set; }
        public int Attempts { get; set; }
        public DateTime Date { get; set; }
    }

    public class IndexModel : PageModel
    {
        [BindProperty] public string Phase { get; set; } = "welcome";
        [BindProperty] public string? PlayerName { get; set; }
        [BindProperty] public int SecretNumber { get; set; }
        [BindProperty] public int AttemptsUsed { get; set; }
        [BindProperty] public int LowerBound { get; set; } = 1;
        [BindProperty] public int UpperBound { get; set; } = 100;
        [BindProperty] public bool IsWon { get; set; }
        [BindProperty] public double FinalScore { get; set; }
        [BindProperty] public char FinalGrade { get; set; } 
        [BindProperty] public int TotalRounds { get; set; }
        [BindProperty] public int TotalWins { get; set; }
        [BindProperty] public string EncouragementMessage { get; set; } = "";
        
        [BindProperty] public string GuessHistoryJson { get; set; } = "[]";
        [BindProperty] public string? CurrentGuessInput { get; set; }
        [BindProperty] public string? Action { get; set; }

        public List<LeaderboardRecord> TopScores { get; set; } = new List<LeaderboardRecord>();

        public const int MaxAttempts = 10;
        public const int RangeMin = 1;
        public const int RangeMax = 100;

        public class GuessRecord 
        { 
            public int Guess { get; set; } 
            public string? Result { get; set; } 
        }

        private int GenerateSecretNumber(int min, int max) 
        {
            Random rnd = new Random();
            return rnd.Next(min, max + 1);
        }

        private string EvaluateGuess(int guess, int secret) 
        {
            if (guess > secret) return "high";
            if (guess < secret) return "low";
            return "correct";
        }

        private double CalculateScore(int attemptsUsed, int maxAllowed) 
        {
            double unused = maxAllowed - attemptsUsed;
            return (unused / maxAllowed) * 100.0;
        }

        private char GetGrade(double score) 
        {
            if (score >= 90) return 'A';
            if (score >= 70) return 'B';
            if (score >= 40) return 'C';
            return 'F';
        }

        private string GetEncouragementMessage(int attemptsRemaining)
        {
            string[] messages = { "Focus!", "You can do this!", "Keep narrowing it down!" };
            return messages[attemptsRemaining % 3]; 
        }

        private bool IsGuessOutOfRange(int guess)
        {
            return guess < RangeMin || guess > RangeMax;
        }

        private void SaveToLeaderboard(string? name, double score, int attempts)
        {
            string path = "leaderboard.json";
            List<LeaderboardRecord> records = new List<LeaderboardRecord>();

            if (System.IO.File.Exists(path))
            {
                string json = System.IO.File.ReadAllText(path);
                records = JsonSerializer.Deserialize<List<LeaderboardRecord>>(json) ?? new List<LeaderboardRecord>();
            }

            records.Add(new LeaderboardRecord
            {
                PlayerName = string.IsNullOrWhiteSpace(name) ? "Anonymous" : name,
                Score = score,
                Attempts = attempts,
                Date = DateTime.Now
            });

            var sortedRecords = records.OrderByDescending(r => r.Score).ThenBy(r => r.Attempts).Take(50).ToList();
            System.IO.File.WriteAllText(path, JsonSerializer.Serialize(sortedRecords, new JsonSerializerOptions { WriteIndented = true }));
        }

        public void LoadRankedLeaderboard()
        {
            string path = "leaderboard.json";
            if (System.IO.File.Exists(path))
            {
                string json = System.IO.File.ReadAllText(path);
                var records = JsonSerializer.Deserialize<List<LeaderboardRecord>>(json) ?? new List<LeaderboardRecord>();
                
                var sorted = records.OrderByDescending(r => r.Score).ThenBy(r => r.Attempts).Take(10).ToList();
                

                for (int i = 0; i < sorted.Count; i++)
                {
                    sorted[i].Rank = i + 1;
                }
                TopScores = sorted;
            }
        }

        public void OnPost() 
        {
            var history = string.IsNullOrEmpty(GuessHistoryJson) 
                ? new List<GuessRecord>() 
                : JsonSerializer.Deserialize<List<GuessRecord>>(GuessHistoryJson) ?? new List<GuessRecord>();

            if (Action == "start") 
            {
                Phase = "playing";
                PlayerName = string.IsNullOrWhiteSpace(PlayerName) ? "Player" : PlayerName;
                SecretNumber = GenerateSecretNumber(RangeMin, RangeMax);
                AttemptsUsed = 0;
                LowerBound = RangeMin;
                UpperBound = RangeMax;
                EncouragementMessage = GetEncouragementMessage(MaxAttempts);
                history.Clear();
            }
            else if (Action == "guess" && Phase == "playing") 
            {
                if (int.TryParse(CurrentGuessInput, out int guess)) 
                {
                    // Using the logical NOT (!) operator 
                    if (!IsGuessOutOfRange(guess)) 
                    {
                        string result = EvaluateGuess(guess, SecretNumber);
                        AttemptsUsed++;
                        history.Add(new GuessRecord { Guess = guess, Result = result });

                        int remaining = MaxAttempts - AttemptsUsed;
                        EncouragementMessage = GetEncouragementMessage(remaining);

                        if (result == "high") UpperBound = Math.Min(UpperBound, guess - 1);
                        if (result == "low") LowerBound = Math.Max(LowerBound, guess + 1);

                        if (result == "correct" || AttemptsUsed >= MaxAttempts) 
                        {
                            IsWon = (result == "correct");
                            FinalScore = IsWon ? CalculateScore(AttemptsUsed, MaxAttempts) : 0.0;
                            FinalGrade = GetGrade(FinalScore);
                            
                            TotalRounds++;
                            if (IsWon) TotalWins++;
                            
                            Phase = "roundEnd";
                            if (IsWon) SaveToLeaderboard(PlayerName, FinalScore, AttemptsUsed);
                        }
                    }
                }
            }
            else if (Action == "playAgain") 
            {
                Phase = "playing";
                SecretNumber = GenerateSecretNumber(RangeMin, RangeMax);
                AttemptsUsed = 0;
                LowerBound = RangeMin;
                UpperBound = RangeMax;
                EncouragementMessage = GetEncouragementMessage(MaxAttempts);
                history.Clear();
            }
            else if (Action == "endSession") 
            {
                Phase = "sessionEnd";
            }
            else if (Action == "newSession") 
            {
                Phase = "welcome";
                TotalRounds = 0;
                TotalWins = 0;
                PlayerName = "";
            }
            else if (Action == "viewLeaderboard")
            {
                Phase = "leaderboard";
                LoadRankedLeaderboard();
            }
            else if (Action == "backToWelcome")
            {
                Phase = "welcome";
            }

            GuessHistoryJson = JsonSerializer.Serialize(history);
            CurrentGuessInput = "";
        }
    }
}