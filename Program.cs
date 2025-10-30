using BTCPredictor.Services;
using BTCPredictor.Models;
using Microsoft.Extensions.Configuration;

namespace BTCPredictor
{
    class Program
    {
        static void Main(string[] args)
        {
            PrintBanner();

            try
            {
                // Load configuration
                var config = LoadConfiguration();

                // Prepare output directory
                string outputDir = Path.Combine(AppContext.BaseDirectory, "Output");
                Directory.CreateDirectory(outputDir);

                // Get paths from config or use defaults
                string csvPath = config["DataPath"] ??
                    @"C:\Users\dell\Downloads\archive\BTCUSDT_5m_2017-09-01_to_2025-09-23.csv";
                string outputPath = config["OutputPath"] ??
                    Path.Combine(outputDir, "predictions.csv");


                // Parse prediction dates
                var startDate = DateTime.Parse(config["PredictionSettings:StartDate"] ?? "2025-09-24");
                var endDate = DateTime.Parse(config["PredictionSettings:EndDate"] ?? "2025-10-24");

                Console.WriteLine($"\n📊 Configuration:");
                Console.WriteLine($"   CSV Path: {csvPath}");
                Console.WriteLine($"   Output Path: {outputPath}");
                Console.WriteLine($"   Prediction Period: {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}");

                // Initialize services
                var dataLoader = new DataLoader();
                var featureEngineering = new FeatureEngineering();
                var predictor = new VWPredictor(featureEngineering);

                // ============================================
                // STEP 1: Load Historical Data
                // ============================================
                Console.WriteLine("\n" + new string('=', 60));
                Console.WriteLine("STEP 1: LOADING HISTORICAL DATA");
                Console.WriteLine(new string('=', 60));

                var historicalData = dataLoader.LoadData(csvPath);

                // Validate data
                if (!dataLoader.ValidateData(historicalData))
                {
                    Console.WriteLine("\n⚠ Data validation failed. Continuing with caution...");
                }

                // Print statistics
                dataLoader.PrintDataStatistics(historicalData);

                // ============================================
                // STEP 2: Split Data
                // ============================================
                Console.WriteLine("\n" + new string('=', 60));
                Console.WriteLine("STEP 2: SPLITTING DATA");
                Console.WriteLine(new string('=', 60));

                var (trainingData, testData) = dataLoader.SplitData(historicalData, 0.8);

                Console.WriteLine($"\n📈 Training Period: {trainingData.First().DateTime:yyyy-MM-dd} to {trainingData.Last().DateTime:yyyy-MM-dd}");
                Console.WriteLine($"📉 Test Period: {testData.First().DateTime:yyyy-MM-dd} to {testData.Last().DateTime:yyyy-MM-dd}");

                // ============================================
                // STEP 3: Feature Engineering
                // ============================================
                Console.WriteLine("\n" + new string('=', 60));
                Console.WriteLine("STEP 3: FEATURE ENGINEERING");
                Console.WriteLine(new string('=', 60));

                var features = featureEngineering.CreateFeatures(trainingData);
                featureEngineering.PrintFeatureStatistics(features);

                // Optionally save features for analysis
                // dataLoader.SaveFeatures(features.Take(1000).ToList());

                // ============================================
                // STEP 4: Train Model
                // ============================================
                Console.WriteLine("\n" + new string('=', 60));
                Console.WriteLine("STEP 4: TRAINING VOWPAL WABBIT MODEL");
                Console.WriteLine(new string('=', 60));

                var trainStartTime = DateTime.Now;
                predictor.Train(trainingData);
                var trainDuration = DateTime.Now - trainStartTime;

                Console.WriteLine($"\n⏱ Training completed in {trainDuration.TotalMinutes:F2} minutes");

                // ============================================
                // STEP 5: Generate Predictions
                // ============================================
                Console.WriteLine("\n" + new string('=', 60));
                Console.WriteLine("STEP 5: GENERATING PREDICTIONS");
                Console.WriteLine(new string('=', 60));

                Console.WriteLine($"\n🔮 Predicting from {startDate:yyyy-MM-dd HH:mm} to {endDate:yyyy-MM-dd HH:mm}");

                var predStartTime = DateTime.Now;
                var predictions = predictor.Predict(historicalData, startDate, endDate);
                var predDuration = DateTime.Now - predStartTime;

                Console.WriteLine($"\n⏱ Predictions generated in {predDuration.TotalSeconds:F2} seconds");

                // ============================================
                // STEP 6: Save Results
                // ============================================
                Console.WriteLine("\n" + new string('=', 60));
                Console.WriteLine("STEP 6: SAVING RESULTS");
                Console.WriteLine(new string('=', 60));

                dataLoader.SavePredictions(predictions, outputPath);

                // ============================================
                // STEP 7: Display Results
                // ============================================
                Console.WriteLine("\n" + new string('=', 60));
                Console.WriteLine("STEP 7: PREDICTION SUMMARY");
                Console.WriteLine(new string('=', 60));

                DisplayPredictionSummary(predictions);
                DisplaySamplePredictions(predictions);
                DisplayPredictionStatistics(predictions);

                // ============================================
                // Optional: Model Evaluation on Test Set
                // ============================================
                if (testData.Count > 100)
                {
                    Console.WriteLine("\n" + new string('=', 60));
                    Console.WriteLine("BONUS: MODEL EVALUATION ON TEST SET");
                    Console.WriteLine(new string('=', 60));

                    EvaluateModel(predictor, testData, featureEngineering);
                }

                // Cleanup
                predictor.Dispose();

                // ============================================
                // Success Message
                // ============================================
                Console.WriteLine("\n" + new string('=', 60));
                Console.WriteLine("✅ PREDICTION PIPELINE COMPLETED SUCCESSFULLY!");
                Console.WriteLine(new string('=', 60));
                Console.WriteLine($"\n📁 Results saved to: {Path.GetFullPath(outputPath)}");
                Console.WriteLine($"📊 Total predictions: {predictions.Count:N0}");
                Console.WriteLine($"⏱ Total execution time: {(trainDuration + predDuration).TotalMinutes:F2} minutes");

            }
            catch (FileNotFoundException ex)
            {
                Console.WriteLine($"\n❌ FILE NOT FOUND ERROR:");
                Console.WriteLine($"   {ex.Message}");
                Console.WriteLine($"\n💡 Please check:");
                Console.WriteLine($"   1. The file path in appsettings.json");
                Console.WriteLine($"   2. The file exists at the specified location");
                Console.WriteLine($"   3. Use double backslashes (\\\\) in the path");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n❌ ERROR OCCURRED:");
                Console.WriteLine($"   {ex.Message}");
                Console.WriteLine($"\n📋 Stack Trace:");
                Console.WriteLine(ex.StackTrace);
            }

            Console.WriteLine("\n\nPress any key to exit...");
            Console.ReadKey();
        }

        /// <summary>
        /// Loads application configuration from appsettings.json
        /// </summary>
        static IConfigurationRoot LoadConfiguration()
        {
            return new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build();
        }

        /// <summary>
        /// Prints application banner with ASCII art
        /// </summary>
        static void PrintBanner()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(@"
╔══════════════════════════════════════════════════════════════╗
║                                                              ║
║        Bitcoin Price Predictor v1.0                         ║
║        Powered by Vowpal Wabbit                             ║
║                                                              ║
║        Predicting BTC/USDT prices using ML                  ║
║                                                              ║
╚══════════════════════════════════════════════════════════════╝
            ");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays summary information about predictions
        /// </summary>
        static void DisplayPredictionSummary(List<Prediction> predictions)
        {
            var firstPred = predictions.First();
            var lastPred = predictions.Last();

            Console.WriteLine($"\n📅 Prediction Period:");
            Console.WriteLine($"   Start: {firstPred.DateTime:yyyy-MM-dd HH:mm}");
            Console.WriteLine($"   End:   {lastPred.DateTime:yyyy-MM-dd HH:mm}");
            Console.WriteLine($"   Duration: {(lastPred.DateTime - firstPred.DateTime).TotalDays:F1} days");
            Console.WriteLine($"   Total Predictions: {predictions.Count:N0}");
        }

        /// <summary>
        /// Displays sample predictions in a formatted table
        /// </summary>
        static void DisplaySamplePredictions(List<Prediction> predictions)
        {
            Console.WriteLine("\n📊 Sample Predictions (First 15):");
            Console.WriteLine(new string('-', 90));
            Console.WriteLine($"{"DateTime",-20} {"Pred. Open",12} {"Pred. High",12} {"Pred. Low",12} {"Pred. Close",12}");
            Console.WriteLine(new string('-', 90));

            foreach (var pred in predictions.Take(15))
            {
                Console.WriteLine($"{pred.DateTime,-20:yyyy-MM-dd HH:mm} " +
                                $"{pred.PredictedOpen,12:N2} " +
                                $"{pred.PredictedHigh,12:N2} " +
                                $"{pred.PredictedLow,12:N2} " +
                                $"{pred.PredictedClose,12:N2}");
            }

            Console.WriteLine(new string('-', 90));
            Console.WriteLine($"... (showing first 15 of {predictions.Count:N0} predictions)");
        }

        /// <summary>
        /// Displays statistical analysis of predictions
        /// </summary>
        static void DisplayPredictionStatistics(List<Prediction> predictions)
        {
            Console.WriteLine("\n📈 Prediction Statistics:");
            Console.WriteLine(new string('-', 60));

            var avgPrice = predictions.Average(p => p.PredictedClose);
            var minPrice = predictions.Min(p => p.PredictedClose);
            var maxPrice = predictions.Max(p => p.PredictedClose);
            var priceRange = maxPrice - minPrice;
            var volatility = (priceRange / avgPrice) * 100;

            Console.WriteLine($"   Average Predicted Price: ${avgPrice:N2}");
            Console.WriteLine($"   Minimum Predicted Price: ${minPrice:N2}");
            Console.WriteLine($"   Maximum Predicted Price: ${maxPrice:N2}");
            Console.WriteLine($"   Price Range: ${priceRange:N2}");
            Console.WriteLine($"   Predicted Volatility: {volatility:F2}%");

            // Trend analysis
            var firstPrice = predictions.First().PredictedClose;
            var lastPrice = predictions.Last().PredictedClose;
            var priceChange = lastPrice - firstPrice;
            var priceChangePercent = (priceChange / firstPrice) * 100;

            Console.WriteLine($"\n📊 Trend Analysis:");
            Console.WriteLine($"   Start Price: ${firstPrice:N2}");
            Console.WriteLine($"   End Price: ${lastPrice:N2}");
            Console.WriteLine($"   Change: ${priceChange:N2} ({priceChangePercent:+0.00;-0.00}%)");

            var trend = priceChangePercent > 0 ? "📈 Bullish" : priceChangePercent < 0 ? "📉 Bearish" : "➡️ Neutral";
            Console.WriteLine($"   Trend: {trend}");

            // Calculate daily statistics
            var dailyGroups = predictions.GroupBy(p => p.DateTime.Date);
            var dailyAvgs = dailyGroups.Select(g => g.Average(p => p.PredictedClose)).ToList();

            Console.WriteLine($"\n📆 Daily Statistics:");
            Console.WriteLine($"   Total Trading Days: {dailyGroups.Count()}");
            Console.WriteLine($"   Avg Daily Price: ${dailyAvgs.Average():N2}");
            Console.WriteLine($"   Daily Volatility (Std Dev): ${CalculateStdDev(dailyAvgs):N2}");
        }

        /// <summary>
        /// Calculates standard deviation
        /// </summary>
        static decimal CalculateStdDev(List<decimal> values)
        {
            if (values.Count == 0) return 0;

            decimal avg = values.Average();
            decimal sumOfSquaredDiffs = values.Select(v => (v - avg) * (v - avg)).Sum();
            return (decimal)Math.Sqrt((double)(sumOfSquaredDiffs / values.Count));
        }

        /// <summary>
        /// Evaluates model performance on test data
        /// </summary>
        static void EvaluateModel(VWPredictor predictor, List<BTCData> testData, FeatureEngineering featureEngineering)
        {
            Console.WriteLine("\n[Evaluation] Evaluating model on test set...");

            var features = featureEngineering.CreateFeatures(testData);
            var errors = new List<decimal>();
            var actualPrices = new List<decimal>();
            var predictedPrices = new List<decimal>();

            int sampleSize = Math.Min(1000, features.Count - 1);

            Console.WriteLine($"[Evaluation] Evaluating {sampleSize} samples...");

            for (int i = 0; i < sampleSize; i++)
            {
                try
                {
                    var vwString = featureEngineering.ConvertToVWFormat(features[i]);
                    var predicted = (decimal)predictor.PredictSingle(vwString);
                    var actual = testData[i + 50].Close;

                    var error = Math.Abs(predicted - actual);
                    errors.Add(error);
                    actualPrices.Add(actual);
                    predictedPrices.Add(predicted);

                    if ((i + 1) % 250 == 0)
                    {
                        Console.WriteLine($"[Evaluation] Processed {i + 1}/{sampleSize} samples...");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Evaluation] Error at sample {i}: {ex.Message}");
                }
            }

            if (errors.Count == 0)
            {
                Console.WriteLine("[Evaluation] ⚠ No valid predictions for evaluation");
                return;
            }

            // Calculate metrics
            var mae = errors.Average();
            var rmse = (decimal)Math.Sqrt((double)errors.Select(e => e * e).Average());
            var avgPrice = actualPrices.Average();
            var mape = (mae / avgPrice) * 100;

            // Calculate R² score
            var actualMean = actualPrices.Average();
            var ssTot = actualPrices.Select(a => (a - actualMean) * (a - actualMean)).Sum();
            var ssRes = errors.Select(e => e * e).Sum();
            var r2Score = ssTot != 0 ? 1 - (ssRes / ssTot) : 0;

            // Display results
            Console.WriteLine($"\n[Evaluation] === Performance Metrics ===");
            Console.WriteLine($"   MAE (Mean Absolute Error): ${mae:N2}");
            Console.WriteLine($"   RMSE (Root Mean Square Error): ${rmse:N2}");
            Console.WriteLine($"   MAPE (Mean Absolute % Error): {mape:F2}%");
            Console.WriteLine($"   R² Score: {r2Score:F4}");
            Console.WriteLine($"   Samples Evaluated: {errors.Count:N0}");

            // Interpretation
            Console.WriteLine($"\n[Evaluation] === Interpretation ===");
            if (mape < 1)
                Console.WriteLine($"   ✅ Excellent: MAPE < 1% - Very accurate predictions");
            else if (mape < 3)
                Console.WriteLine($"   ✅ Good: MAPE < 3% - Acceptable accuracy");
            else if (mape < 5)
                Console.WriteLine($"   ⚠ Fair: MAPE < 5% - Moderate accuracy");
            else
                Console.WriteLine($"   ❌ Poor: MAPE > 5% - Low accuracy, model needs improvement");

            // Sample comparison
            Console.WriteLine($"\n[Evaluation] Sample Predictions vs Actual:");
            Console.WriteLine($"{"Index",8} {"Actual Price",15} {"Predicted",15} {"Error",12} {"Error %",10}");
            Console.WriteLine(new string('-', 70));

            for (int i = 0; i < Math.Min(10, errors.Count); i++)
            {
                var errorPercent = (errors[i] / actualPrices[i]) * 100;
                Console.WriteLine($"{i,8} {actualPrices[i],15:N2} {predictedPrices[i],15:N2} {errors[i],12:N2} {errorPercent,10:F2}%");
            }
        }
    }
}