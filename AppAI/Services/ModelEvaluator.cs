using AppAI.Models;
using Microsoft.ML;
using Microsoft.ML.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AppAI.Services
{
    public class ModelEvaluationResult
    {
        public double MAE { get; set; } // Mean Absolute Error
        public double RMSE { get; set; } // Root Mean Square Error
        public double RSquared { get; set; } // R² Score
        public double Precision { get; set; }
        public double Recall { get; set; }
        public double F1Score { get; set; }
        public double HitRate { get; set; }
        public double NDCG { get; set; } // Normalized Discounted Cumulative Gain
        public Dictionary<string, double> AdditionalMetrics { get; set; } = new Dictionary<string, double>();
    }
    public class PredictionItem
    {
        public uint UserId { get; set; }         // ADICIONADO
        public uint DestinationId { get; set; }
        public float ActualRating { get; set; }
        public float PredictedScore { get; set; }
    }

    public class ModelEvaluator
    {
        private readonly MLContext _mlContext;

        public ModelEvaluator()
        {
            _mlContext = new MLContext();
        }

        public ModelEvaluationResult EvaluateModel(
            ITransformer model,
            List<RatingData> testData,
            List<RatingData> trainingData,
            int topK = 10)
        {
            var result = new ModelEvaluationResult();

            if (!testData.Any())
            {
                Console.WriteLine("❌ Nenhum dado de teste fornecido.");
                return result;
            }

            Console.WriteLine($"\n📊 Avaliando modelo em {testData.Count} amostras de teste");

            // --- 1. Métricas de regressão ---
            var testDataView = _mlContext.Data.LoadFromEnumerable(testData);
            var predictions = model.Transform(testDataView);
            var regressionMetrics = _mlContext.Regression.Evaluate(predictions, labelColumnName: nameof(RatingData.Rating));
            result.MAE = regressionMetrics.MeanAbsoluteError;
            result.RMSE = regressionMetrics.RootMeanSquaredError;
            result.RSquared = regressionMetrics.RSquared;

            // --- 2. Métricas de ranking ---
            // Criar um dicionário de predições por usuário
            var userDestinations = testData.GroupBy(r => r.UserId)
                                           .ToDictionary(g => g.Key, g => g.Select(r => r.DestinationId).Distinct().ToList());

            // Obter todos destinos possíveis (do training + test)
            var allDestinations = trainingData.Select(r => r.DestinationId)
                                              .Union(testData.Select(r => r.DestinationId))
                                              .Distinct()
                                              .ToList();

            var predictionsList = new List<PredictionItem>();
            var testDataDict = testData.ToDictionary(
                r => (r.UserId, r.DestinationId),
                r => r.Rating
            );

            // Criar lista de RatingData para todos usuários x todos destinos
            var fullPredictData = new List<RatingData>();
            foreach (var userId in userDestinations.Keys)
            {
                foreach (var destId in allDestinations)
                {
                    fullPredictData.Add(new RatingData
                    {
                        UserId = (int)userId,
                        DestinationId = (int)destId
                    });
                }
            }

            var fullPredictDataView = _mlContext.Data.LoadFromEnumerable(fullPredictData);
            var batchPredictions = model.Transform(fullPredictDataView);
            var scoredData = _mlContext.Data.CreateEnumerable<RatingPrediction>(batchPredictions, reuseRowObject: false)
                    .Zip(fullPredictData, (score, input) => new PredictionItem
                    {
                        UserId = (uint)input.UserId,             // ADICIONADO
                        DestinationId = (uint)input.DestinationId,
                        ActualRating = testDataDict.TryGetValue((input.UserId, input.DestinationId), out var rating) ? rating : 0,
                        PredictedScore = score.PredictedRating
                    }).ToList();


            // Agrupar por usuário e calcular métricas
            var userGroups = scoredData.GroupBy(p => p.UserId);
            //userGroups = scoredData.GroupBy(p => fullPredictData.First(d => d.DestinationId == p.DestinationId).UserId);

            double totalPrecision = 0, totalRecall = 0, totalHitRate = 0, totalNDCG = 0;
            int userCount = 0;

            foreach (var userGroup in userGroups)
            {
                var userPreds = userGroup.OrderByDescending(p => p.PredictedScore).Take(topK).ToList();
                var relevantItems = userPreds.Where(p => p.ActualRating >= 4.0).ToList();

                double precision = userPreds.Count > 0 ? (double)relevantItems.Count / userPreds.Count : 0;
                double recall = relevantItems.Count > 0 ? (double)relevantItems.Count / relevantItems.Count : 0;
                double hitRate = relevantItems.Any() ? 1 : 0;
                double ndcg = CalculateNDCG(userPreds, topK);

                totalPrecision += precision;
                totalRecall += recall;
                totalHitRate += hitRate;
                totalNDCG += ndcg;
                userCount++;
            }

            if (userCount > 0)
            {
                double avgPrecision = totalPrecision / userCount;
                double avgRecall = totalRecall / userCount;
                result.Precision = avgPrecision;
                result.Recall = avgRecall;
                result.F1Score = avgPrecision + avgRecall > 0 ? 2 * avgPrecision * avgRecall / (avgPrecision + avgRecall) : 0;
                result.HitRate = totalHitRate / userCount;
                result.NDCG = totalNDCG / userCount;
            }

            return result;
        }

        private double CalculateNDCG(List<PredictionItem> predictions, int topK)
        {
            double dcg = 0;
            for (int i = 0; i < predictions.Count; i++)
            {
                var rel = predictions[i].ActualRating >= 4.0 ? 1.0 : 0.0;
                dcg += rel / Math.Log2(i + 2);
            }

            var idealDcg = predictions.OrderByDescending(p => p.ActualRating >= 4.0 ? 1.0 : 0.0)
                                     .Take(topK)
                                     .Select((r, i) => (1.0 / Math.Log2(i + 2)))
                                     .Sum();

            return idealDcg > 0 ? dcg / idealDcg : 0;
        }

        private RegressionMetrics EvaluateRegressionMetrics(ITransformer model, List<RatingData> testData)
        {
            var testDataView = _mlContext.Data.LoadFromEnumerable(testData);
            var predictions = model.Transform(testDataView);

            return _mlContext.Regression.Evaluate(predictions, labelColumnName: nameof(RatingData.Rating));
        }

        private RankingMetrics EvaluateRankingMetrics(
            ITransformer model,
            List<RatingData> testData,
            List<RatingData> trainingData,
            int topK = 10)
        {
            var metrics = new RankingMetrics();
            var predictionEngine = _mlContext.Model.CreatePredictionEngine<RatingData, RatingPrediction>(model);

            // Agrupar por usuário
            var userGroups = testData.GroupBy(r => r.UserId);
            double totalPrecision = 0;
            double totalRecall = 0;
            double totalHitRate = 0;
            double totalNDCG = 0;
            int userCount = 0;

            foreach (var userGroup in userGroups)
            {
                var userId = userGroup.Key;
                var actualRatings = userGroup.ToList();

                // Obter todos os destinos possíveis
                var allDestinations = actualRatings.Select(r => r.DestinationId).Distinct().ToList();

                // Prever scores para todos os destinos
                var predictions = allDestinations
                    .Select(destId => new PredictionItem
                    {
                        DestinationId = (uint)destId,
                        ActualRating = actualRatings.FirstOrDefault(r => r.DestinationId == destId)?.Rating ?? 0,
                        PredictedScore = predictionEngine.Predict(new RatingData
                        {
                            UserId = userId,
                            DestinationId = destId
                        }).PredictedRating
                    })
                    .OrderByDescending(p => p.PredictedScore)
                    .Take(topK)
                    .ToList();

                // Calcular métricas para este usuário
                var userMetrics = CalculateUserRankingMetrics(predictions, topK);

                totalPrecision += userMetrics.Precision;
                totalRecall += userMetrics.Recall;
                totalHitRate += userMetrics.HitRate;
                totalNDCG += userMetrics.NDCG;
                userCount++;
            }

            return new RankingMetrics
            {
                Precision = userCount > 0 ? totalPrecision / userCount : 0,
                Recall = userCount > 0 ? totalRecall / userCount : 0,
                F1Score = userCount > 0 ? 2 * (totalPrecision / userCount) * (totalRecall / userCount) /
                                        ((totalPrecision / userCount) + (totalRecall / userCount)) : 0,
                HitRate = userCount > 0 ? totalHitRate / userCount : 0,
                NDCG = userCount > 0 ? totalNDCG / userCount : 0
            };
        }

        private UserRankingMetrics CalculateUserRankingMetrics(List<PredictionItem> predictions, int topK)
        {
            var relevantItems = predictions.Where(p => p.ActualRating >= 4.0).ToList();
            var recommendedItems = predictions.Take(topK).ToList();
            var hitItems = recommendedItems.Where(p => p.ActualRating >= 4.0).ToList();

            double precision = recommendedItems.Count > 0 ? (double)hitItems.Count / recommendedItems.Count : 0;
            double recall = relevantItems.Count > 0 ? (double)hitItems.Count / relevantItems.Count : 0;
            double hitRate = hitItems.Count > 0 ? 1 : 0;

            // Calcular NDCG
            double dcg = CalculateDCG(recommendedItems);
            double idealDcg = CalculateIdealDCG(relevantItems, topK);
            double ndcg = idealDcg > 0 ? dcg / idealDcg : 0;

            return new UserRankingMetrics
            {
                Precision = precision,
                Recall = recall,
                HitRate = hitRate,
                NDCG = ndcg
            };
        }

        private double CalculateDCG(List<PredictionItem> recommendations)
        {
            double dcg = 0;
            for (int i = 0; i < recommendations.Count; i++)
            {
                var relevance = recommendations[i].ActualRating;
                dcg += relevance / Math.Log2(i + 2); // i+2 porque o índice começa em 0
            }
            return dcg;
        }

        private double CalculateIdealDCG(List<PredictionItem> relevantItems, int topK)
        {
            var sortedRelevant = relevantItems
                .OrderByDescending(r => r.ActualRating)
                .Take(topK)
                .ToList();

            return CalculateDCG(sortedRelevant);
        }

        private Dictionary<string, double> CalculateAdditionalMetrics(ITransformer model, List<RatingData> testData)
        {
            var additionalMetrics = new Dictionary<string, double>();
            var predictionEngine = _mlContext.Model.CreatePredictionEngine<RatingData, RatingPrediction>(model);

            // 🔹 Acurácia para classificação binária (rating >= 4 = positivo)
            int correctPredictions = 0;
            int totalPredictions = 0;

            foreach (var testItem in testData)
            {
                var prediction = predictionEngine.Predict(testItem);
                bool actualPositive = testItem.Rating >= 4.0;
                bool predictedPositive = prediction.PredictedRating >= 4.0;

                if (actualPositive == predictedPositive)
                    correctPredictions++;

                totalPredictions++;
            }

            additionalMetrics["BinaryAccuracy"] = totalPredictions > 0 ? (double)correctPredictions / totalPredictions : 0;

            // 🔹 Coverage (percentual de destinos que o modelo pode recomendar)
            var allDestinations = testData.Select(r => r.DestinationId).Distinct().Count();
            additionalMetrics["Coverage"] = 1.0; // Em sistemas reais, calcular baseado nos destinos treinados

            return additionalMetrics;
        }

        public void CrossValidate(List<RatingData> allData, int folds = 5)
        {
            Console.WriteLine($"\n🔄 EXECUTANDO VALIDAÇÃO CRUZADA ({folds} FOLDS)");

            var shuffledData = allData.OrderBy(x => Guid.NewGuid()).ToList();
            int foldSize = allData.Count / folds;

            var foldResults = new List<ModelEvaluationResult>();

            for (int fold = 0; fold < folds; fold++)
            {
                Console.WriteLine($"\n📁 Processando Fold {fold + 1}/{folds}...");

                var testStart = fold * foldSize;
                var testEnd = testStart + foldSize;
                var testData = shuffledData.Skip(testStart).Take(foldSize).ToList();
                var trainData = shuffledData.Take(testStart).Concat(shuffledData.Skip(testEnd)).ToList();

                // Treinar modelo neste fold
                var model = TrainModelForFold(trainData);
                var evaluation = EvaluateModel(model, testData, trainData);

                foldResults.Add(evaluation);

                Console.WriteLine($"   Fold {fold + 1}: RMSE = {evaluation.RMSE:F4}, Precision = {evaluation.Precision:F4}");
            }

            // Calcular médias
            PrintCrossValidationResults(foldResults);
        }

        private ITransformer TrainModelForFold(List<RatingData> trainingData)
        {
            var mlContext = new MLContext();
            var trainingDataView = mlContext.Data.LoadFromEnumerable(trainingData);

            // Passo 1: Converter IDs para chave
            var dataPrepPipeline = mlContext.Transforms.Conversion.MapValueToKey(
                    inputColumnName: nameof(RatingData.UserId),
                    outputColumnName: "UserIdKey")
                .Append(mlContext.Transforms.Conversion.MapValueToKey(
                    inputColumnName: nameof(RatingData.DestinationId),
                    outputColumnName: "DestinationIdKey"));

            // Passo 2: Treinador Matrix Factorization
            var options = new Microsoft.ML.Trainers.MatrixFactorizationTrainer.Options
            {
                MatrixColumnIndexColumnName = "UserIdKey",          // agora usa a coluna de chave
                MatrixRowIndexColumnName = "DestinationIdKey",      // idem
                LabelColumnName = nameof(RatingData.Rating),
                NumberOfIterations = 50,
                ApproximationRank = 50
            };

            var trainer = mlContext.Recommendation().Trainers.MatrixFactorization(options);

            // Pipeline final
            var pipeline = dataPrepPipeline.Append(trainer);

            return pipeline.Fit(trainingDataView);
        }


        private void PrintCrossValidationResults(List<ModelEvaluationResult> foldResults)
        {
            Console.WriteLine($"\n📈 RESULTADOS DA VALIDAÇÃO CRUZADA");
            Console.WriteLine("=" + new string('=', 50));

            Console.WriteLine($"RMSE:      {foldResults.Average(r => r.RMSE):F4} ± {CalculateStdDev(foldResults.Select(r => r.RMSE)):F4}");
            Console.WriteLine($"MAE:       {foldResults.Average(r => r.MAE):F4} ± {CalculateStdDev(foldResults.Select(r => r.MAE)):F4}");
            Console.WriteLine($"R²:        {foldResults.Average(r => r.RSquared):F4} ± {CalculateStdDev(foldResults.Select(r => r.RSquared)):F4}");
            Console.WriteLine($"Precision: {foldResults.Average(r => r.Precision):F4} ± {CalculateStdDev(foldResults.Select(r => r.Precision)):F4}");
            Console.WriteLine($"Recall:    {foldResults.Average(r => r.Recall):F4} ± {CalculateStdDev(foldResults.Select(r => r.Recall)):F4}");
            Console.WriteLine($"F1-Score:  {foldResults.Average(r => r.F1Score):F4} ± {CalculateStdDev(foldResults.Select(r => r.F1Score)):F4}");
            Console.WriteLine($"Hit Rate:  {foldResults.Average(r => r.HitRate):F4} ± {CalculateStdDev(foldResults.Select(r => r.HitRate)):F4}");
            Console.WriteLine($"NDCG:      {foldResults.Average(r => r.NDCG):F4} ± {CalculateStdDev(foldResults.Select(r => r.NDCG)):F4}");
        }

        private double CalculateStdDev(IEnumerable<double> values)
        {
            var valueList = values.ToList();
            if (valueList.Count <= 1) return 0;

            var avg = valueList.Average();
            var sum = valueList.Sum(v => Math.Pow(v - avg, 2));
            return Math.Sqrt(sum / (valueList.Count - 1));
        }
    }

    // Classes auxiliares para métricas de ranking
    public class RankingMetrics
    {
        public double Precision { get; set; }
        public double Recall { get; set; }
        public double F1Score { get; set; }
        public double HitRate { get; set; }
        public double NDCG { get; set; }
    }

    public class UserRankingMetrics
    {
        public double Precision { get; set; }
        public double Recall { get; set; }
        public double HitRate { get; set; }
        public double NDCG { get; set; }
    }
}
