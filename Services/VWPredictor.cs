using BTCPredictor.Models;
using VW;

namespace BTCPredictor.Services
{
    /// <summary>
    /// Handles Vowpal Wabbit model training and prediction
    /// </summary>
    public class VWPredictor
    {
        private readonly FeatureEngineering _featureEngineering;
        private VowpalWabbit? _vw;
        private string _modelPath = "btc_model.vw";

        public VWPredictor(FeatureEngineering featureEngineering)
        {
            _featureEngineering = featureEngineering;
        }

        /// <summary>
        /// Trains the Vowpal Wabbit model on historical data
        /// </summary>
        public void Train(List<BTCData> trainingData)
        {
            Console.WriteLine("\n[VWPredictor] === Training Vowpal Wabbit Model ===");

            // VW arguments for regression
            var vwArgs = "--quiet --loss_function squared " +
                        "--learning_rate 0.1 " +
                        "--passes 5 " +
                        "--cache_file btc_cache.cache " +
                        $"--final_regressor {_modelPath}";

            _vw = new VowpalWabbit(vwArgs);

            var features = _featureEngineering.CreateFeatures(trainingData);
            Console.WriteLine($"[VWPredictor] Created {features.Count:N0} feature sets for training");

            // Train the model
            int trainingCount = 0;
            for (int i = 0; i < features.Count - 1; i++)
            {
                // Target is next period's close price
                var target = trainingData[i + 21].Close;
                var vwString = _featureEngineering.ConvertToVWFormat(features[i], target);

                try
                {
                    _vw.Learn(vwString);
                    trainingCount++;

                    if (trainingCount % 10000 == 0)
                    {
                        Console.WriteLine($"[VWPredictor] Trained on {trainingCount:N0} examples...");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[VWPredictor] Error training on example {i}: {ex.Message}");
                }
            }

            _vw.EndOfPass();
            _vw.SaveModel(_modelPath);

            Console.WriteLine($"[VWPredictor] ✓ Training completed! Trained on {trainingCount:N0} examples");
            Console.WriteLine($"[VWPredictor] Model saved to: {_modelPath}");
        }

        /// <summary>
        /// Generates predictions for a future time period
        /// </summary>
        public List<Prediction> Predict(List<BTCData> historicalData, DateTime startDate, DateTime endDate)
        {
            Console.WriteLine("\n[VWPredictor] === Generating Predictions ===");

            if (!File.Exists(_modelPath))
            {
                throw new FileNotFoundException($"Model file not found: {_modelPath}");
            }

            // Load the trained model for prediction
            var vwArgs = $"--quiet --testonly --initial_regressor {_modelPath}";
            using var vw = new VowpalWabbit(vwArgs);

            var predictions = new List<Prediction>();
            var lastKnownData = historicalData.TakeLast(100).ToList();

            var currentDate = startDate;
            int predictionCount = 0;

            while (currentDate <= endDate)
            {
                try
                {
                    // Create features from the last known data
                    var features = _featureEngineering.CreateFeatures(lastKnownData);
                    var lastFeature = features.Last();

                    // Predict close price using VW
                    var vwString = _featureEngineering.ConvertToVWFormat(lastFeature);

                    // Parse and predict in one step
                    float predictedClose = vw.Learn(vwString, VowpalWabbitPredictionType.Scalar);

                    // Estimate high/low based on historical volatility
                    var recentVolatility = lastFeature.VolatilityHourly;
                    var predictedHigh = (decimal)predictedClose + (recentVolatility * 0.5m);
                    var predictedLow = (decimal)predictedClose - (recentVolatility * 0.5m);
                    var predictedOpen = lastKnownData.Last().Close;

                    predictions.Add(new Prediction
                    {
                        DateTime = currentDate,
                        PredictedClose = (decimal)predictedClose,
                        PredictedHigh = predictedHigh,
                        PredictedLow = predictedLow,
                        PredictedOpen = predictedOpen,
                        ConfidenceScore = 0.85m
                    });

                    // Update last known data with prediction for next iteration
                    lastKnownData.Add(new BTCData
                    {
                        DateTime = currentDate,
                        Close = (decimal)predictedClose,
                        High = predictedHigh,
                        Low = predictedLow,
                        Open = predictedOpen,
                        Volume = lastKnownData.Last().Volume
                    });

                    // Keep only last 100 records
                    if (lastKnownData.Count > 100)
                    {
                        lastKnownData.RemoveAt(0);
                    }

                    currentDate = currentDate.AddMinutes(5);
                    predictionCount++;

                    if (predictionCount % 1000 == 0)
                    {
                        Console.WriteLine($"[VWPredictor] Generated {predictionCount:N0} predictions...");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[VWPredictor] Error predicting for {currentDate}: {ex.Message}");
                    break;
                }
            }

            Console.WriteLine($"[VWPredictor] ✓ Total predictions generated: {predictions.Count:N0}");
            return predictions;
        }

        /// <summary>
        /// Predicts a single value from VW format string
        /// </summary>
        public float PredictSingle(string vwString)
        {
            if (_vw == null)
            {
                // Load model if not already loaded
                if (!File.Exists(_modelPath))
                {
                    throw new InvalidOperationException("Model not trained or model file not found.");
                }

                var vwArgs = $"--quiet --testonly --initial_regressor {_modelPath}";
                _vw = new VowpalWabbit(vwArgs);
            }

            // Use Learn with prediction type to get the prediction
            return _vw.Learn(vwString, VowpalWabbitPredictionType.Scalar);
        }

        /// <summary>
        /// Disposes of VW resources
        /// </summary>
        public void Dispose()
        {
            _vw?.Dispose();
        }
    }
}