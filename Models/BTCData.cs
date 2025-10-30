using CsvHelper.Configuration.Attributes;

namespace BTCPredictor.Models
{
    /// <summary>
    /// Represents a single BTC price data point from the CSV file
    /// </summary>
    public class BTCData
    {
        [Name("datetime")]
        public DateTime DateTime { get; set; }

        [Name("open")]
        public decimal Open { get; set; }

        [Name("high")]
        public decimal High { get; set; }

        [Name("low")]
        public decimal Low { get; set; }

        [Name("close")]
        public decimal Close { get; set; }

        [Name("volume")]
        public decimal Volume { get; set; }

        public override string ToString()
        {
            return $"{DateTime:yyyy-MM-dd HH:mm} | O:{Open:F2} H:{High:F2} L:{Low:F2} C:{Close:F2} V:{Volume:F2}";
        }
    }

    /// <summary>
    /// Engineered features for machine learning model
    /// </summary>
    public class FeatureSet
    {
        // Price features
        public decimal Close { get; set; }
        public decimal Open { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Volume { get; set; }

        // Calculated features
        public decimal PriceChange { get; set; }
        public decimal PriceChangePercent { get; set; }
        public decimal HighLowSpread { get; set; }
        public decimal VolatilityHourly { get; set; }

        // Moving averages
        public decimal MA5 { get; set; }
        public decimal MA10 { get; set; }
        public decimal MA20 { get; set; }
        public decimal MA50 { get; set; }

        // Technical indicators
        public decimal RSI { get; set; }
        public decimal MACD { get; set; }
        public decimal SignalLine { get; set; }
        public decimal BollingerUpper { get; set; }
        public decimal BollingerLower { get; set; }
        public decimal BollingerWidth { get; set; }

        // Volume indicators
        public decimal VolumeMA { get; set; }
        public decimal VolumeChange { get; set; }

        // Time-based features
        public int HourOfDay { get; set; }
        public int DayOfWeek { get; set; }
        public int DayOfMonth { get; set; }
        public bool IsWeekend { get; set; }

        // Momentum indicators
        public decimal MomentumShort { get; set; }
        public decimal MomentumLong { get; set; }

        public override string ToString()
        {
            return $"Close:{Close:F2} MA20:{MA20:F2} RSI:{RSI:F2} Vol:{Volume:F2}";
        }
    }

    /// <summary>
    /// Represents a price prediction
    /// </summary>
    public class Prediction
    {
        public DateTime DateTime { get; set; }
        public decimal PredictedClose { get; set; }
        public decimal PredictedHigh { get; set; }
        public decimal PredictedLow { get; set; }
        public decimal PredictedOpen { get; set; }
        public decimal ConfidenceScore { get; set; }

        public override string ToString()
        {
            return $"{DateTime:yyyy-MM-dd HH:mm} | Predicted: O:{PredictedOpen:F2} H:{PredictedHigh:F2} L:{PredictedLow:F2} C:{PredictedClose:F2}";
        }
    }

    /// <summary>
    /// Model evaluation metrics
    /// </summary>
    public class ModelMetrics
    {
        public double MAE { get; set; }  // Mean Absolute Error
        public double RMSE { get; set; } // Root Mean Square Error
        public double MAPE { get; set; } // Mean Absolute Percentage Error
        public double R2Score { get; set; } // R-squared score
        public int SampleCount { get; set; }

        public override string ToString()
        {
            return $"MAE: {MAE:F2} | RMSE: {RMSE:F2} | MAPE: {MAPE:F4}% | R²: {R2Score:F4} | Samples: {SampleCount}";
        }
    }
}