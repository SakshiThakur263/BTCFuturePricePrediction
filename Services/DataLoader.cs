using BTCPredictor.Models;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;

namespace BTCPredictor.Services
{
    /// <summary>
    /// Handles loading and saving of CSV data
    /// </summary>
    public class DataLoader
    {
        private readonly string _defaultOutputDirectory;

        public DataLoader()
        {
            _defaultOutputDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Output");
            if (!Directory.Exists(_defaultOutputDirectory))
            {
                Directory.CreateDirectory(_defaultOutputDirectory);
            }
        }

        /// <summary>
        /// Loads BTC historical data from CSV file
        /// </summary>
        public List<BTCData> LoadData(string filePath)
        {
            Console.WriteLine($"\n[DataLoader] Loading data from: {filePath}");

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"CSV file not found at: {filePath}");
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                MissingFieldFound = null,
                BadDataFound = null,
                TrimOptions = TrimOptions.Trim,
                PrepareHeaderForMatch = args => args.Header.ToLower()
            };

            var records = new List<BTCData>();

            try
            {
                using var reader = new StreamReader(filePath);
                using var csv = new CsvReader(reader, config);

                records = csv.GetRecords<BTCData>().ToList();

                // Sort by datetime to ensure chronological order
                records = records.OrderBy(r => r.DateTime).ToList();

                Console.WriteLine($"[DataLoader] ✓ Loaded {records.Count:N0} records");
                Console.WriteLine($"[DataLoader] Date range: {records.First().DateTime:yyyy-MM-dd HH:mm} to {records.Last().DateTime:yyyy-MM-dd HH:mm}");

                // Data quality checks
                var nullRecords = records.Count(r => r.Close == 0 || r.Volume < 0);
                if (nullRecords > 0)
                {
                    Console.WriteLine($"[DataLoader] ⚠ Warning: Found {nullRecords} records with zero/negative values");
                }

                // Display sample data
                Console.WriteLine($"\n[DataLoader] Sample data (first 3 records):");
                foreach (var record in records.Take(3))
                {
                    Console.WriteLine($"  {record}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DataLoader] ✗ Error loading CSV: {ex.Message}");
                throw;
            }

            return records;
        }

        /// <summary>
        /// Saves predictions to CSV file
        /// </summary>
        public void SavePredictions(List<Prediction> predictions, string? outputPath = null)
        {
            if (predictions == null || predictions.Count == 0)
            {
                Console.WriteLine("[DataLoader] ⚠ No predictions to save");
                return;
            }

            // Use default path if not specified
            outputPath ??= Path.Combine(_defaultOutputDirectory, $"predictions_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

            try
            {
                using var writer = new StreamWriter(outputPath);
                using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

                csv.WriteRecords(predictions);

                Console.WriteLine($"\n[DataLoader] ✓ Predictions saved to: {outputPath}");
                Console.WriteLine($"[DataLoader] Total predictions: {predictions.Count:N0}");
                Console.WriteLine($"[DataLoader] Date range: {predictions.First().DateTime:yyyy-MM-dd HH:mm} to {predictions.Last().DateTime:yyyy-MM-dd HH:mm}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DataLoader] ✗ Error saving predictions: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Saves feature sets to CSV for analysis
        /// </summary>
        public void SaveFeatures(List<FeatureSet> features, string? outputPath = null)
        {
            if (features == null || features.Count == 0)
            {
                Console.WriteLine("[DataLoader] ⚠ No features to save");
                return;
            }

            outputPath ??= Path.Combine(_defaultOutputDirectory, $"features_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

            try
            {
                using var writer = new StreamWriter(outputPath);
                using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

                csv.WriteRecords(features);

                Console.WriteLine($"[DataLoader] ✓ Features saved to: {outputPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DataLoader] ✗ Error saving features: {ex.Message}");
            }
        }

        /// <summary>
        /// Splits data into training and test sets
        /// </summary>
        public (List<BTCData> training, List<BTCData> test) SplitData(List<BTCData> data, double trainRatio = 0.8)
        {
            int splitIndex = (int)(data.Count * trainRatio);

            var training = data.Take(splitIndex).ToList();
            var test = data.Skip(splitIndex).ToList();

            Console.WriteLine($"\n[DataLoader] Data split:");
            Console.WriteLine($"  Training: {training.Count:N0} records ({trainRatio:P0})");
            Console.WriteLine($"  Test: {test.Count:N0} records ({(1 - trainRatio):P0})");

            return (training, test);
        }

        /// <summary>
        /// Validates data quality
        /// </summary>
        public bool ValidateData(List<BTCData> data)
        {
            if (data == null || data.Count == 0)
            {
                Console.WriteLine("[DataLoader] ✗ Data is null or empty");
                return false;
            }

            var issues = new List<string>();

            // Check for null values
            var nullCount = data.Count(r => r.Close == 0);
            if (nullCount > 0)
            {
                issues.Add($"{nullCount} records with zero close price");
            }

            // Check for negative values
            var negativeCount = data.Count(r => r.Open < 0 || r.High < 0 || r.Low < 0 || r.Close < 0);
            if (negativeCount > 0)
            {
                issues.Add($"{negativeCount} records with negative prices");
            }

            // Check for unrealistic values (High < Low)
            var invalidCount = data.Count(r => r.High < r.Low);
            if (invalidCount > 0)
            {
                issues.Add($"{invalidCount} records where High < Low");
            }

            // Check time gaps
            var orderedData = data.OrderBy(r => r.DateTime).ToList();
            int expectedInterval = 5; // 5 minutes
            var gapCount = 0;

            for (int i = 1; i < orderedData.Count; i++)
            {
                var timeDiff = (orderedData[i].DateTime - orderedData[i - 1].DateTime).TotalMinutes;
                if (Math.Abs(timeDiff - expectedInterval) > 1) // Allow 1 minute tolerance
                {
                    gapCount++;
                }
            }

            if (gapCount > 0)
            {
                issues.Add($"{gapCount} time gaps detected");
            }

            if (issues.Any())
            {
                Console.WriteLine("[DataLoader] ⚠ Data quality issues found:");
                foreach (var issue in issues)
                {
                    Console.WriteLine($"  - {issue}");
                }
                return false;
            }

            Console.WriteLine("[DataLoader] ✓ Data validation passed");
            return true;
        }

        /// <summary>
        /// Gets data statistics
        /// </summary>
        public void PrintDataStatistics(List<BTCData> data)
        {
            if (data == null || data.Count == 0) return;

            Console.WriteLine("\n[DataLoader] === Data Statistics ===");
            Console.WriteLine($"  Total Records: {data.Count:N0}");
            Console.WriteLine($"  Date Range: {data.First().DateTime:yyyy-MM-dd} to {data.Last().DateTime:yyyy-MM-dd}");
            Console.WriteLine($"  Price Range: ${data.Min(d => d.Low):N2} - ${data.Max(d => d.High):N2}");
            Console.WriteLine($"  Average Close: ${data.Average(d => d.Close):N2}");
            Console.WriteLine($"  Average Volume: {data.Average(d => d.Volume):N2}");
            Console.WriteLine($"  Total Volume: {data.Sum(d => d.Volume):N2}");
        }
    }
}