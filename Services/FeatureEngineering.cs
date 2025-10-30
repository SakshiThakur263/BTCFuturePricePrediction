using BTCPredictor.Models;

namespace BTCPredictor.Services
{
    /// <summary>
    /// Creates technical indicators and features for machine learning
    /// </summary>
    public class FeatureEngineering
    {
        private const int MinimumDataPoints = 50;

        /// <summary>
        /// Creates feature sets from raw BTC data
        /// </summary>
        public List<FeatureSet> CreateFeatures(List<BTCData> data)
        {
            if (data == null || data.Count < MinimumDataPoints)
            {
                throw new ArgumentException($"Insufficient data. Need at least {MinimumDataPoints} data points.");
            }

            Console.WriteLine($"\n[FeatureEngineering] Creating features from {data.Count:N0} records...");

            var features = new List<FeatureSet>();
            var startIndex = MinimumDataPoints;

            for (int i = startIndex; i < data.Count; i++)
            {
                try
                {
                    var feature = CreateSingleFeatureSet(data, i);
                    features.Add(feature);

                    if ((i - startIndex) % 50000 == 0 && i > startIndex)
                    {
                        Console.WriteLine($"[FeatureEngineering] Processed {i - startIndex:N0} features...");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[FeatureEngineering] Error at index {i}: {ex.Message}");
                }
            }

            Console.WriteLine($"[FeatureEngineering] ✓ Created {features.Count:N0} feature sets");
            return features;
        }

        /// <summary>
        /// Creates a single feature set for a given index
        /// </summary>
        private FeatureSet CreateSingleFeatureSet(List<BTCData> data, int index)
        {
            var current = data[index];
            var previous = data[index - 1];

            var feature = new FeatureSet
            {
                // Basic OHLCV
                Close = current.Close,
                Open = current.Open,
                High = current.High,
                Low = current.Low,
                Volume = current.Volume,

                // Price changes
                PriceChange = current.Close - previous.Close,
                PriceChangePercent = previous.Close != 0
                    ? ((current.Close - previous.Close) / previous.Close) * 100
                    : 0,
                HighLowSpread = current.High - current.Low,

                // Moving averages
                MA5 = CalculateMA(data, index, 5),
                MA10 = CalculateMA(data, index, 10),
                MA20 = CalculateMA(data, index, 20),
                MA50 = CalculateMA(data, index, 50),

                // Technical indicators
                RSI = CalculateRSI(data, index, 14),
                VolatilityHourly = CalculateVolatility(data, index, 12),

                // Bollinger Bands
                BollingerUpper = 0,
                BollingerLower = 0,
                BollingerWidth = 0,

                // Volume indicators
                VolumeMA = CalculateVolumeMA(data, index, 20),
                VolumeChange = previous.Volume != 0
                    ? ((current.Volume - previous.Volume) / previous.Volume) * 100
                    : 0,

                // Time features
                HourOfDay = current.DateTime.Hour,
                DayOfWeek = (int)current.DateTime.DayOfWeek,
                DayOfMonth = current.DateTime.Day,
                IsWeekend = current.DateTime.DayOfWeek == DayOfWeek.Saturday ||
                           current.DateTime.DayOfWeek == DayOfWeek.Sunday,

                // Momentum
                MomentumShort = CalculateMomentum(data, index, 5),
                MomentumLong = CalculateMomentum(data, index, 20)
            };

            // Calculate Bollinger Bands
            var (upper, lower, width) = CalculateBollingerBands(data, index, 20, 2);
            feature.BollingerUpper = upper;
            feature.BollingerLower = lower;
            feature.BollingerWidth = width;

            // Calculate MACD
            var (macd, signal) = CalculateMACD(data, index);
            feature.MACD = macd;
            feature.SignalLine = signal;

            return feature;
        }

        /// <summary>
        /// Calculates Simple Moving Average
        /// </summary>
        private decimal CalculateMA(List<BTCData> data, int currentIndex, int period)
        {
            if (currentIndex < period - 1) return 0;

            decimal sum = 0;
            for (int i = 0; i < period; i++)
            {
                sum += data[currentIndex - i].Close;
            }
            return sum / period;
        }

        /// <summary>
        /// Calculates Volume Moving Average
        /// </summary>
        private decimal CalculateVolumeMA(List<BTCData> data, int currentIndex, int period)
        {
            if (currentIndex < period - 1) return 0;

            decimal sum = 0;
            for (int i = 0; i < period; i++)
            {
                sum += data[currentIndex - i].Volume;
            }
            return sum / period;
        }

        /// <summary>
        /// Calculates Historical Volatility
        /// </summary>
        private decimal CalculateVolatility(List<BTCData> data, int currentIndex, int period)
        {
            if (currentIndex < period) return 0;

            var returns = new List<decimal>();
            for (int i = 1; i <= period; i++)
            {
                var prevClose = data[currentIndex - i].Close;
                var currClose = data[currentIndex - i + 1].Close;
                if (prevClose != 0)
                {
                    returns.Add((currClose - prevClose) / prevClose);
                }
            }

            if (returns.Count == 0) return 0;

            decimal mean = returns.Average();
            decimal variance = returns.Select(r => (r - mean) * (r - mean)).Average();
            return (decimal)Math.Sqrt((double)variance) * 100;
        }

        /// <summary>
        /// Calculates Relative Strength Index (RSI)
        /// </summary>
        private decimal CalculateRSI(List<BTCData> data, int currentIndex, int period)
        {
            if (currentIndex < period) return 50;

            decimal gains = 0;
            decimal losses = 0;

            for (int i = 1; i <= period; i++)
            {
                decimal change = data[currentIndex - i + 1].Close - data[currentIndex - i].Close;
                if (change > 0)
                    gains += change;
                else
                    losses -= change;
            }

            decimal avgGain = gains / period;
            decimal avgLoss = losses / period;

            if (avgLoss == 0) return 100;

            decimal rs = avgGain / avgLoss;
            return 100 - (100 / (1 + rs));
        }

        /// <summary>
        /// Calculates MACD (Moving Average Convergence Divergence)
        /// </summary>
        private (decimal macd, decimal signal) CalculateMACD(List<BTCData> data, int currentIndex)
        {
            decimal ema12 = CalculateEMA(data, currentIndex, 12);
            decimal ema26 = CalculateEMA(data, currentIndex, 26);
            decimal macd = ema12 - ema26;

            // Signal line is 9-period EMA of MACD (simplified here)
            decimal signal = macd * 0.9m; // Simplified

            return (macd, signal);
        }

        /// <summary>
        /// Calculates Exponential Moving Average
        /// </summary>
        private decimal CalculateEMA(List<BTCData> data, int currentIndex, int period)
        {
            if (currentIndex < period - 1) return data[currentIndex].Close;

            decimal multiplier = 2m / (period + 1);
            decimal ema = data[currentIndex - period + 1].Close;

            for (int i = currentIndex - period + 2; i <= currentIndex; i++)
            {
                ema = (data[i].Close - ema) * multiplier + ema;
            }

            return ema;
        }

        /// <summary>
        /// Calculates Bollinger Bands
        /// </summary>
        private (decimal upper, decimal lower, decimal width) CalculateBollingerBands(
            List<BTCData> data, int currentIndex, int period, decimal stdDevMultiplier)
        {
            if (currentIndex < period - 1) return (0, 0, 0);

            decimal ma = CalculateMA(data, currentIndex, period);

            // Calculate standard deviation
            decimal sumSquaredDiff = 0;
            for (int i = 0; i < period; i++)
            {
                decimal diff = data[currentIndex - i].Close - ma;
                sumSquaredDiff += diff * diff;
            }

            decimal stdDev = (decimal)Math.Sqrt((double)(sumSquaredDiff / period));

            decimal upper = ma + (stdDev * stdDevMultiplier);
            decimal lower = ma - (stdDev * stdDevMultiplier);
            decimal width = upper - lower;

            return (upper, lower, width);
        }

        /// <summary>
        /// Calculates Price Momentum
        /// </summary>
        private decimal CalculateMomentum(List<BTCData> data, int currentIndex, int period)
        {
            if (currentIndex < period) return 0;

            decimal current = data[currentIndex].Close;
            decimal past = data[currentIndex - period].Close;

            if (past == 0) return 0;

            return ((current - past) / past) * 100;
        }

        /// <summary>
        /// Converts feature set to Vowpal Wabbit format
        /// </summary>
        public string ConvertToVWFormat(FeatureSet feature, decimal? target = null)
        {
            var label = target.HasValue ? target.Value.ToString("F2") : "0";

            return $"{label} |price " +
                   $"close:{NormalizePrice(feature.Close)} " +
                   $"open:{NormalizePrice(feature.Open)} " +
                   $"high:{NormalizePrice(feature.High)} " +
                   $"low:{NormalizePrice(feature.Low)} " +
                   $"|volume " +
                   $"vol:{NormalizeVolume(feature.Volume)} " +
                   $"vol_ma:{NormalizeVolume(feature.VolumeMA)} " +
                   $"vol_change:{feature.VolumeChange:F4} " +
                   $"|indicators " +
                   $"rsi:{feature.RSI:F2} " +
                   $"macd:{feature.MACD:F4} " +
                   $"volatility:{feature.VolatilityHourly:F4} " +
                   $"momentum_short:{feature.MomentumShort:F4} " +
                   $"momentum_long:{feature.MomentumLong:F4} " +
                   $"|ma " +
                   $"ma5:{NormalizePrice(feature.MA5)} " +
                   $"ma10:{NormalizePrice(feature.MA10)} " +
                   $"ma20:{NormalizePrice(feature.MA20)} " +
                   $"ma50:{NormalizePrice(feature.MA50)} " +
                   $"|bollinger " +
                   $"bb_upper:{NormalizePrice(feature.BollingerUpper)} " +
                   $"bb_lower:{NormalizePrice(feature.BollingerLower)} " +
                   $"bb_width:{feature.BollingerWidth:F2} " +
                   $"|time " +
                   $"hour:{feature.HourOfDay} " +
                   $"day:{feature.DayOfWeek} " +
                   $"weekend:{(feature.IsWeekend ? 1 : 0)}";
        }

        /// <summary>
        /// Normalizes price values for better model performance
        /// </summary>
        private decimal NormalizePrice(decimal price)
        {
            // Normalize to 0-1 range (assuming BTC price between 0-100000)
            return price / 100000m;
        }

        /// <summary>
        /// Normalizes volume values
        /// </summary>
        private decimal NormalizeVolume(decimal volume)
        {
            // Log scale normalization for volume
            if (volume <= 0) return 0;
            return (decimal)Math.Log10((double)volume);
        }

        /// <summary>
        /// Prints feature statistics
        /// </summary>
        public void PrintFeatureStatistics(List<FeatureSet> features)
        {
            if (features == null || features.Count == 0)
            {
                Console.WriteLine("\n[FeatureEngineering] No features to analyze");
                return;
            }

            Console.WriteLine("\n[FeatureEngineering] === Feature Statistics ===");
            Console.WriteLine($"  Total Features: {features.Count:N0}");
            Console.WriteLine($"  Avg Close Price: ${features.Average(f => f.Close):N2}");
            Console.WriteLine($"  Price Range: ${features.Min(f => f.Close):N2} - ${features.Max(f => f.Close):N2}");
            Console.WriteLine($"  Avg RSI: {features.Average(f => f.RSI):F2}");
            Console.WriteLine($"  Avg Volatility: {features.Average(f => f.VolatilityHourly):F4}");
            Console.WriteLine($"  Avg Volume: {features.Average(f => f.Volume):N2}");
            Console.WriteLine($"  Avg MA20: ${features.Average(f => f.MA20):N2}");
            Console.WriteLine($"  Avg MACD: {features.Average(f => f.MACD):F4}");
        }
    }
}