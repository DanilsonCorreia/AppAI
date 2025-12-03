using AppAI.Models;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using Microsoft.ML.Trainers;

namespace AppAI.Services
{
    public class MLModelManager
    {
        private readonly MLContext _mlContext;
        private readonly string _modelPath;

        public MLModelManager(string modelPath = "modeloRecomendacaoTurismo.zip")
        {
            _mlContext = new MLContext(seed: 0);
            _modelPath = modelPath;
        }

        public ITransformer TrainModel(List<RatingData> ratings)
        {
            Console.WriteLine("🔄 Treinando modelo...");

            var trainingData = _mlContext.Data.LoadFromEnumerable(ratings);

            // --- Pipeline completo (pré-processamento + MF + features extras + FastForest) ---
            var pipeline =
                // 1) Converter IDs para chave (necessário para o MF)
                _mlContext.Transforms.Conversion.MapValueToKey(
                    inputColumnName: nameof(RatingData.UserId),
                    outputColumnName: "UserIdKey")
                .Append(_mlContext.Transforms.Conversion.MapValueToKey(
                    inputColumnName: nameof(RatingData.DestinationId),
                    outputColumnName: "DestinationIdKey"))

                // 2) Converter variáveis categóricas para OneHot
                .Append(_mlContext.Transforms.Categorical.OneHotEncoding(
                    inputColumnName: nameof(RatingData.UserType),
                    outputColumnName: "UserTypeFeatures"))
                .Append(_mlContext.Transforms.Categorical.OneHotEncoding(
                    inputColumnName: nameof(RatingData.Country),
                    outputColumnName: "CountryFeatures"))

                // 3) Matrix Factorization (usa UserIdKey/DestinationIdKey criados lá em cima)
                .Append(_mlContext.Recommendation().Trainers.MatrixFactorization(new MatrixFactorizationTrainer.Options
                {
                    MatrixColumnIndexColumnName = "UserIdKey",
                    MatrixRowIndexColumnName = "DestinationIdKey",
                    LabelColumnName = nameof(RatingData.Rating),
                    NumberOfIterations = 100,
                    ApproximationRank = 100,
                    LearningRate = 0.1f
                }))

                // 4) Concatenar Score (saída do MF) + features extras
                .Append(_mlContext.Transforms.Concatenate(
                    "Features",
                    "Score",
                    "UserTypeFeatures",
                    "CountryFeatures"))

                // 5) Treinador final (FastForest)
                .Append(_mlContext.Regression.Trainers.LightGbm(
                    labelColumnName: nameof(RatingData.Rating),
                    featureColumnName: "Features"
                ));

            Console.WriteLine("🔄 Treinando modelo...");
            var preview = trainingData.Schema;
            foreach (var col in preview)
            {
                Console.WriteLine($"Coluna: {col.Name}, Tipo: {col.Type}");
            }
            var model = pipeline.Fit(trainingData);

            // Salvar modelo
            _mlContext.Model.Save(model, trainingData.Schema, _modelPath);
            Console.WriteLine($"💾 Modelo salvo em: {_modelPath}");

            return model;

        }

        public ITransformer LoadModel()
        {
            if (!File.Exists(_modelPath))
                throw new FileNotFoundException($"Modelo não encontrado: {_modelPath}");

            Console.WriteLine("📂 Carregando modelo pré-treinado...");
            DataViewSchema modelSchema;
            return _mlContext.Model.Load(_modelPath, out modelSchema);
        }

        public PredictionEngine<RatingData, RatingPrediction> CreatePredictionEngine(ITransformer model)
        {
            // O PredictionEngine espera a classe de entrada original,
            // e o modelo (que agora é a pipeline completa) fará todas as transformações internas.
            return _mlContext.Model.CreatePredictionEngine<RatingData, RatingPrediction>(model);
        }

        public bool ModelExists()
        {
            return File.Exists(_modelPath);
        }
    }
}